using Marilog.Contracts.DTOs.Responses;

namespace Marilog.Contracts.Interfaces.Services.SystemServices
{
    public interface IOwnerDashboardService
    {
        Task<OwnerDashboardResponse> GetAsync(CancellationToken ct = default);
    }
}