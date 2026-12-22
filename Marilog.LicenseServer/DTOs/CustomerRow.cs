namespace Marilog.LicenseServer.DTOs
{
    public sealed record CustomerRow(int Id, string Email, string ContactName, string CompanyName, int? CompanyId,
        bool IsVerified, DateTime CreatedAtUtc, DateTime? LastLoginAtUtc);
}
