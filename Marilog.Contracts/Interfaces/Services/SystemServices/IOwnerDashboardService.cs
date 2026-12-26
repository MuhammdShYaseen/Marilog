using Marilog.Contracts.DTOs.Responses;

namespace Marilog.Contracts.Interfaces.Services.SystemServices
{
    public interface IOwnerDashboardService
    {
        Task<OwnerDashboardResponse> GetAsync(CancellationToken ct = default);

        /// <summary>The same two periods for one vessel. Documents with no vessel are not in it.</summary>
        Task<OwnerMonthResponse> GetVesselMonthAsync(int vesselId, CancellationToken ct = default);
    }
}