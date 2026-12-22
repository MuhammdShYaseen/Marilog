using System.Text.Encodings.Web;
using System.Text.Json;

namespace Marilog.LicenseServer.Services.Site
{
    /// <summary>
    /// The site settings in their own readable file; edit it from the "Site settings" page or by hand.
    /// Read on every page view, so a change shows at once, without a restart.
    /// File: Site:SettingsFilePath, default App_Data/site-settings.json.
    /// </summary>
    public sealed class SiteSettingsStore
    {
        private static readonly JsonSerializerOptions Json = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping   // keeps "é" and "&" readable in the file
        };

        private readonly ILogger<SiteSettingsStore> _logger;
        private readonly string _filePath;
        private readonly SemaphoreSlim _lock = new(1, 1);

        public SiteSettingsStore(IConfiguration configuration, IHostEnvironment environment, ILogger<SiteSettingsStore> logger)
        {
            _logger = logger;

            var configured = configuration["Site:SettingsFilePath"];
            _filePath = string.IsNullOrWhiteSpace(configured)
                ? Path.Combine(environment.ContentRootPath, "App_Data", "site-settings.json")
                : Path.GetFullPath(configured);
        }

        /// <summary>A missing or broken file never stops the public pages: they show without these texts.</summary>
        public async Task<SiteSettings> GetAsync(CancellationToken ct = default)
        {
            await _lock.WaitAsync(ct);
            try
            {
                if (!File.Exists(_filePath)) return new SiteSettings();

                return JsonSerializer.Deserialize<SiteSettings>(await File.ReadAllTextAsync(_filePath, ct), Json) ?? new SiteSettings();
            }
            catch (Exception ex) when (ex is JsonException or IOException)
            {
                _logger.LogError(ex, "The site settings file could not be read ({File}).", _filePath);
                return new SiteSettings();
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task SaveAsync(SiteSettings settings, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(settings);

            await _lock.WaitAsync(ct);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);

                var temporary = $"{_filePath}.{Guid.NewGuid():N}.tmp";
                await File.WriteAllTextAsync(temporary, JsonSerializer.Serialize(settings, Json), ct);
                File.Move(temporary, _filePath, overwrite: true);
            }
            finally
            {
                _lock.Release();
            }
        }
    }
}
