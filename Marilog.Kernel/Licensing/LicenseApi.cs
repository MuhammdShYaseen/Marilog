namespace Marilog.Kernel.Licensing
{
    /// <summary>Routes and messages of the license server API, shared by the server and its callers.</summary>
    public static class LicenseApi
    {
        public const string CompanyKeyHeader = "X-Company-Key";
        public const string AppVersionHeader = "X-App-Version";

        public const string ActivateRoute = "api/v1/activate";
        public const string LicenseRoute = "api/v1/license";
        public const string ShipsRoute = "api/v1/ships";
    }

    public sealed record ActivateRequest(string ActivationCode);

    // Activation and every refresh: the key changes each time, so only one installation can hold it.
    public sealed record ActivateResponse(string CompanyKey, string License);
    public sealed record LicenseResponse(string License);
    public sealed record IssueShipLicenseRequest(string ImoNumber, string VesselName, string OwnerCompanyName, string ShipKey);
    public sealed record ShipLicenseItem(string ImoNumber, string VesselName, DateTime FirstIssuedAtUtc,
        DateTime LastIssuedAtUtc, int IssueCount);

    public sealed record LicenseApiError(string Error);
}