using Marilog.Kernel.Licensing;

namespace Marilog.Application.Interfaces.Licensing
{
    /// <summary>
    /// Calls to the license server (Licensing:ServerUrl).
    /// A refusal or an unreachable server ends in InvalidOperationException with a message for the user;
    /// a key the server no longer knows (401) ends in LicenseKeyReplacedException.
    /// </summary>
    public interface ILicenseServerClient
    {
        Task<ActivateResponse> ActivateAsync(string activationCode, CancellationToken ct = default);
        Task<ActivateResponse> GetLicenseAsync(string companyKey, CancellationToken ct = default);
        Task<IReadOnlyList<ShipLicenseItem>> GetShipsAsync(string companyKey, CancellationToken ct = default);
        Task<LicenseResponse> IssueShipAsync(string companyKey, IssueShipLicenseRequest request, CancellationToken ct = default);
        Task<CertificateResponse> GetCertificateAsync(string companyKey, CertificateRequest request, CancellationToken ct = default);
    }
}