namespace Marilog.Kernel.Licensing
{
    /// <summary>Signed by the license server, read by Marilog (office). One per company.
    /// Edition: missing in licenses signed before editions existed → Server.</summary>
    public sealed record CompanyLicense(
        int CompanyId,
        string CompanyName,
        DateTime IssuedAtUtc,
        DateTime ExpiresAtUtc,
        int GraceDays,
        LicenseEdition Edition = LicenseEdition.Server);

    /// <summary>
    /// Signed by the license server at the office's request, read by Marilog.Ship.
    /// The vessel name, IMO and owner come from here and cannot be changed on board.
    /// CompanyName = the subscriber (management company); OwnerCompanyName = the vessel's owner in Marilog.
    /// ShipKey = ShipUnlockRules.ShipKey(company unlock secret, IMO) — used for the 6-digit unlock codes.
    /// </summary>
    public sealed record ShipLicense(
        int CompanyId,
        string CompanyName,
        string OwnerCompanyName,
        string ImoNumber,
        string VesselName,
        string ShipKey,
        DateTime IssuedAtUtc,
        DateTime ExpiresAtUtc,
        int GraceDays);

    public enum LicenseState
    {
        Valid = 1,
        ExpiringSoon = 2,   // last 30 days before expiry — warning only
        Grace = 3,          // expired, still working during the grace days
        Expired = 4         // read only
    }
}