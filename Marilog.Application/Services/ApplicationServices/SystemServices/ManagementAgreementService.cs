using Marilog.Contracts.DTOs.Requests.ManagementAgreementDTOs;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Marilog.Domain.Entities.SystemEntities;
using Marilog.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Marilog.Application.Services.ApplicationServices.SystemServices
{
    public class ManagementAgreementService : IManagementAgreementService
    {
        private readonly IRepository<ManagementAgreement> _repo;
        private readonly IRepository<Vessel> _vesselRepo;
        private readonly IRepository<Company> _companyRepo;

        public ManagementAgreementService(IRepository<ManagementAgreement> repo, IRepository<Vessel> vesselRepo,
            IRepository<Company> companyRepo)
        {
            _repo = repo;
            _vesselRepo = vesselRepo;
            _companyRepo = companyRepo;
        }

        // ── Queries ───────────────────────────────────────────────────────────────

        public async Task<IReadOnlyList<ManagementAgreementResponse>> GetByVesselAsync(int vesselId, CancellationToken ct = default)
            => await _repo.Query()
                .AsNoTracking()
                .Where(x => x.VesselId == vesselId)
                .OrderByDescending(x => x.FromDate)
                .Select(ToResponse)
                .ToListAsync(ct);

        // ── Commands ──────────────────────────────────────────────────────────────

        public async Task<ManagementAgreementResponse> CreateAsync(ManagementAgreementRequest request, CancellationToken ct = default)
        {
            if (!await _vesselRepo.Query().AnyAsync(x => x.Id == request.VesselId, ct))
                throw new KeyNotFoundException($"Vessel {request.VesselId} not found.");
            await EnsureManagerAsync(request.ManagerId, ct);

            var agreement = ManagementAgreement.Create(request.VesselId, request.ManagerId, request.FeeBasis, request.Amount,
                request.CurrencyId, request.FromDate, request.ToDate, request.Notes);
            await EnsureNoOverlapAsync(agreement, ct);

            await _repo.AddAsync(agreement, ct);
            await _repo.SaveChangesAsync(ct);

            return await _repo.Query().AsNoTracking().Where(x => x.Id == agreement.Id).Select(ToResponse).FirstAsync(ct);
        }

        public async Task UpdateAsync(int id, ManagementAgreementRequest request, CancellationToken ct = default)
        {
            var agreement = await GetOrThrowAsync(id, ct);
            if (request.ManagerId != agreement.ManagerId)
                await EnsureManagerAsync(request.ManagerId, ct);

            agreement.Update(request.ManagerId, request.FeeBasis, request.Amount, request.CurrencyId,
                request.FromDate, request.ToDate, request.Notes);
            await EnsureNoOverlapAsync(agreement, ct);

            _repo.Update(agreement);
            await _repo.SaveChangesAsync(ct);
        }

        public async Task DeleteAsync(int id, CancellationToken ct = default)
        {
            _repo.HardDelete(await GetOrThrowAsync(id, ct));
            await _repo.SaveChangesAsync(ct);
        }

        // ── Private ───────────────────────────────────────────────────────────────

        private async Task<ManagementAgreement> GetOrThrowAsync(int id, CancellationToken ct)
            => await _repo.Query().FirstOrDefaultAsync(x => x.Id == id, ct)
               ?? throw new KeyNotFoundException($"Management agreement {id} not found.");

        private async Task EnsureManagerAsync(int managerId, CancellationToken ct)
        {
            if (!await _companyRepo.Query().AnyAsync(x => x.Id == managerId && x.IsActive, ct))
                throw new KeyNotFoundException("The manager was not found or is inactive.");
        }

        // A vessel has one manager at a time.
        private async Task EnsureNoOverlapAsync(ManagementAgreement agreement, CancellationToken ct)
        {
            var other = await _repo.Query()
                .AsNoTracking()
                .Where(x => x.VesselId == agreement.VesselId && x.Id != agreement.Id
                            && (agreement.ToDate == null || x.FromDate <= agreement.ToDate)
                            && (x.ToDate == null || x.ToDate >= agreement.FromDate))
                .Select(x => new { x.Manager.CompanyName, x.FromDate, x.ToDate })
                .FirstOrDefaultAsync(ct);

            if (other is not null)
                throw new InvalidOperationException(
                    $"The vessel already has an agreement with {other.CompanyName} from {other.FromDate:dd MMM yyyy}"
                    + (other.ToDate is { } to ? $" to {to:dd MMM yyyy}. " : ". ")
                    + "End it before the new one starts.");
        }

        private static readonly Expression<Func<ManagementAgreement, ManagementAgreementResponse>> ToResponse =
            x => new ManagementAgreementResponse
            {
                Id = x.Id,
                VesselId = x.VesselId,
                VesselName = x.Vessel.VesselName,
                ManagerId = x.ManagerId,
                ManagerName = x.Manager.CompanyName,
                FeeBasis = x.FeeBasis,
                Amount = x.Amount,
                CurrencyId = x.CurrencyId,
                CurrencyCode = x.Currency != null ? x.Currency.CurrencyCode : null,
                FromDate = x.FromDate,
                ToDate = x.ToDate,
                Notes = x.Notes
            };
    }
}
