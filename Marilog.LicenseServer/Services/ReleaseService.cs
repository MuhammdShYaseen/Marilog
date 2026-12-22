using Marilog.LicenseServer.Data;
using Marilog.LicenseServer.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Marilog.LicenseServer.Services
{
    /// <summary>
    /// Published programs. Files go to {Releases:Folder}/{Product}/ (default App_Data/releases):
    /// the portal downloads the installer from there, and the same folder is the public Velopack
    /// update feed at /updates/{Product}/ (releases.win.json + .nupkg files).
    /// </summary>
    public class ReleaseService : IReleaseService
    {
        private readonly IDbContextFactory<LicenseDbContext> _dbFactory;
        private readonly IConfiguration _configuration;
        private readonly IHostEnvironment _environment;

        public ReleaseService(IDbContextFactory<LicenseDbContext> dbFactory, IConfiguration configuration,
            IHostEnvironment environment)
        {
            _dbFactory = dbFactory;
            _configuration = configuration;
            _environment = environment;
        }

        public const long MaxUploadBytes = 2L * 1024 * 1024 * 1024;

        public string Root => RootFolder(_configuration, _environment);

        public static string RootFolder(IConfiguration configuration, IHostEnvironment environment)
        {
            var configured = configuration["Releases:Folder"];
            return string.IsNullOrWhiteSpace(configured)
                ? Path.Combine(environment.ContentRootPath, "App_Data", "releases")
                : Path.GetFullPath(configured);
        }

        public static string Title(ReleaseProduct product) => product switch
        {
            ReleaseProduct.Ship => "Marilog Ship",
            ReleaseProduct.OfficePersonal => "Marilog Personal",
            ReleaseProduct.OfficeServer => "Marilog Server",
            _ => product.ToString()
        };

        /// <summary>
        /// Saves every file of the release (all the files `vpk pack` produced) and records it.
        /// The installer is the only file, or the one ending in "Setup.exe".
        /// </summary>
        public async Task<Release> PublishAsync(ReleaseProduct product, string? version, string? notes,
            IReadOnlyList<IFormFile> files, string publishedBy, CancellationToken ct)
        {
            if (files.Count == 0) throw new InvalidOperationException("Choose the files of the release.");
            if (string.IsNullOrWhiteSpace(version)) throw new InvalidOperationException("The version is required.");

            var names = files.Select(f => Path.GetFileName(f.FileName)).ToList();
            var setup = names.Count == 1
                ? names[0]
                : names.FirstOrDefault(n => n.EndsWith("Setup.exe", StringComparison.OrdinalIgnoreCase))
                  ?? throw new InvalidOperationException("Include the installer (the file ending in Setup.exe).");

            var folder = Path.Combine(Root, product.ToString());
            Directory.CreateDirectory(folder);

            // Same names replace the old files (releases.win.json, Setup.exe); older .nupkg files stay for deltas.
            for (var i = 0; i < files.Count; i++)
            {
                var target = Path.Combine(folder, names[i]);
                var temporary = target + ".uploading";
                await using (var stream = File.Create(temporary))
                    await files[i].CopyToAsync(stream, ct);
                File.Move(temporary, target, overwrite: true);
            }

            var now = DateTime.UtcNow;
            Release release;
            try
            {
                release = Release.Create(product, version, notes, setup, publishedBy, now);
            }
            catch (ArgumentException ex)
            {
                throw new InvalidOperationException(ex.Message.Split(" (Parameter", 2)[0]);
            }

            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            db.Releases.Add(release);
            db.ActivityLogs.Add(ActivityLog.Create(null, ActivityAction.ReleasePublished,
                $"{Title(product)} {release.Version} — {files.Count} file(s)", publishedBy, null, now));
            await db.SaveChangesAsync(ct);
            return release;
        }

        /// <summary>The newest release of each program.</summary>
        public async Task<List<Release>> GetLatestAsync(CancellationToken ct = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            var all = await db.Releases.AsNoTracking().ToListAsync(ct);
            return all.GroupBy(x => x.Product)
                      .Select(g => g.OrderByDescending(x => x.PublishedAtUtc).First())
                      .ToList();
        }

        public async Task<List<Release>> GetAllAsync(CancellationToken ct = default)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            var all = await db.Releases.AsNoTracking().ToListAsync(ct);
            return all.OrderByDescending(x => x.PublishedAtUtc).ToList();
        }

        /// <summary>Full path of the latest installer, or null when nothing was published yet.</summary>
        public async Task<(string Path, string FileName)?> GetLatestSetupAsync(ReleaseProduct product, CancellationToken ct)
        {
            var latest = (await GetLatestAsync(ct)).FirstOrDefault(x => x.Product == product);
            if (latest is null) return null;

            var path = Path.Combine(Root, product.ToString(), latest.SetupFileName);
            return File.Exists(path) ? (path, latest.SetupFileName) : null;
        }
    }
}