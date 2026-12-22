using Marilog.Kernel.Licensing;

namespace Marilog.LicenseServer.DTOs
{
    public sealed record PortalView(string Email, string ContactName, string CompanyName, bool IsTrial,
        DateOnly ExpiresOn, LicenseState State, bool IsActive, bool IsActivated, string? ActivationCode,
        DateTime? ActivationCodeExpiresAtUtc, IReadOnlyList<PortalDownload> Downloads);
}
