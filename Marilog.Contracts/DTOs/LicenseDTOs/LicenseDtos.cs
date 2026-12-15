using Marilog.Kernel.Licensing;

namespace Marilog.Contracts.DTOs.LicenseDTOs
{
    /// <param name="ProtectionEnabled">False in a build made with LicenseSwitch.RunWithoutLicense.</param>
    /// <param name="State">Null when not activated.</param>
    /// <param name="CanWrite">False → Marilog is read only.</param>
    /// <param name="Message">Shown in the banner and on the License page; null when all is in order.</param>     
    /// <param name="Edition">Null when not activated.</param>
    /// <param name="PrintStamp">The edition and license line for anything printed in the browser.</param>
    public sealed record LicenseStatusResponse(
        bool ProtectionEnabled,
        bool IsActivated,
        LicenseState? State,
        bool CanWrite,
        string? CompanyName,
        DateTime? ExpiresAtUtc,
        int? GraceDays,
        DateTime? LastRefreshUtc,
        string? Message,
        LicenseEdition? Edition,
        string PrintStamp);

    public sealed record ActivateLicenseRequest(string ActivationCode);

    /// <summary>A ship license ready to send to the master: paste the text or open the file.</summary>
    public sealed record ShipLicenseFileResponse(string VesselName, string ImoNumber, string License, string FileName);

    /// <summary>A vessel that already received a ship license (from the license server).</summary>
    public sealed record IssuedShipLicenseResponse(string ImoNumber, string VesselName, DateTime LastIssuedAtUtc);
}