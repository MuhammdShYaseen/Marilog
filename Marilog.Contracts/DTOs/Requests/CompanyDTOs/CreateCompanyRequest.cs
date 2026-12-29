namespace Marilog.Contracts.DTOs.Requests.CompanyDTOs
{
    public class CreateCompanyRequest
    {
        public string? RegistrationNumber { get; set; }
        public string CompanyName { get; set; } = default!;
        public int? CountryId { get; set; }
        public string? ContactName { get; set; }
        public string? Address { get; set; }
        public string? WebSite { get; set; }

        // Null = the defaults: a company, legal form unknown, no opening balance.
        public CompanyLegalDetailsRequest? LegalDetails { get; set; }
        public CompanyOpeningBalanceRequest? OpeningBalance { get; set; }
    }
}
