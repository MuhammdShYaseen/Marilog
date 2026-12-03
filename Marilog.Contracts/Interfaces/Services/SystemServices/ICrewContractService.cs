using Marilog.Contracts.DTOs.Reports.CrewContractReports;
using Marilog.Contracts.DTOs.Requests.CrewDTOs;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Kernel.Enums;
using Marilog.Kernel.Primitives;

namespace Marilog.Contracts.Interfaces.Services.SystemServices
{
    public interface ICrewContractService
    {
        // ── Queries ───────────────────────────────────────────────────────────────
        Task<CrewContractResponse?>              GetByIdAsync(int id, CancellationToken ct = default);
        Task<IReadOnlyList<CrewContractResponse>> GetByPersonAsync(int personId, CancellationToken ct = default);
        Task<IReadOnlyList<CrewContractResponse>> GetByVesselAsync(int vesselId, CancellationToken ct = default);
        Task<IReadOnlyList<CrewContractResponse>> GetActiveByVesselAsync(int vesselId, CancellationToken ct = default);
        Task<CrewContractResponse?>              GetActiveMasterAsync(int vesselId, CancellationToken ct = default);
        Task<IReadOnlyList<CrewContractResponse>> GetActiveOnDateAsync(DateOnly date, CancellationToken ct = default);
        Task<Result> SetWagesPaidByAsync(int id, WagesPaidBy wagesPaidBy, CancellationToken ct = default);
        Task<IReadOnlyList<CrewContractResponse>> GetAllAsync(CancellationToken ct = default);

        // ── Commands ─────────────────────────────────────────────────────────────
        Task<CrewContractResponse> CreateAsync(int durationInMonth, int personId, int vesselId, int rankId,
                                       decimal monthlyWage, DateOnly signOnDate,
                                       int? signOnPort = null, string? notes = null,
                                       CancellationToken ct = default);

        Task<IReadOnlyList<CrewContractResponse>> CreateRangeAsync(
                                                IEnumerable<CreateCrewContractRequest> commands,
                                                CancellationToken ct = default);
        Task <Result>   UpdateAsync(int id, int durationInMonth, int personId, int vesselId, int rankId,
                                       decimal monthlyWage, DateOnly signOnDate,
                                       int? signOnPort = null, string? notes = null,
                                       CancellationToken ct = default);
        Task<Result> SignOffAsync(int id, DateOnly signOffDate, int? signOffPort = null,
                                        CancellationToken ct = default);
        Task<Result> DeleteAsync(int id, CancellationToken ct = default);

        //----Reports-----------------------------------------------------------------
        Task<CrewContractReport> GetCrewContractsReportAsync(CrewContractFilterOptions options, CancellationToken ct = default);
        Task<IReadOnlyList<CrewContractResponse>> GetExpiredAsync(CancellationToken ct);
        Task<IReadOnlyList<CrewContractResponse>> GetAboutExpireAsync(CancellationToken ct = default);
    }
}
