namespace Marilog.LicenseServer.Services.Site
{
    /// <summary>
    /// The texts of the public site that change without a new version of the program.
    /// An empty field is simply not shown.
    /// </summary>
    public sealed class SiteSettings
    {
        public string? ContactEmail { get; set; }
        public string? Phone { get; set; }
        public string? LegalName { get; set; }        // footer: © 2026 ...; "Marilog" when empty
        public string? Address { get; set; }

        // As written on the page, for example "USD 1,200 a year". Empty: "Yearly subscription".
        public string? ServerPrice { get; set; }
        public string? PersonalPrice { get; set; }
    }
}
