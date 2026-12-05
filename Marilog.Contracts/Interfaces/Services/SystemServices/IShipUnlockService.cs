using Marilog.Contracts.DTOs.LicenseDTOs;

namespace Marilog.Contracts.Interfaces.Services.SystemServices
{
    /// <summary>Ship licenses and one-time unlock codes for the ship program (Marilog.Ship).</summary>
    public interface IShipUnlockService
    {
        /// <summary>
        /// The license the ship program is installed with: vessel, IMO, owner and ship key in one text.
        /// Issuing again for the same vessel gives the current expiry date (after a renewal).
        /// </summary>
        Task<ShipLicenseFileResponse> IssueShipLicenseAsync(int vesselId, CancellationToken ct = default);

        /// <summary>Vessels that already received a ship license. Empty in a build without protection.</summary>
        Task<IReadOnlyList<IssuedShipLicenseResponse>> GetShipLicensesAsync(CancellationToken ct = default);

        /// <summary>The 6-digit code that unlocks one edit for the request code shown on board.</summary>
        Task<string> GetUnlockCodeAsync(string imoNumber, string requestCode, CancellationToken ct = default);
    }
}