using Marilog.Kernel.Enums;

namespace Marilog.Contracts.DTOs.Requests.CompanyDTOs
{
    public sealed record CompanyLegalDetailsRequest(PartyKind PartyKind, LegalForm LegalForm, DateOnly? FoundedOrBornOn);

    // Positive = undistributed profit, negative = uncovered loss. Currency and date are required unless it is 0.
    public sealed record CompanyOpeningBalanceRequest(decimal Amount, int? CurrencyId, DateOnly? Date);
}
