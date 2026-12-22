using Marilog.LicenseServer.Data;
using Marilog.LicenseServer.DTOs;
using Marilog.LicenseServer.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Marilog.LicenseServer.Services
{
    /// <summary>
    /// The public portal: register → verify the email → trial company with its activation code → downloads.
    /// Every refusal is an InvalidOperationException whose message is shown on the page.
    /// </summary>
    public class CustomerService : ICustomerService
    {
        private readonly IDbContextFactory<LicenseDbContext> _dbFactory;
        private readonly IEmailSender _email;
        private readonly IReleaseService _releases;
        private readonly ILogger<CustomerService> _logger;

        public CustomerService(IDbContextFactory<LicenseDbContext> dbFactory, IEmailSender email,
            IReleaseService releases, ILogger<CustomerService> logger)
        {
            _dbFactory = dbFactory;
            _email = email;
            _releases = releases;
            _logger = logger;
        }

        public const int TrialDays = 90;
        public const int MinPasswordLength = 8;
        private const string Actor = "portal";

        public async Task RegisterAsync(string? companyName, string? contactName, string? emailAddress,
            string? password, string? ip, CancellationToken ct)
        {
            if ((password ?? string.Empty).Length < MinPasswordLength)
                throw new InvalidOperationException($"The password must have {MinPasswordLength} characters at least.");

            var now = DateTime.UtcNow;
            var normalized = Customer.NormalizeEmail(emailAddress);

            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            var customer = await db.Customers.FirstOrDefaultAsync(x => x.Email == normalized, ct);

            if (customer is { IsVerified: true })
                throw new InvalidOperationException("This email is already registered. Sign in instead.");

            try
            {
                if (customer is null)
                {
                    customer = Customer.Create(normalized, companyName ?? string.Empty, contactName ?? string.Empty, now);
                    db.Customers.Add(customer);
                }
                else
                {
                    customer.SetDetails(normalized, companyName ?? string.Empty, contactName ?? string.Empty);
                }
            }
            catch (ArgumentException ex)
            {
                throw new InvalidOperationException(FirstSentence(ex.Message));
            }

            customer.SetPasswordHash(new PasswordHasher<Customer>().HashPassword(customer, password!));
            var code = customer.NewVerificationCode(now);

            db.ActivityLogs.Add(ActivityLog.Create(null, ActivityAction.CustomerRegistered,
                $"{customer.Email} — {customer.CompanyName}", Actor, ip, now));
            await db.SaveChangesAsync(ct);

            await SendCodeAsync(customer, code, ct);
        }

        public async Task ResendCodeAsync(string? emailAddress, CancellationToken ct)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            var normalized = Customer.NormalizeEmail(emailAddress);
            var customer = await db.Customers.FirstOrDefaultAsync(x => x.Email == normalized, ct);
            if (customer is null || customer.IsVerified) return;   // says nothing about which emails exist

            var code = customer.NewVerificationCode(DateTime.UtcNow);
            await db.SaveChangesAsync(ct);
            await SendCodeAsync(customer, code, ct);
        }

        /// <summary>Right code → trial company + activation code by email. Returns the customer Id to sign in.</summary>
        public async Task<int> VerifyAsync(string? emailAddress, string? code, string portalUrl, string? ip,
            CancellationToken ct)
        {
            var now = DateTime.UtcNow;
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            var normalized = Customer.NormalizeEmail(emailAddress);
            var customer = await db.Customers.FirstOrDefaultAsync(x => x.Email == normalized, ct)
                ?? throw new InvalidOperationException("The code is not correct or has expired. Ask for a new code.");

            if (customer.IsVerified) return customer.Id;

            if (!customer.CheckVerificationCode(code, now))
            {
                await db.SaveChangesAsync(ct);   // keeps the failed attempt
                throw new InvalidOperationException("The code is not correct or has expired. Ask for a new code.");
            }

            var company = Company.CreateTrial(customer.CompanyName, TrialDays, $"Trial — {customer.Email}", now);
            db.Companies.Add(company);
            await db.SaveChangesAsync(ct);

            customer.Verified(company.Id, now);
            db.ActivityLogs.Add(ActivityLog.Create(company.Id, ActivityAction.CustomerVerified,
                $"{customer.Email} — trial until {company.ExpiresOn:yyyy-MM-dd}", Actor, ip, now));
            await db.SaveChangesAsync(ct);

            try
            {
                await _email.SendAsync(customer.Email, "Your Marilog trial is ready",
                    $"Hello {customer.ContactName},\n\n" +
                    $"Your {TrialDays / 30}-month Marilog trial for {company.Name} is ready.\n\n" +
                    $"Activation code: {company.ActivationCode}\n" +
                    "Enter it in Marilog on the License page after installing. The code works once and is valid for 7 days; " +
                    "you can get a new one from the portal.\n\n" +
                    $"The trial ends on {company.ExpiresOn:yyyy-MM-dd}.\n\n" +
                    $"Downloads and your activation code: {portalUrl}\n", ct);
            }
            catch (Exception ex)
            {
                // The portal shows the same code, so the customer is not stuck.
                _logger.LogWarning(ex, "Welcome email to {Email} could not be sent.", customer.Email);
            }

            return customer.Id;
        }

        /// <summary>
        /// Customer Id when the email and password are right; NeedsVerification when the email was never verified.
        /// Both null/false when the email or password is wrong.
        /// </summary>
        public async Task<(int? CustomerId, bool NeedsVerification)> SignInAsync(string? emailAddress, string? password,
            CancellationToken ct)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            var normalized = Customer.NormalizeEmail(emailAddress);
            var customer = await db.Customers.FirstOrDefaultAsync(x => x.Email == normalized, ct);
            if (customer is null) return (null, false);

            var ok = new PasswordHasher<Customer>()
                .VerifyHashedPassword(customer, customer.PasswordHash, password ?? string.Empty) != PasswordVerificationResult.Failed;
            if (!ok) return (null, false);
            if (!customer.IsVerified) return (null, true);

            customer.SignedIn(DateTime.UtcNow);
            await db.SaveChangesAsync(ct);
            return (customer.Id, false);
        }

        public async Task<PortalView?> GetPortalAsync(int customerId, CancellationToken ct = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            var customer = await db.Customers.AsNoTracking().Include(x => x.Company)
                .FirstOrDefaultAsync(x => x.Id == customerId, ct);
            if (customer?.Company is not { } c) return null;

            var latest = await _releases.GetLatestAsync(ct);
            var downloads = Enum.GetValues<ReleaseProduct>()
                .Select(p =>
                {
                    var r = latest.FirstOrDefault(x => x.Product == p);
                    return new PortalDownload(p, ReleaseService.Title(p), r?.Version, r?.Notes, r?.PublishedAtUtc);
                })
                .ToList();

            return new PortalView(customer.Email, customer.ContactName, c.Name, c.IsTrial, c.ExpiresOn,
                c.GetState(DateTime.UtcNow), c.IsActive, c.IsActivated, c.ActivationCode, c.ActivationCodeExpiresAtUtc,
                downloads);
        }

        /// <summary>
        /// A new activation code, also when Marilog is already activated (new PC, reinstall): the installation
        /// in use now is refused at its next contact with this server and turns read only.
        /// </summary>
        public async Task NewActivationCodeAsync(int customerId, string? ip, CancellationToken ct)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            var customer = await db.Customers.Include(x => x.Company).FirstOrDefaultAsync(x => x.Id == customerId, ct);
            var company = customer?.Company ?? throw new InvalidOperationException("No company found for this account.");

            if (!company.IsActive)
                throw new InvalidOperationException("This subscription is not active. Contact us.");

            var now = DateTime.UtcNow;
            var wasActivated = company.IsActivated;
            company.NewActivationCode(now);

            db.ActivityLogs.Add(ActivityLog.Create(company.Id, ActivityAction.ActivationCodeIssued,
                wasActivated ? "From the portal. The previous office key was revoked." : "From the portal",
                customer!.Email, ip, now));
            await db.SaveChangesAsync(ct);
        }

        private async Task SendCodeAsync(Customer customer, string code, CancellationToken ct)
        {
            try
            {
                await _email.SendAsync(customer.Email, "Your Marilog verification code",
                    $"Hello {customer.ContactName},\n\n" +
                    $"Your verification code is: {code}\n" +
                    $"It is valid for {Customer.CodeMinutes} minutes.\n\n" +
                    "If you did not register on the Marilog portal, ignore this email.\n", ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Verification email to {Email} could not be sent.", customer.Email);
                throw new InvalidOperationException("The verification email could not be sent. Try again in a few minutes.");
            }
        }

        private static string FirstSentence(string message) =>
            message.Split(" (Parameter", 2)[0];
    }
}