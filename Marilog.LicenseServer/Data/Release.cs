namespace Marilog.LicenseServer.Data
{
    public enum ReleaseProduct
    {
        Ship = 1,
        OfficePersonal = 2,
        OfficeServer = 3
    }

    /// <summary>
    /// One published version of a program. Its files are in App_Data/releases/{Product}/:
    /// for Velopack programs that folder is also the update feed (/updates/{Product}/).
    /// </summary>
    public class Release
    {
        public int Id { get; private set; }
        public ReleaseProduct Product { get; private set; }
        public string Version { get; private set; } = null!;
        public string? Notes { get; private set; }

        /// <summary>The file customers download from the portal (the installer).</summary>
        public string SetupFileName { get; private set; } = null!;

        public DateTime PublishedAtUtc { get; private set; }
        public string PublishedBy { get; private set; } = null!;

        private Release() { }

        public static Release Create(ReleaseProduct product, string version, string? notes, string setupFileName,
            string publishedBy, DateTime nowUtc)
        {
            if (!Enum.IsDefined(product)) throw new ArgumentException("Unknown program.");
            ArgumentException.ThrowIfNullOrWhiteSpace(version);
            if (version.Trim().Length > 30) throw new ArgumentException("The version is longer than 30 characters.");
            ArgumentException.ThrowIfNullOrWhiteSpace(setupFileName);

            return new Release
            {
                Product = product,
                Version = version.Trim(),
                Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
                SetupFileName = setupFileName,
                PublishedBy = publishedBy,
                PublishedAtUtc = nowUtc
            };
        }
    }
}