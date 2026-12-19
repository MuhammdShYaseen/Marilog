namespace Marilog.Kernel
{
    /// <summary>
    /// The one data folder of every Marilog program on a computer: C:\Marilog.
    /// Outside the program folders: an update replaces those, and the data must survive it.
    ///   Db        database files (Personal)
    ///   Files     attachments
    ///   Backup    backups (staging for the office, zips for the ship)
    ///   Logs, Keys, Config, MapTiles
    ///   Tools     OCR tools (Python + OCRmyPDF, Tesseract, Ghostscript), shared by every program
    ///   Ship      the ship program: ship.db and its files
    /// The office database is MarilogDb in every edition.
    /// </summary>
    public static class MarilogPaths
    {
        public const string Root = @"C:\Marilog";
        public const string DatabaseName = "MarilogDb";

        public static string Db => Path.Combine(Root, "Db");
        public static string Files => Path.Combine(Root, "Files");
        public static string Backup => Path.Combine(Root, "Backup");
        public static string Logs => Path.Combine(Root, "Logs");
        public static string Keys => Path.Combine(Root, "Keys");
        public static string Config => Path.Combine(Root, "Config");
        public static string MapTiles => Path.Combine(Root, "MapTiles");
        public static string Ship => Path.Combine(Root, "Ship");
        public static string Tools => Path.Combine(Root, "Tools");

        /// <summary>The office folders (the ship program makes its own).</summary>
        public static void CreateOfficeFolders()
        {
            foreach (var folder in new[] { Db, Files, Backup, Logs, Keys, Config, MapTiles })
                Directory.CreateDirectory(folder);
        }
    }
}