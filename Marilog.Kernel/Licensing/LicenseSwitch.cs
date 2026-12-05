namespace Marilog.Kernel.Licensing
{
    /// <summary>
    /// The one switch for the whole license protection — Marilog (office) and Marilog.Ship.
    ///   true  → the programs work exactly as before: no activation, no read-only, no license server.
    ///   false → full protection.
    /// It is compiled into the programs on purpose: a value in appsettings could be changed by any customer.
    /// Office and ship builds must use the same value (they share this file).
    /// </summary>
    public static class LicenseSwitch
    {
        public static readonly bool RunWithoutLicense = false;
    }
}