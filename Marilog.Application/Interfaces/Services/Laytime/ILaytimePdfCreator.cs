using Marilog.Domain.Entities.LaytimeEntities;

namespace Marilog.Application.Interfaces.Services.Laytime
{
    /// <summary>The PDF side of the laytime reports. Implemented in Infrastructure, where QuestPDF lives.</summary>
    public interface ILaytimePdfCreator
    {
        byte[] GenerateLaytimeSummaryPdf(LaytimeCalculation calculation, CharterTerms charterTerms, LaytimeReportHeader header);

        byte[] GenerateLaytimeDetailedPdf(LaytimeCalculation calculation, CharterTerms charterTerms, LaytimeReportHeader header);

        byte[] GenerateLaytimeDelayPdf(LaytimeCalculation calculation, CharterTerms charterTerms, LaytimeReportHeader header);
    }
}
