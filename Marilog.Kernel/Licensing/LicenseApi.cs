using System.Net;
using System.Net.Sockets;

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
        public const string CertificateRoute = "api/v1/certificate";
    }

    public sealed record ActivateRequest(string ActivationCode);

    // Activation and every refresh: the key changes each time, so only one installation can hold it.
    public sealed record ActivateResponse(string CompanyKey, string License);
    public sealed record LicenseResponse(string License);
    public sealed record IssueShipLicenseRequest(string ImoNumber, string VesselName, string OwnerCompanyName, string ShipKey);
    public sealed record ShipLicenseItem(string ImoNumber, string VesselName, DateTime FirstIssuedAtUtc,
        DateTime LastIssuedAtUtc, int IssueCount);

    // Marilog Server only: its HTTPS name (wka-ocean.marilog.app) points at LocalIp. The certificate comes
    // once the license server has it (a few minutes after the first call), then again after each renewal.
    public sealed record CertificateRequest(string LocalIp);
    public sealed record CertificateResponse(string Host, string? CertificatePem, string? PrivateKeyPem);

    public sealed record LicenseApiError(string Error);

    public static class HttpsRules
    {
        /// <summary>10.x, 172.16–31.x, 192.168.x: the only addresses a Marilog HTTPS name may point at.</summary>
        public static bool IsPrivateIPv4(string? ip)
        {
            if (!IPAddress.TryParse(ip, out var address) || address.AddressFamily != AddressFamily.InterNetwork
                || address.ToString() != ip)
                return false;

            var b = address.GetAddressBytes();
            return b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168);
        }
    }
}