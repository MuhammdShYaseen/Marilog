namespace Marilog.LicenseServer.DTOs
{
    public sealed record ShipRow(int CompanyId, string CompanyName, string ImoNumber, string VesselName,
        DateTime FirstIssuedAtUtc, DateTime LastIssuedAtUtc, int IssueCount);
}
