namespace Marilog.Web.Client.Common
{
    // Field names written in the pasted JSON. Names and codes instead of ids:
    // the page matches them to database records before posting.

    public sealed class CountryJsonRow
    {
        public string? Code { get; set; }
        public string? Name { get; set; }
    }

    public sealed class DocumentTypeJsonRow
    {
        public string? Code { get; set; }
        public string? Name { get; set; }
        public int? SortOrder { get; set; }
    }

    public sealed class CompanyJsonRow
    {
        public string? Name { get; set; }
        public string? RegistrationNumber { get; set; }
        public string? Country { get; set; }
        public string? ContactName { get; set; }
        public string? Address { get; set; }
        public string? WebSite { get; set; }
    }

    public sealed class BankJsonRow
    {
        public string? Name { get; set; }
        public string? ShortName { get; set; }
        public string? LegalName { get; set; }
        public string? ParentBank { get; set; }
        public string? SwiftBic { get; set; }
        public string? BranchCode { get; set; }
        public string? ClearingCode { get; set; }
        public string? NationalBankCode { get; set; }
        public string? Country { get; set; }
        public string? City { get; set; }
        public string? Address { get; set; }
        public string? Website { get; set; }
        public string? Note { get; set; }
    }

    public sealed class PersonJsonRow
    {
        public string? FullName { get; set; }
        public string? Nationality { get; set; }
        public string? PassportNo { get; set; }
        public DateOnly? PassportExpiry { get; set; }
        public string? SeamanBookNo { get; set; }
        public DateOnly? DateOfBirth { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? BankName { get; set; }
        public string? Iban { get; set; }
        public string? BankSwiftCode { get; set; }
    }

    /// <summary>Sample JSON per entity — the dialog placeholder and the AI prompt.</summary>
    public static class JsonImportTemplates
    {
        public const string Countries = """
            [
              { "code": "AE", "name": "United Arab Emirates" }
            ]
            """;

        public const string DocumentTypes = """
            [
              { "code": "PDA", "name": "Proforma Disbursement Account", "sortOrder": 0 }
            ]
            """;

        public const string Companies = """
            [
              {
                "name": "Gulf Agency Company LLC",
                "registrationNumber": null,
                "country": "AE",
                "contactName": null,
                "address": null,
                "webSite": null
              }
            ]
            """;

        public const string Banks = """
            [
              {
                "name": "Emirates NBD",
                "shortName": "ENBD",
                "legalName": null,
                "parentBank": null,
                "swiftBic": "EBILAEAD",
                "branchCode": null,
                "clearingCode": null,
                "nationalBankCode": null,
                "country": "AE",
                "city": "Dubai",
                "address": null,
                "website": null,
                "note": null
              }
            ]
            """;

        public const string Persons = """
            [
              {
                "fullName": "JOHN SMITH",
                "nationality": "IN",
                "passportNo": "Z1234567",
                "passportExpiry": "2030-05-31",
                "seamanBookNo": null,
                "dateOfBirth": "1985-02-14",
                "phone": null,
                "email": null,
                "bankName": null,
                "iban": null,
                "bankSwiftCode": null
              }
            ]
            """;
    }
}