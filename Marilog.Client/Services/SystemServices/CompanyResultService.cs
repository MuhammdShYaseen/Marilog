using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;

namespace Marilog.Client.Services.SystemServices
{
    public class CompanyResultService : ICompanyResultService
    {
        private readonly HttpClient _http;

        public CompanyResultService(HttpClient http) => _http = http;

        public async Task<CompanyResultResponse> GetAsync(int companyId, DateOnly from, DateOnly to, int currencyId, CancellationToken ct = default)
            => (await _http.GetApiAsync<CompanyResultResponse>(
                $"api/company-results/{companyId}?from={from:O}&to={to:O}&currencyId={currencyId}", ct))!;
    }
}
