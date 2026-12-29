using Marilog.Contracts.DTOs.Requests.DistributionDTOs;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Marilog.Domain.Entities.SystemEntities;
using Marilog.Domain.Interfaces.Repositories;
using Marilog.Kernel.Enums;
using Marilog.Kernel.Rules;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Marilog.Application.Services.ApplicationServices.SystemServices
{
    /// <summary>
    /// Splits one company's period result, or a cash call, among its direct shareholders. One level only:
    /// a shareholder that is a company is a shareholder like any other. On approval each line becomes a
    /// document, and the existing payments (SWIFT, cash, offset) settle it.
    /// </summary>
    public class DistributionService : IDistributionService
    {
        // Rates move a little every day; a smaller difference is not worth a warning.
        private const decimal ChangeWorthTelling = 1m;

        private readonly IRepository<Distribution> _repo;
        private readonly IRepository<Company> _companyRepo;
        private readonly IRepository<Vessel> _vesselRepo;
        private readonly IRepository<Currency> _currencyRepo;
        private readonly IRepository<Document> _documentRepo;
        private readonly IRepository<DocumentType> _documentTypeRepo;
        private readonly IShareholdingService _shareholdings;
        private readonly ICompanyResultService _results;

        public DistributionService(IRepository<Distribution> repo, IRepository<Company> companyRepo, IRepository<Vessel> vesselRepo, IRepository<Currency> currencyRepo,
            IRepository<Document> documentRepo, IRepository<DocumentType> documentTypeRepo,
            IShareholdingService shareholdings, ICompanyResultService results)
        {
            _repo = repo;
            _companyRepo = companyRepo;
            _vesselRepo = vesselRepo;
            _currencyRepo = currencyRepo;
            _documentRepo = documentRepo;
            _documentTypeRepo = documentTypeRepo;
            _shareholdings = shareholdings;
            _results = results;
        }

        private sealed record Figures(CompanyResultResponse Result, decimal RetainedBefore, OpenAmounts Open, DistributionKind Kind, decimal Proposed);

        // What is still to be collected and to be paid today, in the run's currency.
        private sealed record OpenAmounts(decimal Revenue, decimal Expenses, decimal Assets);

        // ── Queries ───────────────────────────────────────────────────────────────

        public async Task<IReadOnlyList<DistributionResponse>> GetAllAsync(CancellationToken ct = default)
            => await _repo.Query()
                .AsNoTracking()
                .OrderByDescending(x => x.RecordDate).ThenByDescending(x => x.Id)
                .Select(ToResponse)
                .ToListAsync(ct);

        public async Task<DistributionResponse?> GetByIdAsync(int id, CancellationToken ct = default)
        {
            var response = await _repo.Query().AsNoTracking().Where(x => x.Id == id).Select(ToResponse).FirstOrDefaultAsync(ct);

            if (response is { Status: DistributionStatus.Approved, PeriodFrom: { } from, PeriodTo: { } to })
                response.PeriodResultNow = (await _results.GetAsync(response.CompanyId, from, to, response.CurrencyId, ct)).Total;

            return response;
        }

        public async Task<DistributionPreviewResponse> PreviewAsync(int companyId, DateOnly periodFrom, DateOnly periodTo,
            DateOnly recordDate, int currencyId, CancellationToken ct = default)
        {
            var figures = await GetFiguresAsync(companyId, periodFrom, periodTo, currencyId, ct);

            return new DistributionPreviewResponse
            {
                Result = figures.Result,
                RetainedBefore = figures.RetainedBefore,
                UncollectedRevenue = figures.Open.Revenue,
                UnpaidExpenses = figures.Open.Expenses,
                UnpaidAssets = figures.Open.Assets,
                Kind = figures.Kind,
                ProposedAmount = figures.Proposed,
                Holders = (await _shareholdings.GetByCompanyAsync(companyId, recordDate, ct))
                    .Select(x => new DistributionHolderResponse { HolderId = x.HolderId, HolderName = x.HolderName, Percentage = x.Percentage })
                    .ToList(),
                Warnings = await GetWarningsAsync(companyId, periodFrom, ct)
            };
        }

        // ── Commands ──────────────────────────────────────────────────────────────

        public async Task<int> CreateAsync(DistributionRequest request, CancellationToken ct = default)
        {
            var distribution = Distribution.Create(request.CompanyId);
            await FillAsync(distribution, request, ct);

            await _repo.AddAsync(distribution, ct);
            await _repo.SaveChangesAsync(ct);
            return distribution.Id;
        }

        public async Task UpdateAsync(int id, DistributionRequest request, CancellationToken ct = default)
        {
            var distribution = await GetOrThrowAsync(id, ct);
            await FillAsync(distribution, request, ct);

            _repo.Update(distribution);
            await _repo.SaveChangesAsync(ct);
        }

        public async Task ApproveAsync(int id, CancellationToken ct = default)
        {
            var distribution = await GetOrThrowAsync(id, ct);
            if (distribution.Status != DistributionStatus.Draft)
                throw new InvalidOperationException("Only a draft can be approved.");

            await EnsureUpToDateAsync(distribution, ct);
            var type = await GetDocumentTypeAsync(distribution.Kind, ct);   // may save, so before anything is changed

            distribution.Approve();
            await MakeDocumentsAsync(distribution, type, ct);

            // One save: the approval and its documents, or neither.
            _repo.Update(distribution);
            await _repo.SaveChangesAsync(ct);
        }

        public async Task CancelAsync(int id, CancellationToken ct = default)
        {
            var distribution = await _repo.Query()
                .Include(x => x.Lines).ThenInclude(x => x.Document!).ThenInclude(x => x.Payments)
                .FirstOrDefaultAsync(x => x.Id == id, ct)
                ?? throw NotFound(id);
            distribution.Cancel();

            var documents = distribution.Lines.Select(x => x.Document).OfType<Document>().ToList();

            var paid = documents.FirstOrDefault(x => x.Payments.Count > 0);
            if (paid is not null)
                throw new InvalidOperationException($"{paid.DocNumber} has a payment. Remove its payments before cancelling the distribution.");

            var ids = documents.Select(x => (int?)x.Id).ToList();
            if (await _documentRepo.Query().AnyAsync(x => ids.Contains(x.ParentDocumentId), ct))
                throw new InvalidOperationException("One of the distribution's documents has sub-documents. Unlink them first.");

            foreach (var line in distribution.Lines) line.Detach();
            foreach (var document in documents) _documentRepo.HardDelete(document);

            await _repo.SaveChangesAsync(ct);
        }

        public async Task DeleteAsync(int id, CancellationToken ct = default)
        {
            var distribution = await GetOrThrowAsync(id, ct);
            if (distribution.Status != DistributionStatus.Draft)
                throw new InvalidOperationException("Only a draft can be deleted.");

            _repo.HardDelete(distribution);
            await _repo.SaveChangesAsync(ct);
        }

        // ── A draft's figures ─────────────────────────────────────────────────────

        private async Task FillAsync(Distribution distribution, DistributionRequest request, CancellationToken ct)
        {
            if (request.IsCashCall)
            {
                if (!await _companyRepo.Query().AnyAsync(x => x.Id == distribution.CompanyId, ct))
                    throw new KeyNotFoundException($"Company {distribution.CompanyId} not found.");
                distribution.SetCashCall(request.RecordDate, request.CurrencyId, request.Amount, request.Notes);
            }
            else
            {
                if (request.PeriodFrom is not { } from || request.PeriodTo is not { } to)
                    throw new ArgumentException("Choose the period.");

                var figures = await GetFiguresAsync(distribution.CompanyId, from, to, request.CurrencyId, ct);
                distribution.SetResult(figures.Kind, from, to, request.RecordDate, request.CurrencyId,
                    figures.Result.Total, figures.RetainedBefore, figures.Open.Revenue, figures.Proposed, request.Amount, request.Notes);
            }

            distribution.SplitAmong(distribution.Amount == 0 ? [] : await GetHoldersAsync(distribution, ct));
        }

        // Only approved runs count: they are what already left, or was charged for, the retained balance.
        private async Task<Figures> GetFiguresAsync(int companyId, DateOnly from, DateOnly to, int currencyId, CancellationToken ct)
        {
            var company = await _companyRepo.Query()
                .AsNoTracking()
                .Where(x => x.Id == companyId)
                .Select(x => new
                {
                    x.LegalForm,
                    x.IsOwnCompany,
                    x.OpeningRetainedBalance,
                    x.OpeningRetainedDate,
                    OpeningRate = x.OpeningRetainedCurrency != null ? x.OpeningRetainedCurrency.ExchangeRate : 0m
                })
                .FirstOrDefaultAsync(ct)
                ?? throw new KeyNotFoundException($"Company {companyId} not found.");

            if (company.OpeningRetainedDate is { } opening && from <= opening)
                throw new InvalidOperationException(
                    $"The period must start after the date of the opening balance ({opening:dd MMM yyyy}).");

            var runs = await ApprovedResults(companyId)
                .Select(x => new { x.PeriodFrom, x.PeriodTo, x.Kind, x.PeriodResult, x.Amount, x.Currency.ExchangeRate })
                .ToListAsync(ct);

            if (runs.FirstOrDefault(x => x.PeriodFrom <= to && x.PeriodTo >= from) is { } overlap)
                throw new InvalidOperationException(
                    $"The period overlaps an approved distribution ({overlap.PeriodFrom:dd MMM yyyy} – {overlap.PeriodTo:dd MMM yyyy}).");

            var result = await _results.GetAsync(companyId, from, to, currencyId, ct);
            var targetRate = await _currencyRepo.Query().Where(x => x.Id == currencyId).Select(x => x.ExchangeRate).FirstAsync(ct);

            // Rates are USD per 1 unit: to USD first, then to the run's currency.
            var retained = DistributionRules.Round(
                company.OpeningRetainedBalance * company.OpeningRate / targetRate
                + runs.Sum(x => DistributionRules.RetainedAfter(x.Kind, 0m, x.PeriodResult, x.Amount) * x.ExchangeRate / targetRate));

            // Only revenue that is in the balance: this period and the periods of the approved runs.
            var periods = runs.Select(x => (x.PeriodFrom!.Value, x.PeriodTo!.Value)).Append((from, to)).ToList();
            var open = await GetOpenAmountsAsync(companyId, company.IsOwnCompany, periods, targetRate, ct);

            var proposal = DistributionRules.Propose(company.LegalForm, retained, result.Total, open.Revenue)
                ?? throw new InvalidOperationException(
                    "The period is a loss. Set the company's legal form first: it decides who carries it.");

            return new Figures(result, retained, open, proposal.Kind, proposal.Amount);
        }

        // The same documents as the company result: its vessels, and the office for the own company.
        private async Task<OpenAmounts> GetOpenAmountsAsync(int companyId, bool withOffice,
            IReadOnlyList<(DateOnly From, DateOnly To)> periods, decimal targetRate, CancellationToken ct)
        {
            var vesselIds = await _vesselRepo.Query().Where(x => x.CompanyID == companyId).Select(x => x.Id).ToListAsync(ct);

            var documents = await _documentRepo.Query()
                .AsNoTracking()
                .Where(x => x.IsActive
                            && (x.Side == FinancialSide.Revenue || x.Side == FinancialSide.Expense || x.Side == FinancialSide.AssetPurchase)
                            && ((x.VesselId != null && vesselIds.Contains(x.VesselId.Value))
                                || (withOffice && x.VesselId == null)))
                .Select(x => new
                {
                    x.Side,
                    x.DocDate,
                    x.Currency.ExchangeRate,
                    Open = x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m)
                           - (x.Payments.Sum(p => (decimal?)p.PaidAmount) ?? 0m)
                })
                .Where(x => x.Open > 0)
                .ToListAsync(ct);

            // An unpaid asset is a debt whatever its date.
            decimal Sum(FinancialSide side) => DistributionRules.Round(documents
                .Where(x => x.Side == side
                            && (side == FinancialSide.AssetPurchase || periods.Any(p => x.DocDate >= p.From && x.DocDate <= p.To)))
                .Sum(x => x.Open * x.ExchangeRate / targetRate));

            return new OpenAmounts(Sum(FinancialSide.Revenue), Sum(FinancialSide.Expense), Sum(FinancialSide.AssetPurchase));
        }

        private async Task<List<(int HolderId, decimal Percentage)>> GetHoldersAsync(Distribution distribution, CancellationToken ct)
        {
            var holders = await _shareholdings.GetByCompanyAsync(distribution.CompanyId, distribution.RecordDate, ct);
            if (holders.Count == 0)
                throw new InvalidOperationException(
                    $"The company has no shareholders on the record date ({distribution.RecordDate:dd MMM yyyy}). Add them first.");

            return holders.Select(x => (x.HolderId, x.Percentage)).ToList();
        }

        private async Task<List<string>> GetWarningsAsync(int companyId, DateOnly from, CancellationToken ct)
        {
            var warnings = new List<string>();

            var runs = await ApprovedResults(companyId)
                .OrderBy(x => x.PeriodFrom)
                .Select(x => new { x.PeriodFrom, x.PeriodTo, x.CurrencyId, x.Currency.CurrencyCode, x.PeriodResult })
                .ToListAsync(ct);

            // Days that no run covers
            var lastDay = runs.Where(x => x.PeriodTo < from).Max(x => x.PeriodTo)
                ?? await _companyRepo.Query().Where(x => x.Id == companyId).Select(x => x.OpeningRetainedDate).FirstOrDefaultAsync(ct);
            if (lastDay is { } last && last.AddDays(1) < from)
                warnings.Add($"No distribution covers {last.AddDays(1):dd MMM yyyy} – {from.AddDays(-1):dd MMM yyyy}. Its result is not counted anywhere.");

            // Vessels only know their current owner
            var firstShare = (await _shareholdings.GetByCompanyAsync(companyId, null, ct)).Select(x => (DateOnly?)x.FromDate).Min();
            if (firstShare is { } first && from < first)
                warnings.Add($"The period starts before the company's first shareholder ({first:dd MMM yyyy}). If a vessel had another owner then, its documents are counted here too.");

            // Documents entered or changed after a period was approved
            foreach (var run in runs)
            {
                var now = (await _results.GetAsync(companyId, run.PeriodFrom!.Value, run.PeriodTo!.Value, run.CurrencyId, ct)).Total;
                if (Math.Abs(now - run.PeriodResult) >= ChangeWorthTelling)
                    warnings.Add($"The result of {run.PeriodFrom:dd MMM yyyy} – {run.PeriodTo:dd MMM yyyy} was approved as {run.PeriodResult:N2} {run.CurrencyCode} "
                        + $"and is {now:N2} now. The difference of {now - run.PeriodResult:N2} is not in any distribution.");
            }

            return warnings;
        }

        // Approved period results; cash calls are not a result.
        private IQueryable<Distribution> ApprovedResults(int companyId)
            => _repo.Query().AsNoTracking().Where(x => x.CompanyId == companyId
                && x.Status == DistributionStatus.Approved && x.Kind != DistributionKind.CashCall);

        // ── Approval ──────────────────────────────────────────────────────────────

        // A draft may be old: what is approved must be what the figures say now.
        private async Task EnsureUpToDateAsync(Distribution distribution, CancellationToken ct)
        {
            var isCurrent = true;

            if (distribution is { PeriodFrom: { } from, PeriodTo: { } to })
            {
                var now = await GetFiguresAsync(distribution.CompanyId, from, to, distribution.CurrencyId, ct);
                // Money collected since then only raises the limit, so the decided amount still stands.
                isCurrent = now.Result.Total == distribution.PeriodResult && now.RetainedBefore == distribution.RetainedBefore
                    && now.Kind == distribution.Kind && now.Proposed >= distribution.Amount;
            }

            if (isCurrent && distribution.Lines.Count > 0)
            {
                var saved = distribution.Lines.Select(x => (x.HolderId, x.Percentage)).ToHashSet();
                isCurrent = saved.SetEquals(await GetHoldersAsync(distribution, ct));
            }

            if (!isCurrent)
                throw new InvalidOperationException(
                    "The result, the retained balance or the shareholders changed since this draft was saved. Edit the draft and save it again, then approve.");
        }

        // Profit: the company owes the holder. Loss or cash call: the holder owes the company.
        private async Task MakeDocumentsAsync(Distribution distribution, DocumentType type, CancellationToken ct)
        {
            var lines = distribution.Lines.Where(x => x.Amount > 0).ToList();
            if (lines.Count == 0) return;

            var companyOwes = distribution.Kind == DistributionKind.Profit;
            var side = companyOwes ? FinancialSide.DistributionPayable : FinancialSide.DistributionReceivable;
            var currencyCode = await _currencyRepo.Query().Where(x => x.Id == distribution.CurrencyId).Select(x => x.CurrencyCode).FirstAsync(ct);

            var companyIds = lines.Select(x => x.HolderId).Append(distribution.CompanyId).ToList();
            var names = await _companyRepo.Query().Where(x => companyIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.CompanyName, ct);

            foreach (var line in lines)
            {
                var supplierId = companyOwes ? line.HolderId : distribution.CompanyId;
                var buyerId = companyOwes ? distribution.CompanyId : line.HolderId;

                var document = Document.Create($"DIST-{distribution.Id}-{line.Id}", type.Id, side, distribution.RecordDate,
                    distribution.CurrencyId, line.Amount, voyageId: null, supplierId: supplierId, buyerId: buyerId,
                    reference: $"Distribution {distribution.Id}");

                document.RebuildSearchVector(names[supplierId], names[buyerId], null, currencyCode, line.Amount.ToString("F2"),
                    null, document.Reference, type.Name, side.ToString(), null);

                line.Attach(document);
            }
        }

        // Made the first time it is needed, so an existing database gets it as well as a new one.
        private async Task<DocumentType> GetDocumentTypeAsync(DistributionKind kind, CancellationToken ct)
        {
            var (code, name) = kind switch
            {
                DistributionKind.Profit => ("DIST-PROFIT", "Profit Distribution"),
                DistributionKind.LossAllocation => ("DIST-LOSS", "Loss Allocation"),
                _ => ("DIST-CALL", "Cash Call")
            };

            var type = await _documentTypeRepo.Query().IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Code == code, ct);
            if (type is not null) return type;

            type = DocumentType.Create(code, name, 900);
            await _documentTypeRepo.AddAsync(type, ct);
            await _documentTypeRepo.SaveChangesAsync(ct);
            return type;
        }

        private async Task<Distribution> GetOrThrowAsync(int id, CancellationToken ct)
            => await _repo.Query().Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw NotFound(id);

        private static KeyNotFoundException NotFound(int id) => new($"Distribution {id} not found.");

        private static readonly Expression<Func<Distribution, DistributionResponse>> ToResponse =
            x => new DistributionResponse
            {
                Id = x.Id,
                CompanyId = x.CompanyId,
                CompanyName = x.Company.CompanyName,
                Kind = x.Kind,
                Status = x.Status,
                PeriodFrom = x.PeriodFrom,
                PeriodTo = x.PeriodTo,
                RecordDate = x.RecordDate,
                CurrencyId = x.CurrencyId,
                CurrencyCode = x.Currency.CurrencyCode,
                PeriodResult = x.PeriodResult,
                RetainedBefore = x.RetainedBefore,
                UncollectedRevenue = x.UncollectedRevenue,
                ProposedAmount = x.ProposedAmount,
                Amount = x.Amount,
                Notes = x.Notes,
                Lines = x.Lines
                    .OrderByDescending(l => l.Percentage).ThenBy(l => l.HolderId)
                    .Select(l => new DistributionLineResponse
                    {
                        Id = l.Id,
                        HolderId = l.HolderId,
                        HolderName = l.Holder.CompanyName,
                        Percentage = l.Percentage,
                        Amount = l.Amount,
                        DocumentId = l.DocumentId,
                        DocNumber = l.Document != null ? l.Document.DocNumber : null,
                        Paid = l.Document != null ? l.Document.Payments.Sum(p => (decimal?)p.PaidAmount) ?? 0m : 0m
                    })
                    .ToList()
            };
    }
}
