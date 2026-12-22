using Marilog.LicenseServer.Interfaces;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using MailKit;


namespace Marilog.LicenseServer.Services.Email
{
    /// <summary>Plain-text emails through the account in EmailSettingsStore (same SMTP rules as Marilog).</summary>
    public class EmailSender : IEmailSender
    {
        private readonly EmailSettingsStore _store;

        public EmailSender(EmailSettingsStore store) => _store = store;

        public async Task SendAsync(string to, string subject, string body, CancellationToken ct = default) =>
            await SendAsync(await _store.GetAsync(ct), to, subject, body, ct);

        /// <summary>With the given settings — used by "Send test email" before saving.</summary>
        public async Task SendAsync(EmailSettings settings, string to, string subject, string body, CancellationToken ct = default)
        {
            if (!settings.IsComplete)
                throw new InvalidOperationException("The email settings are not complete. Fill them in on the Email settings page.");

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(settings.FromName ?? string.Empty, settings.FromEmail));
            message.To.Add(MailboxAddress.Parse(to));
            message.Subject = subject;
            message.Body = new TextPart("plain") { Text = body };

            using var client = new SmtpClient();
            var socketOption = settings.SmtpPort switch
            {
                465 => SecureSocketOptions.SslOnConnect,
                587 => SecureSocketOptions.StartTls,
                _ => SecureSocketOptions.Auto
            };

            await client.ConnectAsync(settings.SmtpHost, settings.SmtpPort, socketOption, ct);
            if (!string.IsNullOrWhiteSpace(settings.Username))
                await client.AuthenticateAsync(settings.Username, settings.Password, ct);
            await client.SendAsync(message, ct);
            await client.DisconnectAsync(true, ct);
        }
    }
}