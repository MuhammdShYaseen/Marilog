using System.Text.Json;

namespace Marilog.Presentation.Claude
{
    /// <summary>
    /// The super admin's switch for Claude, kept in C:\Marilog\Config\claude-settings.json.
    /// No file, or a file that can't be read, means off.
    /// </summary>
    public sealed class ClaudeSettingsStore
    {
        private sealed record Settings(bool Enabled);

        private readonly string _filePath;
        private volatile bool _enabled;

        public ClaudeSettingsStore(IConfiguration configuration, ILogger<ClaudeSettingsStore> logger)
        {
            var configuredPath = configuration["Claude:SettingsFilePath"];
            _filePath = string.IsNullOrWhiteSpace(configuredPath)
                ? Path.Combine(AppContext.BaseDirectory, "Config", "claude-settings.json")
                : Path.GetFullPath(configuredPath);

            try
            {
                if (File.Exists(_filePath))
                    _enabled = JsonSerializer.Deserialize<Settings>(File.ReadAllText(_filePath))?.Enabled ?? false;
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
            {
                logger.LogError(ex, "Claude settings could not be read; Claude stays off: {FilePath}", _filePath);
            }
        }

        public bool Enabled => _enabled;

        public async Task SetEnabledAsync(bool enabled, CancellationToken ct = default)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
            await File.WriteAllTextAsync(_filePath, JsonSerializer.Serialize(new Settings(enabled)), ct);
            _enabled = enabled;
        }
    }
}
