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

    public sealed class SwiftTransferJsonRow
    {
        public string? SwiftReference { get; set; }
        public DateOnly? TransactionDate { get; set; }
        public string? Currency { get; set; }
        public decimal? Amount { get; set; }
        public string? SenderCompany { get; set; }
        public string? ReceiverCompany { get; set; }
        public string? SenderBank { get; set; }
        public string? ReceiverBank { get; set; }
        public string? PaymentReference { get; set; }
    }

    public sealed class DocumentJsonRow
    {
        public string? Side { get; set; }
        public string? DocType { get; set; }
        public string? DocNumber { get; set; }
        public string? Reference { get; set; }
        public DateOnly? DocDate { get; set; }
        public DateOnly? DocDue { get; set; }
        public string? Currency { get; set; }
        public decimal? Total { get; set; }
        public string? Supplier { get; set; }
        public string? Buyer { get; set; }
        public string? Vessel { get; set; }
        public string? Port { get; set; }
    }


    public sealed class CertificateJsonRow
    {
        public string? Type { get; set; }
        public string? CertificateName { get; set; }
        public string? CertificateNumber { get; set; }
        public string? IssuingAuthority { get; set; }
        public DateOnly? IssueDate { get; set; }
        public DateOnly? ExpiryDate { get; set; }
        public string? Description { get; set; }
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

        public const string SwiftTransfers = """
            [
              {
                "swiftReference": "FT26330ABC123",
                "transactionDate": "2026-11-26",
                "currency": "USD",
                "amount": 25000.00,
                "senderCompany": "WKA Ocean Shipping LLC",
                "receiverCompany": "Gulf Agency Company LLC",
                "senderBank": "EBILAEAD",        // bank name or SWIFT/BIC
                "receiverBank": null,            // bank name or SWIFT/BIC
                "paymentReference": "INV-1234"
              }
            ]
            """;

        public const string Documents = """
            [
              {
                "side": "Expense",               // Expense | Revenue | AssetPurchase | AssetSale
                "docType": "PDA",                // document type code or name
                "docNumber": "INV-1234",
                "reference": null,
                "docDate": "2026-11-20",
                "docDue": null,
                "currency": "USD",
                "total": 4500.00,
                "supplier": "Gulf Agency Company LLC", // null = our own company (on revenue)
                "buyer": null,                   // null = our own company (on expenses)
                "vessel": "MARIAM",              // vessel name or IMO number
                "port": "Jebel Ali"              // port name or code
              }
            ]
            """;



        public const string VesselCertificates = """
            [
              {
                "type": "InternationalLoadLineCertificate", // certificate type from the list
                "certificateName": "International Load Line Certificate",
                "certificateNumber": "LL-12345",
                "issuingAuthority": "Bureau Veritas",
                "issueDate": "2025-03-01",
                "expiryDate": "2030-02-28",
                "description": null
              }
            ]
            """;

        public const string PersonCertificates = """
            [
              {
                "type": "StcwBasicSafetyTraining",         // certificate type from the list
                "certificateName": "Basic Safety Training",
                "certificateNumber": "BST-2024-0912",
                "issuingAuthority": "Maritime Administration",
                "issueDate": "2024-06-10",
                "expiryDate": "2029-06-09",
                "description": null
              }
            ]
            """;
    }
}