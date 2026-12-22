using Marilog.LicenseServer.Services.Email;

namespace Marilog.LicenseServer.Interfaces
{
    public interface IEmailSender
    {
        Task SendAsync(string to, string subject, string body, CancellationToken ct = default);
        Task SendAsync(EmailSettings settings, string to, string subject, string body, CancellationToken ct = default);
    }
}
