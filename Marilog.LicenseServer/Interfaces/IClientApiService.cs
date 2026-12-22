using Marilog.Kernel.Licensing;

namespace Marilog.LicenseServer.Interfaces
{
    public interface IClientApiService
    {
        Task<ActivateResponse> ActivateAsync(ActivateRequest request, string? appVersion, string? ip, CancellationToken ct);
        Task<ActivateResponse> GetLicenseAsync(string? companyKey, string? appVersion, CancellationToken ct);
        Task<IReadOnlyList<ShipLicenseItem>> GetShipsAsync(string? companyKey, CancellationToken ct);
        Task<LicenseResponse> IssueShipAsync(string? companyKey, IssueShipLicenseRequest request, string? ip,
            CancellationToken ct);
        Task<CertificateResponse> GetCertificateAsync(string? companyKey, CertificateRequest request, CancellationToken ct);
    }
}
