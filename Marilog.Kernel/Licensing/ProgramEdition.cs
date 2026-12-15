namespace Marilog.Kernel.Licensing
{
    /// <summary>
    /// Which Marilog program is running. Set once at startup by the program's own code (Marilog Personal);
    /// the server never sets it. Code, not a setting: a customer could edit a setting to accept a cheaper license.
    /// </summary>
    public static class ProgramEdition
    {
        public static LicenseEdition Current { get; private set; } = LicenseEdition.Server;

        public static void Set(LicenseEdition edition) => Current = edition;

        /// <summary>Server takes Server licenses only; the Personal program takes Personal and Academic.</summary>
        public static bool Accepts(LicenseEdition license) => Current == LicenseEdition.Server
            ? license == LicenseEdition.Server
            : license is LicenseEdition.Personal or LicenseEdition.Academic;
    }
}