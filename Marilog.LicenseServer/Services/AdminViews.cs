using Marilog.Kernel.Licensing;
using Marilog.LicenseServer.Data;

namespace Marilog.LicenseServer.Services
{
    public sealed record CompanyRow(int Id, string Name, DateOnly ExpiresOn, LicenseState State, bool IsActive,
     bool IsActivated, int ShipCount, DateTime? LastSeenAtUtc, string? LastSeenVersion, bool IsTrial);

    public sealed record CompanyView(int Id, string Name, DateOnly ExpiresOn, int OfficeGraceDays, int ShipGraceDays,
        LicenseState State, bool IsActive, string? Notes, string? ActivationCode, DateTime? ActivationCodeExpiresAtUtc,
               bool IsActivated, DateTime? ActivatedAtUtc, DateTime? LastSeenAtUtc, string? LastSeenVersion, DateTime CreatedAtUtc,
               bool IsTrial, LicenseEdition Edition, string? HostName);

    public sealed record CustomerRow(int Id, string Email, string ContactName, string CompanyName, int? CompanyId,
        bool IsVerified, DateTime CreatedAtUtc, DateTime? LastLoginAtUtc);

    public sealed record ShipRow(int CompanyId, string CompanyName, string ImoNumber, string VesselName,
        DateTime FirstIssuedAtUtc, DateTime LastIssuedAtUtc, int IssueCount);

    public sealed record ActivityRow(DateTime AtUtc, int? CompanyId, string? CompanyName, ActivityAction Action,
        string? Details, string Actor, string? IpAddress);

    public sealed record DashboardView(int Active, int ExpiringSoon, int InGrace, int Expired, int Inactive,
        int NotActivated, int Ships, List<CompanyRow> NeedAttention, List<ActivityRow> RecentActivity);

    /// <summary>Bound by the company dialog.</summary>
    public sealed class CompanyForm
    {
        public LicenseEdition Edition { get; set; } = LicenseEdition.Server;
        public string Name { get; set; } = string.Empty;
        public DateTime? ExpiresOn { get; set; } = DateTime.UtcNow.Date.AddYears(1);
        public int OfficeGraceDays { get; set; } = LicenseRules.DefaultOfficeGraceDays;
        public int ShipGraceDays { get; set; } = LicenseRules.DefaultShipGraceDays;
        public string? Notes { get; set; }
        public string? ShortName { get; set; }   // Server: wka in wka.marilog.app; empty = the first word of the name
    }
}