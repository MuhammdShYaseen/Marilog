using Marilog.Ship.Domain.Entities;
using Marilog.Ship.Services.License;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Security.AccessControl;
using System.Security.Principal;

namespace Marilog.Ship.Data
{
    /// <summary>
    /// Everything the ship program keeps is in one folder, so a backup is a copy of that folder
    /// (with the program closed):
    ///   C:\Users\Public\Documents\Marilog Ship\ship.db   ← database
    ///   C:\Users\Public\Documents\Marilog Ship\Files\    ← attachments, previews, thumbnails
    /// Public Documents: visible in Explorer, the same for every Windows user on the PC, and not synced by OneDrive.
    /// </summary>
    public static class ShipDatabase
    {
        public static string DataFolder { get; } = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonDocuments), "Marilog Ship");

        public static string FilePath { get; } = Path.Combine(DataFolder, "ship.db");

        public static string FilesFolder { get; } = Path.Combine(DataFolder, "Files");

        public static string ConnectionString => $"Data Source={FilePath}";

        /// <summary>
        /// Every Windows user on the ship PC may write the data, whoever opens the program first.
        /// Run once after install (Velopack installs without admin rights, so setup can't do it).
        /// </summary>
        public static void ShareDataFolder()
        {
            try
            {
                var folder = Directory.CreateDirectory(DataFolder);
                var acl = folder.GetAccessControl();
                acl.AddAccessRule(new FileSystemAccessRule(
                    new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null),
                    FileSystemRights.Modify,
                    InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                    PropagationFlags.None,
                    AccessControlType.Allow));
                folder.SetAccessControl(acl);
            }
            catch
            {
                // The folder belongs to another Windows user: the program still works for this one.
            }
        }
        public static void Initialize(IServiceProvider provider)
        {
            Directory.CreateDirectory(DataFolder);
            Directory.CreateDirectory(FilesFolder);

            using var scope = provider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ShipContext>();
            db.Database.Migrate();
            ShipSeedData.Seed(db);

            LoadLicense(db, provider.GetRequiredService<ShipLicenseGate>());
        }

        // Records that the program ran (clock check) and loads the ship license for every save.
        // After the seed on purpose: the seed must never be stopped by an expired license.
        private static void LoadLicense(ShipContext db, ShipLicenseGate gate)
        {
            var setup = db.Set<ShipSetup>().FirstOrDefault();
            if (setup is null) return;

            setup.Seen(DateTime.UtcNow);
            db.SaveChanges();

            gate.Load(ShipLicenseGate.ReadSaved(setup.LicenseProtected),
                setup.IsCompleted || setup.LicenseProtected is not null,
                setup.LastSeenUtc);
        }
    }
}