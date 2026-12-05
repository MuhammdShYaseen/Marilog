using Marilog.Contracts.DTOs.LicenseDTOs;

namespace Marilog.Contracts.Interfaces.Services.SystemServices
{
    /// <summary>The Marilog subscription of this installation.</summary>
    public interface ILicenseService
    {
        Task<LicenseStatusResponse> GetStatusAsync(CancellationToken ct = default);

        /// <summary>One-time code from the provider → company key + license from the license server.</summary>
        Task<LicenseStatusResponse> ActivateAsync(ActivateLicenseRequest request, CancellationToken ct = default);

        /// <summary>Asks the license server now (it is also done once a day in the background).</summary>
        Task<LicenseStatusResponse> RefreshAsync(CancellationToken ct = default);
    }
}