namespace Marilog.LicenseServer.Data
{
    public enum ActivityAction
    {
        CompanyCreated = 1,
        CompanyUpdated = 2,
        Renewed = 3,
        ActivationCodeIssued = 4,
        Activated = 5,
        Deactivated = 6,
        Reactivated = 7,
        ShipLicenseIssued = 8,
        SignInSucceeded = 9,
        SignInFailed = 10,
        CustomerRegistered = 11,
        CustomerVerified = 12,
        ReleasePublished = 13,
        EmailSettingsChanged = 14,
        CertificateIssued = 15,
        SiteSettingsChanged = 16
    }

    /// <summary>Everything that changes a subscription, plus sign-ins to this panel.</summary>
    public class ActivityLog
    {
        public long Id { get; private set; }
        public int? CompanyId { get; private set; }
        public ActivityAction Action { get; private set; }
        public string? Details { get; private set; }
        public string Actor { get; private set; } = null!;   // admin user name, or "office"
        public string? IpAddress { get; private set; }
        public DateTime AtUtc { get; private set; }

        private ActivityLog() { }

        public static ActivityLog Create(int? companyId, ActivityAction action, string? details, string actor,
            string? ipAddress, DateTime nowUtc) =>
            new()
            {
                CompanyId = companyId,
                Action = action,
                Details = details is null ? null : details[..Math.Min(details.Length, 1000)],
                Actor = actor,
                IpAddress = ipAddress,
                AtUtc = nowUtc
            };
    }
}