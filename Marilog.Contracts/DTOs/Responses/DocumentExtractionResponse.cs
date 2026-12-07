using Marilog.Contracts.DTOs.Requests.DocumentDTOs;

namespace Marilog.Contracts.DTOs.Responses
{
    // Rows of the "Import documents" dialog (filled from pasted JSON).
    public sealed record ExtractionResult(
        string FileName,
        IReadOnlyList<int> Pages,
        CreateDocumentRequest Payload,
        IReadOnlyList<string> Unresolved,
        IReadOnlyList<string> Warnings);

    public sealed record LookupItem(int Id, string Name);

    public sealed record ExtractionLookups(
    IReadOnlyList<LookupItem> DocTypes,
    IReadOnlyList<LookupItem> Currencies,
    IReadOnlyList<LookupItem> Companies,
    IReadOnlyList<LookupItem> Vessels,
    IReadOnlyList<LookupItem> Ports);

    public sealed record ExtractionResponse(
        IReadOnlyList<ExtractionResult> Documents,
        IReadOnlyList<string> Notes,
        ExtractionLookups Lookups);
}