namespace Marilog.LicenseServer.Services.Https
{
    /// <summary>The "Https" settings. CloudflareToken (DNS:Edit on Domain only) is never written in a file in Git.</summary>
    public sealed class HttpsSettings
    {
        public string Domain { get; set; } = "";
        public string CloudflareZoneId { get; set; } = "";
        public string CloudflareToken { get; set; } = "";
        public string AcmeEmail { get; set; } = "";          // Let's Encrypt writes here about problems
        public string AccountKeyFile { get; set; } = "";     // set in Program.cs: next to the database

        public bool IsConfigured =>
            Domain != "" && CloudflareZoneId != "" && CloudflareToken != "" && AcmeEmail != "";
    }
}