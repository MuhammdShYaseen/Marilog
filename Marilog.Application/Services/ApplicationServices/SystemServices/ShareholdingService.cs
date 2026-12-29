using Marilog.Contracts.DTOs.Requests.ShareholdingDTOs;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Marilog.Domain.Entities.SystemEntities;
using Marilog.Domain.Interfaces.Repositories;
using Marilog.Kernel.Rules;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Marilog.Application.Services.ApplicationServices.SystemServices
{
    /// <summary>Who owns each company, directly. Every save leaves the company's total at 100% (or 0%) on every date.</summary>
    public class ShareholdingService : IShareholdingService
    {
        private readonly IRepository<Shareholding> _repo;
        private readonly IRepository<Company> _companyRepo;

        public ShareholdingService(IRepository<Shareholding> repo, IRepository<Company> companyRepo)
        {
            _repo = repo;
            _companyRepo = companyRepo;
        }

        // ── Queries ───────────────────────────────────────────────────────────────

        public async Task<IReadOnlyList<ShareholdingResponse>> GetByCompanyAsync(int companyId, DateOnly? onDate = null,
            CancellationToken ct = default)
        {
            var query = _repo.Query().AsNoTracking().Where(x => x.CompanyId == companyId);

            if (onDate is { } date)
                query = query.Where(x => x.FromDate <= date && (x.ToDate == null || x.ToDate >= date));

            return await query
                .OrderByDescending(x => x.FromDate)
                .ThenByDescending(x => x.Percentage)
                .ThenBy(x => x.Holder.CompanyName)
                .Select(ToResponse)
                .ToListAsync(ct);
        }

        public async Task<IReadOnlyList<ShareholdingResponse>> GetByHolderAsync(int holderId, CancellationToken ct = default)
            => await _repo.Query()
                .AsNoTracking()
                .Where(x => x.HolderId == holderId)
                .OrderBy(x => x.Company.CompanyName)
                .ThenByDescending(x => x.FromDate)
                .Select(ToResponse)
                .ToListAsync(ct);

        // ── Commands ──────────────────────────────────────────────────────────────

        public async Task SaveAsync(int companyId, SaveShareholdingsRequest request, CancellationToken ct = default)
        {
            await EnsureCompanyAsync(companyId, ct);
            var rows = await GetRowsAsync(companyId, ct);
            await EnsureNewHoldersAsync(rows, request.Rows.Select(r => r.HolderId), ct);

            foreach (var id in request.DeletedIds.Distinct())
            {
                var row = FindRow(rows, id);
                rows.Remove(row);
                _repo.HardDelete(row);
            }

            foreach (var r in request.Rows)
            {
                if (r.Id is int id)
                {
                    var row = FindRow(rows, id);
                    row.Update(r.HolderId, r.Percentage, r.FromDate, r.ToDate, r.Notes);
                    _repo.Update(row);
                }
                else
                {
                    await AddAsync(rows, Shareholding.Create(companyId, r.HolderId, r.Percentage, r.FromDate, r.ToDate, r.Notes), ct);
                }
            }

            await EnsureValidAsync(rows, ct);
            await _repo.SaveChangesAsync(ct);
        }

        // Closes the seller's row the day before and opens the new rows on the date, in one save.
        public async Task TransferAsync(int companyId, TransferSharesRequest request, CancellationToken ct = default)
        {
            if (request.Percentage <= 0)
                throw new ArgumentException("The transferred share must be more than 0%.");
            if (request.FromHolderId == request.ToHolderId)
                throw new ArgumentException("The seller and the buyer are the same.");

            await EnsureCompanyAsync(companyId, ct);
            var date = request.Date;
            var rows = await GetRowsAsync(companyId, ct);

            // Rows that start later would have to change too: that is for the edit dialog, not for a transfer.
            if (rows.Any(x => x.FromDate > date))
                throw new InvalidOperationException(
                    $"The shareholders change again after {date:dd MMM yyyy}. Enter this transfer with Edit shareholders.");

            var seller = rows.FirstOrDefault(x => x.HolderId == request.FromHolderId && x.IsHeldOn(date))
                ?? throw new InvalidOperationException($"The seller holds no shares on {date:dd MMM yyyy}.");
            if (request.Percentage > seller.Percentage)
                throw new InvalidOperationException(
                    $"The seller holds {seller.Percentage:0.######}% only on {date:dd MMM yyyy}.");

            await EnsureNewHoldersAsync(rows, [request.ToHolderId], ct);

            var end = seller.ToDate;
            var buyer = rows.FirstOrDefault(x => x.HolderId == request.ToHolderId && x.IsHeldOn(date));

            await ChangeFromAsync(rows, seller, date, seller.Percentage - request.Percentage, request.Notes, ct);

            if (buyer is not null)
                await ChangeFromAsync(rows, buyer, date, buyer.Percentage + request.Percentage, request.Notes, ct);
            else
                await AddAsync(rows, Shareholding.Create(companyId, request.ToHolderId, request.Percentage, date, end, request.Notes), ct);

            await EnsureValidAsync(rows, ct);
            await _repo.SaveChangesAsync(ct);
        }

        // ── Private ───────────────────────────────────────────────────────────────

        // The holder has another percentage from this date on; 0 = no longer a shareholder.
        private async Task ChangeFromAsync(List<Shareholding> rows, Shareholding row, DateOnly date,
            decimal percentage, string? notes, CancellationToken ct)
        {
            // The row starts on this very date: there is nothing before it to keep.
            if (row.FromDate == date)
            {
                if (percentage == 0)
                {
                    rows.Remove(row);
                    _repo.HardDelete(row);
                    return;
                }

                row.Update(row.HolderId, percentage, date, row.ToDate, string.IsNullOrWhiteSpace(notes) ? row.Notes : notes);
                _repo.Update(row);
                return;
            }

            var end = row.ToDate;
            row.Update(row.HolderId, row.Percentage, row.FromDate, date.AddDays(-1), row.Notes);
            _repo.Update(row);

            if (percentage > 0)
                await AddAsync(rows, Shareholding.Create(row.CompanyId, row.HolderId, percentage, date, end, notes), ct);
        }

        private async Task AddAsync(List<Shareholding> rows, Shareholding row, CancellationToken ct)
        {
            rows.Add(row);
            await _repo.AddAsync(row, ct);
        }

        private Task<List<Shareholding>> GetRowsAsync(int companyId, CancellationToken ct)
            => _repo.Query().Where(x => x.CompanyId == companyId).ToListAsync(ct);

        private static Shareholding FindRow(List<Shareholding> rows, int id)
            => rows.FirstOrDefault(x => x.Id == id)
               ?? throw new KeyNotFoundException("The shareholders were changed by someone else. Refresh and try again.");

        private async Task EnsureCompanyAsync(int companyId, CancellationToken ct)
        {
            if (!await _companyRepo.Query().AnyAsync(x => x.Id == companyId, ct))
                throw new KeyNotFoundException($"Company {companyId} not found.");
        }

        // A holder already in the rows may have been deactivated since; a new one must be active.
        private async Task EnsureNewHoldersAsync(List<Shareholding> rows, IEnumerable<int> holderIds, CancellationToken ct)
        {
            var newIds = holderIds.Except(rows.Select(x => x.HolderId)).ToList();
            if (newIds.Count == 0) return;

            var found = await _companyRepo.Query().CountAsync(x => newIds.Contains(x.Id) && x.IsActive, ct);
            if (found != newIds.Count)
                throw new KeyNotFoundException("A shareholder was not found or is inactive.");
        }

        private async Task EnsureValidAsync(List<Shareholding> rows, CancellationToken ct)
        {
            var ids = rows.Select(x => x.HolderId).Distinct().ToList();
            var names = await _companyRepo.Query()
                .Where(x => ids.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, x => x.CompanyName, ct);

            var holdings = rows.Select(x => x.ToHolding()).ToList();
            if (ShareholdingRules.FindProblem(holdings, id => names.GetValueOrDefault(id)) is { } problem)
                throw new InvalidOperationException(problem);
        }

        private static readonly Expression<Func<Shareholding, ShareholdingResponse>> ToResponse =
            x => new ShareholdingResponse
            {
                Id = x.Id,
                CompanyId = x.CompanyId,
                CompanyName = x.Company.CompanyName,
                HolderId = x.HolderId,
                HolderName = x.Holder.CompanyName,
                Percentage = x.Percentage,
                FromDate = x.FromDate,
                ToDate = x.ToDate,
                Notes = x.Notes
            };
    }
}
