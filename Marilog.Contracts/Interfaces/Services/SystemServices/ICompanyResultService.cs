using Marilog.Contracts.DTOs.Responses;

namespace Marilog.Contracts.Interfaces.Services.SystemServices
{
    public interface ICompanyResultService
    {
        Task<CompanyResultResponse> GetAsync(int companyId, DateOnly from, DateOnly to, int currencyId, CancellationToken ct = default);
    }
}
