using Marilog.LicenseServer.DTOs;

namespace Marilog.LicenseServer.Interfaces
{
    public interface ICustomerService
    {
        // ── Queries ───────────────────────────────────────────────────────────────
        Task<PortalView?> GetPortalAsync(int customerId, CancellationToken ct = default);

        // ── Commands ─────────────────────────────────────────────────────────────
        Task RegisterAsync(string? companyName, string? contactName, string? emailAddress, string? password,
            string? ip, CancellationToken ct);
        Task ResendCodeAsync(string? emailAddress, CancellationToken ct);
        Task<int> VerifyAsync(string? emailAddress, string? code, string portalUrl, string? ip, CancellationToken ct);
        Task<(int? CustomerId, bool NeedsVerification)> SignInAsync(string? emailAddress, string? password,
            CancellationToken ct);
        Task NewActivationCodeAsync(int customerId, string? ip, CancellationToken ct);
    }
}
