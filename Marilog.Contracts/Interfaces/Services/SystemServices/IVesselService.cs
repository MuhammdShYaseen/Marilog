using Marilog.Contracts.DTOs.Requests.Common;
using Marilog.Contracts.DTOs.Requests.VesselDTOs;
using Marilog.Contracts.DTOs.Responses;

namespace Marilog.Contracts.Interfaces.Services.SystemServices
{
    public interface IVesselService
    {
        // ── Queries ───────────────────────────────────────────────────────────────
        Task<VesselResponse?>              GetByIdAsync(int id, CancellationToken ct = default);
        Task<VesselResponse?>              GetByImoAsync(string imoNumber, CancellationToken ct = default);
        Task<IReadOnlyList<VesselResponse>> GetAllAsync(CancellationToken ct = default);
        Task<IReadOnlyList<VesselResponse>> GetActiveAsync(CancellationToken ct = default);
        Task<IReadOnlyList<VesselResponse>> GetByCompanyAsync(int companyId, CancellationToken ct = default);
        Task<IReadOnlyList<VesselLookupResponse>> GetAllAsLookUpAsync(CancellationToken ct = default);

        // ── Commands ─────────────────────────────────────────────────────────────
        Task<VesselResponse> CreateAsync(int companyId, string vesselName,
                         string? imoNumber = null, decimal? grossTonnage = null,
                         int? flagCountryId = null, string? notes = null,
                         int? vesselTypeId = null,
                         CancellationToken ct = default);

        Task<IReadOnlyList<VesselResponse>> CreateRangeAsync(IEnumerable<CreateVesselRequest> commands, CancellationToken ct = default);
        Task UpdateAsync(int id, string vesselName,
                         string? imoNumber = null, decimal? grossTonnage = null,
                         int? flagCountryId = null, string? notes = null,
                         int? vesselTypeId = null, int? companyId = null,
                         CancellationToken ct = default);
        Task         ActivateAsync(int id, CancellationToken ct = default);
        Task         DeactivateAsync(int id, CancellationToken ct = default);
        Task         DeleteAsync(int id, CancellationToken ct = default);


        // Certificates
        Task AddCertificateAsync(int vesselId, UpsertCertificateRequest request, CancellationToken ct = default);
        Task AddRangCertificateAsync(int vesselId, IEnumerable<UpsertCertificateRequest> requests, CancellationToken ct = default);
        Task UpdateCertificateAsync(int vesselId, int index, UpsertCertificateRequest request, CancellationToken ct = default);
        Task<IReadOnlyList<CertificateResponse>> GetExpiringCertificates(CancellationToken ct = default);
        Task RemoveCertificateAsync(int vesselId, int index, CancellationToken ct = default);
        Task<IReadOnlyList<CertificateResponse>> GetExpiredCertificates(CancellationToken ct = default);
    }
}
