using Marilog.LicenseServer.Data;

namespace Marilog.LicenseServer.DTOs
{
    public sealed record ActivityRow(DateTime AtUtc, int? CompanyId, string? CompanyName, ActivityAction Action,
        string? Details, string Actor, string? IpAddress);
}
