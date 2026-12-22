using Marilog.Kernel.Licensing;

namespace Marilog.LicenseServer.DTOs
{
    public sealed record CompanyRow(int Id, string Name, DateOnly ExpiresOn, LicenseState State, bool IsActive,
        bool IsActivated, int ShipCount, DateTime? LastSeenAtUtc, string? LastSeenVersion, bool IsTrial);
}
