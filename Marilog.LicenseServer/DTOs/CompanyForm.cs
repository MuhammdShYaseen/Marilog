using Marilog.Kernel.Licensing;

namespace Marilog.LicenseServer.DTOs
{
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
