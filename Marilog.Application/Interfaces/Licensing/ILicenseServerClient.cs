using Marilog.Kernel.Licensing;

namespace Marilog.Application.Interfaces.Licensing
{
    /// <summary>
    /// Calls to the license server (Licensing:ServerUrl).
    /// A refusal or an unreachable server ends in InvalidOperationException with a message for the user.
    /// </summary>
    public interface ILicenseServerClient
    {
        Task<ActivateResponse> ActivateAsync(string activationCode, CancellationToken ct = default);
        Task<LicenseResponse> GetLicenseAsync(string companyKey, CancellationToken ct = default);
        Task<IReadOnlyList<ShipLicenseItem>> GetShipsAsync(string companyKey, CancellationToken ct = default);
        Task<LicenseResponse> IssueShipAsync(string companyKey, IssueShipLicenseRequest request, CancellationToken ct = default);
    }
}