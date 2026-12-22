using Marilog.Kernel.Licensing;

namespace Marilog.LicenseServer.DTOs
{
    public sealed record CompanyView(int Id, string Name, DateOnly ExpiresOn, int OfficeGraceDays, int ShipGraceDays,
        LicenseState State, bool IsActive, string? Notes, string? ActivationCode, DateTime? ActivationCodeExpiresAtUtc,
        bool IsActivated, DateTime? ActivatedAtUtc, DateTime? LastSeenAtUtc, string? LastSeenVersion, DateTime CreatedAtUtc,
        bool IsTrial, LicenseEdition Edition, string? HostName);
}
