using Marilog.Contracts.DTOs.Requests.Common;
using Marilog.Contracts.DTOs.Requests.VesselDTOs;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Marilog.Domain.Entities.SystemEntities;
using Marilog.Domain.Interfaces.Repositories;
using Marilog.Kernel.Rules;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Marilog.Application.Services.ApplicationServices.SystemServices
{
    public class VesselService : IVesselService
    {
        private readonly IRepository<Vessel> _repo;
        private readonly IRepository<Company> _companyRepo;
        private readonly IRepository<VesselType> _vesselTypeRepo;

        public VesselService(
            IRepository<Vessel> repo,
            IRepository<Company> companyRepo,
            IRepository<VesselType> vesselTypeRepo)
        {
            _repo = repo;
            _companyRepo = companyRepo;
            _vesselTypeRepo = vesselTypeRepo;
        }

        // ── Queries ───────────────────────────────────────────────────────────────

        public async Task<VesselResponse?> GetByIdAsync(int id, CancellationToken ct = default)
        {
            return await _repo.Query()
                .AsNoTracking()
                .Where(x => x.Id == id)
                .Select(ToResponse(CertificateRules.Today()))
                .FirstOrDefaultAsync(ct);
        }

        public async Task<VesselResponse?> GetByImoAsync(string imoNumber,
            CancellationToken ct = default)
        {
            return await _repo.Query()
                .AsNoTracking()
                .Where(x => x.IMONumber == imoNumber)
                .Select(ToResponse(CertificateRules.Today()))
                .FirstOrDefaultAsync(ct);
        }
        public async Task<IReadOnlyList<VesselResponse>> GetAllAsync(CancellationToken ct = default)
        {
            return await _repo.Query()
                .AsNoTracking()
                .OrderBy(x => x.VesselName)
                .Select(ToResponse(CertificateRules.Today()))
                .ToListAsync(ct);
        }

        public async Task<IReadOnlyList<VesselLookupResponse>> GetAllAsLookUpAsync(CancellationToken ct = default)
        {
            return await _repo.Query()
                .AsNoTracking()
                .OrderBy(x => x.VesselName)
                .Select(ToLookUpResponse)
                .ToListAsync(ct);
        }

        public async Task<IReadOnlyList<VesselResponse>> GetActiveAsync(CancellationToken ct = default)
        {
            return await _repo.Query()
                .AsNoTracking()
                .Where(x => x.IsActive)
                .OrderBy(x => x.VesselName)
                .Select(ToResponse(CertificateRules.Today()))
                .ToListAsync(ct);
        }

        public async Task<IReadOnlyList<VesselResponse>> GetByCompanyAsync(int companyId,
            CancellationToken ct = default)
        {
            return await _repo.Query()
                .AsNoTracking()
                .Where(x => x.CompanyID == companyId && x.IsActive)
                .OrderBy(x => x.VesselName)
                .Select(ToResponse(CertificateRules.Today()))
                .ToListAsync(ct);
        }

        // ── Commands ─────────────────────────────────────────────────────────────

        public async Task<VesselResponse> CreateAsync(int companyId, string vesselName,
     string? imoNumber = null, decimal? grossTonnage = null,
     int? flagCountryId = null, string? notes = null, int? vesselTypeId = null,
     CancellationToken ct = default)
        {
            imoNumber = NormalizeImo(imoNumber);

            var companyExists = await _companyRepo.Query()
                .AnyAsync(x => x.Id == companyId && x.IsActive, ct);
            if (!companyExists)
                throw new KeyNotFoundException($"Company {companyId} not found or inactive.");

            await EnsureUniqueImoAsync(imoNumber, excludeId: null, ct);
            await EnsureVesselTypeAsync(vesselTypeId, currentTypeId: null, ct);

            var vessel = Vessel.Create(companyId, vesselName, imoNumber, grossTonnage,
                                       flagCountryId, notes, vesselTypeId);
            await _repo.AddAsync(vessel, ct);
            await _repo.SaveChangesAsync(ct);

            return (await GetByIdAsync(vessel.Id, ct))!;
        }

        // Application/Vessels/Services/VesselService.cs

        public async Task<IReadOnlyList<VesselResponse>> CreateRangeAsync(
            IEnumerable<CreateVesselRequest> commands,
            CancellationToken ct = default)
        {
            var commandList = commands.ToList();
            if (!commandList.Any())
                return Array.Empty<VesselResponse>();

            // --- تحقق من أن جميع الـ CompanyIds موجودة ونشطة بـ query واحدة ---
            var companyIds = commandList.Select(c => c.CompanyId).Distinct().ToList();
            var activeCompanyIds = await _companyRepo.Query()
                .Where(x => companyIds.Contains(x.Id) && x.IsActive)
                .Select(x => x.Id)
                .ToListAsync(ct);

            var missingCompanyIds = companyIds.Except(activeCompanyIds).ToList();
            if (missingCompanyIds.Any())
                throw new KeyNotFoundException(
                    $"Company Id(s) not found or inactive: {string.Join(", ", missingCompanyIds)}");

            // --- تحقق من التكرار في IMO داخل الـ batch ---
            var imoSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var imo in commandList.Select(c => NormalizeImo(c.ImoNumber)).Where(i => i is not null))
            {
                if (!imoSet.Add(imo!))
                    throw new InvalidOperationException(
                        $"Duplicate IMO number found in the request: '{imo}'");
            }

            // --- تحقق من التكرار في DB بـ query واحدة ---
            var imoNumbers = imoSet.ToList();
            if (imoNumbers.Any())
            {
                var existingImos = await _repo.Query()
                    .Where(v => imoNumbers.Contains(v.IMONumber!))
                    .Select(v => v.IMONumber)
                    .ToListAsync(ct);

                if (existingImos.Any())
                    throw new InvalidOperationException(
                        $"IMO number(s) already exist: {string.Join(", ", existingImos)}");
            }

            // --- تحقق من أنواع السفن بـ query واحدة ---
            var typeIds = commandList
                .Where(c => c.VesselTypeId.HasValue)
                .Select(c => c.VesselTypeId!.Value)
                .Distinct()
                .ToList();

            if (typeIds.Count > 0)
            {
                var activeTypeIds = await _vesselTypeRepo.Query()
                    .Where(x => typeIds.Contains(x.Id) && x.IsActive)
                    .Select(x => x.Id)
                    .ToListAsync(ct);

                var missingTypeIds = typeIds.Except(activeTypeIds).ToList();
                if (missingTypeIds.Any())
                    throw new KeyNotFoundException(
                        $"Vessel type Id(s) not found or inactive: {string.Join(", ", missingTypeIds)}");
            }

            // --- إنشاء دفعة واحدة ---
            var vessels = commandList
                .Select(c => Vessel.Create(
                    c.CompanyId,
                    c.VesselName,
                    NormalizeImo(c.ImoNumber),
                    c.GrossTonnage,
                    c.FlagCountryId,
                    c.Notes,
                    c.VesselTypeId))
                 .ToList();

            await _repo.AddRangeAsync(vessels, ct);
            await _repo.SaveChangesAsync(ct);

            return vessels
                .Select(vessel => new VesselResponse
                {
                    Id = vessel.Id,
                    CompanyId = vessel.CompanyID,
                    Name = vessel.VesselName,
                    IMONumber = vessel.IMONumber,
                    GrossTonnage = vessel.GrossTonnage,
                    FlagCountryId = vessel.FlagCountryID,
                    VesselTypeId = vessel.VesselTypeId,
                    IsActive = vessel.IsActive
                })
                .ToList();
        }

        public async Task UpdateAsync(int id, string vesselName,
            string? imoNumber = null, decimal? grossTonnage = null,
            int? flagCountryId = null, string? notes = null,
            int? vesselTypeId = null, int? companyId = null,
            CancellationToken ct = default)
        {
            imoNumber = NormalizeImo(imoNumber);
            var vessel = await GetOrThrowAsync(id, ct);
            await EnsureUniqueImoAsync(imoNumber, excludeId: id, ct);
            await EnsureVesselTypeAsync(vesselTypeId, currentTypeId: vessel.VesselTypeId, ct);

            vessel.Update(vesselName, imoNumber, grossTonnage, flagCountryId, notes, vesselTypeId);

            if (companyId is int ownerId && ownerId != vessel.CompanyID)
            {
                var ownerExists = await _companyRepo.Query()
                    .AnyAsync(x => x.Id == ownerId && x.IsActive, ct);
                if (!ownerExists)
                    throw new KeyNotFoundException($"Company {ownerId} not found or inactive.");

                vessel.ChangeOwner(ownerId);
            }

            _repo.Update(vessel);
            await _repo.SaveChangesAsync(ct);
        }

        public async Task ActivateAsync(int id, CancellationToken ct = default)
        {
            var vessel = await GetOrThrowAsync(id, ct);
            vessel.Activate();
            _repo.Update(vessel);
            await _repo.SaveChangesAsync(ct);
        }

        public async Task DeactivateAsync(int id, CancellationToken ct = default)
        {
            var vessel = await GetOrThrowAsync(id, ct);
            vessel.Deactivate();
            _repo.Update(vessel);
            await _repo.SaveChangesAsync(ct);
        }

        public async Task DeleteAsync(int id, CancellationToken ct = default)
        {
            var vessel = await GetOrThrowAsync(id, ct);

            var hasContracts = vessel.CrewContracts.Any();
            if (hasContracts)
                throw new InvalidOperationException(
                    "Cannot delete a vessel that has crew contracts. Deactivate it instead.");

            _repo.HardDelete(vessel);
            await _repo.SaveChangesAsync(ct);
        }


        // ── Certificates ──────────────────────────────────────────────────────────

        public async Task AddCertificateAsync(int vesselId, UpsertCertificateRequest req, CancellationToken ct = default)
        {
            var vessel = await GetOrThrowAsync(vesselId, ct);
            vessel.AddCertificate(req.VType ?? 0, req.CertificateName, req.CertificateNumber, req.IssuingAuthority, req.IssueDate, req.ExpiryDate, req.Description);
            _repo.Update(vessel);
            await _repo.SaveChangesAsync(ct);
        }
        public async Task AddRangCertificateAsync(int vesselId, IEnumerable<UpsertCertificateRequest> requests, CancellationToken ct = default)
        {
            var vessel = await GetOrThrowAsync(vesselId, ct);
            foreach (var req in requests)
            {
                vessel.AddCertificate(req.VType ?? 0, req.CertificateName, req.CertificateNumber, req.IssuingAuthority, req.IssueDate, req.ExpiryDate, req.Description);
            }
            _repo.Update(vessel);
            await _repo.SaveChangesAsync(ct);
        }
        public async Task UpdateCertificateAsync(int vesselId, int certificateId, UpsertCertificateRequest req, CancellationToken ct = default)
        {
            var vessel = await GetOrThrowAsync(vesselId, ct);
            vessel.UpdateCertificate(certificateId, req.VType ?? 0, req.CertificateName, req.CertificateNumber, req.IssuingAuthority, req.IssueDate, req.ExpiryDate, req.Description);
            _repo.Update(vessel);
            await _repo.SaveChangesAsync(ct);
        }

        public async Task RemoveCertificateAsync(int vesselId, int certificateId, CancellationToken ct = default)
        {
            var vessel = await GetOrThrowAsync(vesselId, ct);
            vessel.RemoveCertificate(certificateId);
            _repo.Update(vessel);
            await _repo.SaveChangesAsync(ct);
        }

        public async Task<IReadOnlyList<CertificateResponse>> GetExpiringCertificates(CancellationToken ct = default)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var expiryDate = today.AddDays(90);

            return await _repo
                .Query()
                .AsNoTracking()
                .SelectMany(v => v.Certificates
                    .Where(c =>
                        c.Certificate.ExpiryDate.HasValue &&
                        c.Certificate.ExpiryDate.Value >= today &&
                        c.Certificate.ExpiryDate.Value <= expiryDate)
                    .Select(c => new CertificateResponse
                    {
                        Index = c.Id,
                        CertificateName = c.Certificate.CertificateName,
                        CertificateNumber = c.Certificate.CertificateNumber,
                        Description = c.Certificate.Description,
                        IssueDate = c.Certificate.IssueDate,
                        ExpiryDate = c.Certificate.ExpiryDate,
                        IssuingAuthority = c.Certificate.IssuingAuthority,
                        PType = null,
                        VType = c.Type,
                        VName = v.VesselName,
                        PName = null
                    }))
                .ToListAsync(ct);
        }

        public async Task<IReadOnlyList<CertificateResponse>> GetExpiredCertificates(CancellationToken ct = default)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            return await _repo.Query()
                .AsNoTracking()
                .SelectMany(v => v.Certificates
                    .Where(c =>
                        c.Certificate.ExpiryDate.HasValue &&
                        c.Certificate.ExpiryDate.Value < today)
                    .Select(c => new CertificateResponse
                    {
                        Index = c.Id,
                        CertificateName = c.Certificate.CertificateName,
                        CertificateNumber = c.Certificate.CertificateNumber,
                        Description = c.Certificate.Description,
                        IssueDate = c.Certificate.IssueDate,
                        ExpiryDate = c.Certificate.ExpiryDate,
                        IssuingAuthority = c.Certificate.IssuingAuthority,
                        PType = null,
                        VType = c.Type,
                        PName = null,
                        VName = v.VesselName
                    }))
                .ToListAsync(ct);
        }

        // ── Private ───────────────────────────────────────────────────────────────

        private async Task<Vessel> GetOrThrowAsync(int id, CancellationToken ct)
            => await _repo.Query()
                          .Include(x => x.CrewContracts)
                          .Include(c => c.Certificates)
                          .FirstOrDefaultAsync(x => x.Id == id, ct)
               ?? throw new KeyNotFoundException($"Vessel {id} not found.");

        private async Task EnsureUniqueImoAsync(string? imoNumber,
            int? excludeId, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(imoNumber)) return;

            var conflict = await _repo.Query()
                .AnyAsync(x => x.IMONumber == imoNumber &&
                               (excludeId == null || x.Id != excludeId), ct);
            if (conflict)
                throw new InvalidOperationException(
                    $"IMO number '{imoNumber}' is already registered.");
        }

        private static string? NormalizeImo(string? imo)
             => string.IsNullOrWhiteSpace(imo) ? null : imo.Trim();

        private static readonly Expression<Func<Vessel, VesselLookupResponse>> ToLookUpResponse =
        x => new VesselLookupResponse
        {
            Id = x.Id,
            Name = x.VesselName,
            IMONumber = x.IMONumber,
            CompanyName = x.Company != null ? x.Company.CompanyName  : null,
        };
        // An inactive type is accepted only if the vessel already has it.
        private async Task EnsureVesselTypeAsync(int? vesselTypeId, int? currentTypeId, CancellationToken ct)
        {
            if (vesselTypeId is null || vesselTypeId == currentTypeId)
                return;

            var exists = await _vesselTypeRepo.Query()
                .AnyAsync(x => x.Id == vesselTypeId && x.IsActive, ct);

            if (!exists)
                throw new KeyNotFoundException($"Vessel type {vesselTypeId} not found or inactive.");
        }
        private static Expression<Func<Vessel, VesselResponse>> ToResponse(DateOnly today)
        {
            var soon = today.AddDays(CertificateRules.ExpiringSoonDays);

            return x => new VesselResponse
            {
                Id = x.Id,
                Name = x.VesselName,
                IMONumber = x.IMONumber,
                GrossTonnage = x.GrossTonnage,
                Notes = x.Notes,

                CompanyId = x.CompanyID,
                CompanyName = x.Company != null ? x.Company.CompanyName : null,

                FlagCountryId = x.FlagCountryID,
                FlagCountryName = x.FlagCountry != null ? x.FlagCountry.CountryName : null,


                VesselTypeId = x.VesselTypeId,
                VesselTypeName = x.VesselType != null ? x.VesselType.Name : null,

                IsActive = x.IsActive,

                CertificatesCount = x.Certificates.Count(),
                ExpiredCertificates = x.Certificates.Count(c => c.Certificate.ExpiryDate < today),
                ExpiringCertificates = x.Certificates.Count(c => c.Certificate.ExpiryDate >= today
                                                              && c.Certificate.ExpiryDate <= soon)
            };
        }
    }
}
