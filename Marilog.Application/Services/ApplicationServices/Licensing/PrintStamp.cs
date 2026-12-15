using Marilog.Kernel.Licensing;

namespace Marilog.Application.Services.ApplicationServices.Licensing
{
    /// <summary>
    /// The edition and license line printed at the foot of every PDF Marilog makes.
    /// Kept up to date by LicenseGate.Load (startup, activation, every refresh).
    /// </summary>
    public static class PrintStamp
    {
        private static volatile string? _text;

        public static string Text => _text ?? $"Marilog {ProgramEdition.Current}";

        internal static void Update(CompanyLicense? license)
        {
            var accepted = license is not null && ProgramEdition.Accepts(license.Edition);
            var edition = accepted ? license!.Edition : ProgramEdition.Current;

            var licenseLine = license switch
            {
                null => LicenseSwitch.RunWithoutLicense ? null : "Unlicensed copy",
                _ when !accepted => "License not valid for this edition",
                { Edition: LicenseEdition.Academic } => $"Academic license, not for commercial use · {license.CompanyName}",
                _ => $"Commercial license · {license.CompanyName}"
            };

            _text = licenseLine is null ? $"Marilog {edition}" : $"Marilog {edition} · {licenseLine}";
        }
    }
}