namespace Marilog.LicenseServer.Services.Email
{
    /// <summary>The account that sends verification codes and activation codes to portal customers.</summary>
    public sealed class EmailSettings
    {
        public string SmtpHost { get; set; } = string.Empty;
        public int SmtpPort { get; set; } = 587;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string FromEmail { get; set; } = string.Empty;
        public string? FromName { get; set; } = "Marilog";

        public bool IsComplete =>
            !string.IsNullOrWhiteSpace(SmtpHost) && SmtpPort > 0 && !string.IsNullOrWhiteSpace(FromEmail);
    }
}