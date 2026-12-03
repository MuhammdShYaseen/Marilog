namespace Marilog.LicenseServer.Data
{
    /// <summary>A vessel that received a ship license. Record only — there is no limit on vessels.</summary>
    public class IssuedShipLicense
    {
        public int Id { get; private set; }
        public int CompanyId { get; private set; }
        public Company Company { get; private set; } = null!;
        public string ImoNumber { get; private set; } = null!;
        public string VesselName { get; private set; } = null!;
        public DateTime FirstIssuedAtUtc { get; private set; }
        public DateTime LastIssuedAtUtc { get; private set; }
        public int IssueCount { get; private set; }

        private IssuedShipLicense() { }

        public static IssuedShipLicense Create(int companyId, string imoNumber, string vesselName, DateTime nowUtc) =>
            new()
            {
                CompanyId = companyId,
                ImoNumber = imoNumber,
                VesselName = vesselName,
                FirstIssuedAtUtc = nowUtc,
                LastIssuedAtUtc = nowUtc,
                IssueCount = 1
            };

        public void Reissue(string vesselName, DateTime nowUtc)
        {
            VesselName = vesselName;
            LastIssuedAtUtc = nowUtc;
            IssueCount++;
        }
    }
}