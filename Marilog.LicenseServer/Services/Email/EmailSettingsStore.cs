using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;

namespace Marilog.LicenseServer.Services.Email
{
    /// <summary>
    /// Email settings in their own file, apart from appsettings — as Marilog keeps its notification
    /// email settings. The content is encrypted (it holds the password); edit it from the
    /// "Email settings" page. File: Email:SettingsFilePath, default App_Data/email-settings.json.
    /// </summary>
    public sealed class EmailSettingsStore
    {
        private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };

        private readonly IDataProtector _protector;
        private readonly string _filePath;
        private readonly SemaphoreSlim _lock = new(1, 1);

        public EmailSettingsStore(IDataProtectionProvider dataProtection, IConfiguration configuration,
            IHostEnvironment environment)
        {
            _protector = dataProtection.CreateProtector("Marilog.LicenseServer.EmailSettings");

            var configured = configuration["Email:SettingsFilePath"];
            _filePath = string.IsNullOrWhiteSpace(configured)
                ? Path.Combine(environment.ContentRootPath, "App_Data", "email-settings.json")
                : Path.GetFullPath(configured);
        }

        public async Task<EmailSettings> GetAsync(CancellationToken ct = default)
        {
            await _lock.WaitAsync(ct);
            try
            {
                if (!File.Exists(_filePath)) return new EmailSettings();

                var file = JsonSerializer.Deserialize<EncryptedFile>(await File.ReadAllTextAsync(_filePath, ct), Json);
                if (string.IsNullOrWhiteSpace(file?.Data)) return new EmailSettings();

                return JsonSerializer.Deserialize<EmailSettings>(_protector.Unprotect(file.Data), Json) ?? new EmailSettings();
            }
            catch (Exception ex) when (ex is JsonException or CryptographicException or FormatException)
            {
                throw new InvalidOperationException(
                    $"The email settings file could not be read ({_filePath}). Save the settings again from the Email settings page.", ex);
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task SaveAsync(EmailSettings settings, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(settings);

            await _lock.WaitAsync(ct);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);

                var file = new EncryptedFile { Data = _protector.Protect(JsonSerializer.Serialize(settings, Json)) };
                var temporary = $"{_filePath}.{Guid.NewGuid():N}.tmp";

                await File.WriteAllTextAsync(temporary, JsonSerializer.Serialize(file, Json), ct);
                File.Move(temporary, _filePath, overwrite: true);
            }
            finally
            {
                _lock.Release();
            }
        }

        private sealed class EncryptedFile
        {
            public string Data { get; set; } = string.Empty;
        }
    }
}