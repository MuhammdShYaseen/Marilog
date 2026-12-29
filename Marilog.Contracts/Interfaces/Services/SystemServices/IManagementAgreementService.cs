using Marilog.Contracts.DTOs.Requests.ManagementAgreementDTOs;
using Marilog.Contracts.DTOs.Responses;

namespace Marilog.Contracts.Interfaces.Services.SystemServices
{
    public interface IManagementAgreementService
    {
        Task<IReadOnlyList<ManagementAgreementResponse>> GetByVesselAsync(int vesselId, CancellationToken ct = default);

        Task<ManagementAgreementResponse> CreateAsync(ManagementAgreementRequest request, CancellationToken ct = default);
        Task UpdateAsync(int id, ManagementAgreementRequest request, CancellationToken ct = default);
        Task DeleteAsync(int id, CancellationToken ct = default);
    }
}
