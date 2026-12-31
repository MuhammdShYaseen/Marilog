using Marilog.Application.Extensions;
using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.Reports.DocumentReports;
using Marilog.Contracts.DTOs.Requests.DocumentAdjustmentDTOs;
using Marilog.Contracts.DTOs.Requests.DocumentDTOs;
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
    public class DocumentService : IDocumentService
    {
        private readonly IRepository<Document> _repo;
        private readonly IRepository<Currency> _currencyRepo;
        private readonly IRepository<SwiftTransfer> _swiftRepo;
        private readonly IRepository<CrewPayroll> _payrollRepo;

        public DocumentService(
            IRepository<Document> repo,
            IRepository<Currency> currencyRepo,
            IRepository<SwiftTransfer> swiftRepo,
            IRepository<CrewPayroll> payrollRepo)
        {
            _repo = repo;
            _currencyRepo = currencyRepo;
            _swiftRepo = swiftRepo;
            _payrollRepo = payrollRepo;
        }

        // ══ Queries ═══════════════════════════════════════════════════════════════

        public async Task<IReadOnlyList<DocumentResponse>> SearchAsync(
            string term, bool treeView = false, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(term))
                return [];

            var tokens = term.Trim().ToLowerInvariant()
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct()
                .ToArray();

            var docs = await Operating()
                .AsNoTracking()
                .Where(x => x.IsActive && tokens.All(t => x.SearchVector.Contains(t)))
                .OrderByDescending(x => x.DocDate)
                .Take(80)
                .Select(ToResponse())
                .ToListAsync(ct);
            await ApplyBaseRateAsync(docs, ct);
            if (treeView == false)
                return docs;

            await ApplyBaseRateToTreeAsync(docs, ct);
            return BuildTree(await IncludeDescendantsAsync(docs, ct)); ;
        }

        public async Task<DocumentResponse?> GetByIdAsync(
            int id, bool treeView = false, CancellationToken ct = default)
        {
            var result = await _repo.Query()
                .AsNoTracking()
                .Where(x => x.Id == id)
                .Select(ToResponse())
                .FirstOrDefaultAsync(ct);

            if (result != null)
                await ApplyBaseRateAsync(result, ct);

            return result;
        }

        public async Task<DocumentResponse?> GetWithItemsAsync(
            int id, bool treeView = false, CancellationToken ct = default)
        {
            var result = await _repo.Query()
                .AsNoTracking()
                .Where(x => x.Id == id)
                .Select(ToResponseWithItems())
                .FirstOrDefaultAsync(ct);

            if (result != null)
                await ApplyBaseRateAsync(result, ct);

            return result;
        }

        public async Task<DocumentResponse?> GetWithPaymentsAsync(
            int id, bool treeView = false, CancellationToken ct = default)
        {
            var result = await _repo.Query()
                .AsNoTracking()
                .Where(x => x.Id == id)
                .Select(ToResponseWithPayments())
                .FirstOrDefaultAsync(ct);

            if (result != null)
                await ApplyBaseRateAsync(result, ct);

            return result;
        }

        public async Task<DocumentResponse?> GetFullAsync(
            int id, bool treeView = false, CancellationToken ct = default)
        {
            var result = await _repo.Query()
                .AsNoTracking()
                .Where(x => x.Id == id)
                .Select(ToResponseFully())
                .FirstOrDefaultAsync(ct);

            if (result != null)
                await ApplyBaseRateAsync(result, ct);

            return result;
        }

        public async Task<DocumentResponse?> GetByNumberAsync(
            string docNumber, bool treeView = false, CancellationToken ct = default)
        {
            var result = await _repo.Query()
                .AsNoTracking()
                .Where(x => x.DocNumber == docNumber)
                .Select(ToResponse())
                .FirstOrDefaultAsync(ct);

            if (result != null)
                await ApplyBaseRateAsync(result, ct);

            return result;
        }

        public async Task<IReadOnlyList<DocumentResponse>> GetBySupplierAsync(
            int supplierId, bool treeView = false, CancellationToken ct = default)
        {
            var result = await Operating()
                .AsNoTracking()
                .Where(x => x.SupplierId == supplierId && x.IsActive)
                .OrderByDescending(x => x.DocDate)
                .Select(ToResponse())
                .ToListAsync(ct);

            await ApplyBaseRateAsync(result, ct);

            if (treeView == false)
                return result;

            await ApplyBaseRateToTreeAsync(result, ct);
            return BuildTree(await IncludeDescendantsAsync(result, ct));
        }

        // Open documents the other way round between the same two companies, in the same currency.
        // Every side counts: a cash call is offset against a later profit share.
        public async Task<IReadOnlyList<DocumentResponse>> GetOffsetCandidatesAsync(int id, CancellationToken ct = default)
        {
            var document = await _repo.Query()
                .AsNoTracking()
                .Where(x => x.Id == id)
                .Select(x => new { x.SupplierId, x.BuyerId, x.CurrencyId })
                .FirstOrDefaultAsync(ct)
                ?? throw new KeyNotFoundException($"Document {id} not found.");

            if (document.SupplierId is null || document.BuyerId is null) return [];

            var result = await _repo.Query()
                .AsNoTracking()
                .Where(x => x.IsActive && x.Id != id && x.Side != FinancialSide.None
                            && x.SupplierId == document.BuyerId && x.BuyerId == document.SupplierId
                            && x.CurrencyId == document.CurrencyId
                            && (x.Payments.Sum(p => (decimal?)p.PaidAmount) ?? 0m)
                               < x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m))
                .OrderByDescending(x => x.DocDate)
                .Select(ToResponse())
                .ToListAsync(ct);

            await ApplyBaseRateAsync(result, ct);
            return result;
        }

        public async Task<IReadOnlyList<DocumentResponse>> GetByBuyerAsync(int buyerId, bool treeView = false, CancellationToken ct = default)
        {
            var result = await Operating()
                .AsNoTracking()
                .Where(x => x.BuyerId == buyerId && x.IsActive)
                .OrderByDescending(x => x.DocDate)
                .Select(ToResponse())
                .ToListAsync(ct);

            await ApplyBaseRateAsync(result, ct);

            if (treeView == false)
                return result;

            await ApplyBaseRateToTreeAsync(result, ct);
            return BuildTree(await IncludeDescendantsAsync(result, ct));
        }

        public async Task<IReadOnlyList<DocumentResponse>> GetByVesselAsync(
            int vesselId, bool treeView = false, CancellationToken ct = default)
        {
            var result = await Operating()
                .AsNoTracking()
                .Where(x => x.VesselId == vesselId && x.IsActive)
                .OrderByDescending(x => x.DocDate)
                .Select(ToResponse())
                .ToListAsync(ct);

            await ApplyBaseRateAsync(result, ct);

            if (treeView == false)
                return result;

            await ApplyBaseRateToTreeAsync(result, ct);
            return BuildTree(await IncludeDescendantsAsync(result, ct));
        }

        public async Task<IReadOnlyList<DocumentResponse>> GetLastAddedAsync(
            int days, bool treeView = false, CancellationToken ct = default)
        {
            var result = await Operating()
                .AsNoTracking()
                .Where(x => x.CreatedAt >= DateTime.Today.AddDays(-days) && x.IsActive)
                .OrderByDescending(x => x.DocDate)
                .Select(ToResponse())
                .ToListAsync(ct);

            await ApplyBaseRateAsync(result, ct);

            if (treeView == false)
                return result;

            await ApplyBaseRateToTreeAsync(result, ct);
            return BuildTree(await IncludeDescendantsAsync(result, ct));
        }


        public async Task<IReadOnlyList<DocumentResponse>> GetLastUpdatedAsync(
            int days, bool treeView = false, CancellationToken ct = default)
        {
            var result = await Operating()
                .AsNoTracking()
                .Where(x => x.UpdatedAt >= DateTime.Today.AddDays(-days) && x.IsActive)
                .OrderByDescending(x => x.UpdatedAt)
                .Select(ToResponse())
                .ToListAsync(ct);

            await ApplyBaseRateAsync(result, ct);

            if (treeView == false)
                return result;

            await ApplyBaseRateToTreeAsync(result, ct);
            return BuildTree(await IncludeDescendantsAsync(result, ct));
        }
        public async Task<IReadOnlyList<DocumentResponse>> GetByVoyageAsync(
            int voyageId, bool treeView = false, CancellationToken ct = default)
        {
            var result = await Operating()
                .AsNoTracking()
                .Where(v => v.VoyageId == voyageId)
                .Select(ToResponse())
                .ToListAsync(ct);

            await ApplyBaseRateAsync(result, ct);

            if (treeView == false)
                return result;

            await ApplyBaseRateToTreeAsync(result, ct);
            return BuildTree(await IncludeDescendantsAsync(result, ct));
        }

        public async Task<IReadOnlyList<DocumentResponse>> GetByTypeAsync(
            int docTypeId, bool treeView = false, CancellationToken ct = default)
        {
            var result = await Operating()
                .AsNoTracking()
                .Where(x => x.DocTypeId == docTypeId && x.IsActive)
                .OrderByDescending(x => x.DocDate)
                .Select(ToResponse())
                .ToListAsync(ct);

            await ApplyBaseRateAsync(result, ct);

            if (treeView == false)
                return result;

            await ApplyBaseRateToTreeAsync(result, ct);
            return BuildTree(await IncludeDescendantsAsync(result, ct));
        }

        public async Task<IReadOnlyList<DocumentResponse>> GetUnpaidAsync(
            bool treeView = false, CancellationToken ct = default)
        {
            var result = await Operating()
                .AsNoTracking()
                .Where(x => x.IsActive && x.Side != FinancialSide.None &&
                            x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m)
                            > x.Payments.Sum(p => p.PaidAmount))
                .OrderBy(x => x.DocDate)
                .Select(ToResponse())
                .ToListAsync(ct);

            await ApplyBaseRateAsync(result, ct);

            if (treeView == false)
                return result;

            await ApplyBaseRateToTreeAsync(result, ct);
            return BuildTree(await IncludeDescendantsAsync(result, ct));
        }
        public async Task<PagedResponse<DocumentResponse>> GetUnpaidPagedAsync(PagedRequest request, bool treeView = false, CancellationToken ct = default)
        {
            var unpaid = Operating()
                .AsNoTracking()
                .Where(x => x.IsActive && x.Side != FinancialSide.None &&
                            x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m)
                            > x.Payments.Sum(p => p.PaidAmount));

            var companyCounts = await unpaid
                .GroupBy(x => x.SupplierId)
                .Select(g => new { CompanyId = g.Key, Count = g.Count() })
                .OrderBy(g => g.CompanyId)
                .ToListAsync(ct);

            var pages = new List<List<int>>();
            var current = new List<int>();
            var currentCount = 0;

            foreach (var c in companyCounts)
            {
                current.Add(c.CompanyId ?? 0);
                currentCount += c.Count;

                if (currentCount >= request.PageSize)
                {
                    pages.Add(current);
                    current = [];
                    currentCount = 0;
                }
            }

            if (current.Count > 0)
                pages.Add(current);

            var totalCount = companyCounts.Sum(c => c.Count);

            if (request.Page > pages.Count)
                return new PagedResponse<DocumentResponse>
                {
                    Items = [],
                    TotalCount = totalCount,
                    Page = request.Page,
                    PageSize = request.PageSize,
                    TotalPages = pages.Count
                };

            var pageCompanyIds = pages[request.Page - 1];

            var result = await unpaid
                .Where(x => pageCompanyIds.Contains(x.SupplierId ?? 0))
                .OrderBy(x => x.SupplierId)
                .ThenBy(x => x.DocDate)
                .Select(ToResponse())
                .ToListAsync(ct);

            await ApplyBaseRateAsync(result, ct);

            if (treeView)
            {
                await ApplyBaseRateToTreeAsync(result, ct);
                result = BuildTree(await IncludeDescendantsAsync(result, ct)).ToList();
            }

            return new PagedResponse<DocumentResponse>
            {
                Items = result,
                TotalCount = totalCount,
                Page = request.Page,
                PageSize = request.PageSize,
                TotalPages = pages.Count
            };
        }

        // Top-level documents with no financial effect: no side, or a zero amount. Newest first.
        public async Task<PagedResponse<DocumentResponse>> GetNonFinancialPagedAsync(PagedRequest request, bool treeView = false, CancellationToken ct = default)
        {
            var query = Operating()
                .AsNoTracking()
                .Where(x => x.IsActive
                            && x.ParentDocumentId == null
                            && (x.Side == FinancialSide.None || x.TotalAmount == 0));

            var totalCount = await query.CountAsync(ct);

            var result = await query
                .OrderByDescending(x => x.DocDate)
                .ThenByDescending(x => x.Id)
                .Skip((request.Page - 1) * request.PageSize)
                .Take(request.PageSize)
                .Select(ToResponse())
                .ToListAsync(ct);

            await ApplyBaseRateAsync(result, ct);

            if (treeView)
            {
                await ApplyBaseRateToTreeAsync(result, ct);
                result = BuildTree(await IncludeDescendantsAsync(result, ct)).ToList();
            }

            return new PagedResponse<DocumentResponse>
            {
                Items = result,
                TotalCount = totalCount,
                Page = request.Page,
                PageSize = request.PageSize
            };
        }

        // ══ Aging ═════════════════════════════════════════════════════════════════
        // All open operating documents as of today — no filters.
        // Expenses = expense docs by supplier, Revenues = revenue docs by buyer.
        public async Task<AgingReport> GetAgingAsync(CancellationToken ct = default)
        {
            var baseRate = await GetBaseCurrencyExchangeRate(ct);
            var today = DateOnly.FromDateTime(DateTime.Today);

            // Every open document with a financial side, assets included: an unpaid asset purchase
            // is a real payable, an unpaid asset sale a real receivable (they stay out of P&L only).
            // Distributions stay out: they are between a company and its shareholders.
            var open = await _repo.Query()
                .AsNoTracking()
                .Where(x => x.IsActive &&
                            FinancialSideRules.Own.Contains(x.Side) &&
                            (x.Payments.Sum(p => (decimal?)p.PaidAmount) ?? 0m)
                            < x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m))
                .Select(x => new
                {
                    x.Side,
                    x.SupplierId,
                    SupplierName = x.Supplier != null ? x.Supplier.CompanyName : null,
                    x.BuyerId,
                    BuyerName = x.Buyer != null ? x.Buyer.CompanyName : null,
                    x.DocDate,
                    x.DocDue,
                    Remaining = x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m)
                              - (x.Payments.Sum(p => (decimal?)p.PaidAmount) ?? 0m),
                    x.Currency.ExchangeRate
                })
                .ToListAsync(ct);

            var payables = open
                     .Where(x => x.Side is FinancialSide.Expense or FinancialSide.AssetPurchase)
                                .Select(x => (x.SupplierId, x.SupplierName, x.BuyerId, DocumentDueRules.EffectiveDue(x.DocDate, x.DocDue), x.Remaining * x.ExchangeRate / baseRate.ExchangeRate));

            var receivables = open
                     .Where(x => x.Side is FinancialSide.Revenue or FinancialSide.AssetSale)
                                .Select(x => (x.BuyerId, x.BuyerName, x.SupplierId, DocumentDueRules.EffectiveDue(x.DocDate, x.DocDue), x.Remaining * x.ExchangeRate / baseRate.ExchangeRate));

            return new AgingReport
            {
                AsOf = today,
                BaseCurrencyCode = baseRate.Code,
                Expenses = BuildAging(payables, today),
                Revenues = BuildAging(receivables, today)
            };
        }

        // Groups open amounts by company and puts each one in a bucket by days past due.
        // Documents with no due date are due 30 days after their document date.
        private static List<AgingRow> BuildAging(IEnumerable<(int? CompanyId, string? CompanyName, int? OtherPartyId, DateOnly Due, decimal Amount)> docs, DateOnly today)
        {
            return docs
                .GroupBy(d => d.CompanyId ?? 0)
                .Select(g =>
                {
                    var row = new AgingRow
                    {
                        CompanyId = g.Key,
                        CompanyName = g.First().CompanyName ?? "—",
                        OtherPartyId = g.Select(d => d.OtherPartyId).Distinct().Count() == 1 ? g.First().OtherPartyId : null
                    };

                    foreach (var d in g)
                    {
                        var daysLate = today.DayNumber - d.Due.DayNumber;

                        if (daysLate <= 0) row.NotDue += d.Amount;
                        else if (daysLate <= 30) row.Days1To30 += d.Amount;
                        else if (daysLate <= 60) row.Days31To60 += d.Amount;
                        else if (daysLate <= 90) row.Days61To90 += d.Amount;
                        else row.Over90 += d.Amount;

                        if (daysLate > 0) row.OverdueCount++;
                        else if (daysLate >= -30) row.DueWithin30 += d.Amount;
                    }

                    return row;
                })
                .OrderByDescending(r => r.Total)
                .ToList();
        }
        // ══ Statement of account ══════════════════════════════════════════════════
        // The balance between the two parties is documents (with their adjustments) against
        // the money that actually moved between them — not against allocations:
        //  • every SWIFT between the two is a line on its own date, allocated or not, so money
        //    paid in advance (a PDA) or overpaid shows in the balance until a later invoice uses it;
        //  • a payment funded by one of those SWIFTs is matching only — the SWIFT already counts;
        //  • a payment without a SWIFT (cash, …) or funded by a SWIFT from a third company
        //    stays a line of its own, as before.
        // Incoming SWIFTs count once the bank confirms them (Received); our own outgoing ones count
        // from the transaction date. Cancelled ones never count. In base currency.
        // Debit = the buyer owes more, Credit = the buyer owes less.
        public async Task<StatementReport> GetStatementAsync(
            int sellerId, int buyerId, DateOnly? from, DateOnly? to, CancellationToken ct = default)
        {
            var baseRate = await GetBaseCurrencyExchangeRate(ct);

            var docs = await _repo.Query()
                .AsNoTracking()
                .Where(x => x.IsActive && x.Side != FinancialSide.None &&
                            ((x.SupplierId == sellerId && x.BuyerId == buyerId) ||
                             (x.SupplierId == buyerId && x.BuyerId == sellerId)))
                .Select(x => new
                {
                    x.Id,
                    x.DocNumber,
                    DocTypeName = x.DocType != null ? x.DocType.Name : null,
                    x.DocDate,
                    x.TotalAmount,
                    SupplierName = x.Supplier != null ? x.Supplier.CompanyName : null,
                    BuyerName = x.Buyer != null ? x.Buyer.CompanyName : null,
                    IssuedBySeller = x.SupplierId == sellerId,
                    x.Currency.ExchangeRate,
                    Adjustments = x.Adjustments.Select(a => new { a.AdjustmentDate, a.Amount, a.Reason }).ToList(),
                    Payments = x.Payments.Select(p => new { p.PaymentDate, p.PaidAmount, p.PaymentMethod, p.SwiftTransferId }).ToList()
                })
                .ToListAsync(ct);

            var transfers = (await _swiftRepo.Query()
                .AsNoTracking()
                .Where(s => s.IsActive && !s.IsDeleted && s.Status != SwiftTransferStatus.Cancelled &&
                            ((s.SenderCompanyId == sellerId && s.ReceiverCompanyId == buyerId) ||
                             (s.SenderCompanyId == buyerId && s.ReceiverCompanyId == sellerId)))
                .Select(s => new
                {
                    s.Id,
                    s.SwiftReference,
                    s.TransactionDate,
                    s.ReceivedDate,
                    s.Status,
                    s.Amount,
                    SentBySeller = s.SenderCompanyId == sellerId,
                    SenderIsOwn = s.SenderCompany != null && s.SenderCompany.IsOwnCompany,
                    SenderName = s.SenderCompany != null ? s.SenderCompany.CompanyName : null,
                    ReceiverName = s.ReceiverCompany != null ? s.ReceiverCompany.CompanyName : null,
                    CurrencyCode = s.Currency.CurrencyCode,
                    s.Currency.ExchangeRate,
                    Allocated = s.Payments.Sum(p => p.SwiftAmount ?? 0m)
                })
                .ToListAsync(ct))
                // Incoming money not yet confirmed by the bank isn't on the account yet.
                .Where(s => s.Status == SwiftTransferStatus.Received || s.SenderIsOwn)
                .ToList();

            var countedSwiftIds = transfers.Select(s => s.Id).ToHashSet();

            // (date, order within the day, line) — signed amount: + = buyer owes more
            var entries = new List<(DateOnly Date, int Order, string Description, int DocumentId, decimal Amount)>();

            // Each line in whole cents so the totals add up exactly; zero-value lines are left out.
            void Add(DateOnly date, int order, string description, int documentId, decimal amount)
            {
                amount = Math.Round(amount, 2);
                if (amount != 0) entries.Add((date, order, description, documentId, amount));
            }

            foreach (var d in docs)
            {
                var toBase = d.ExchangeRate / baseRate.ExchangeRate;
                var sign = d.IssuedBySeller ? 1m : -1m;   // a document the buyer issued counts the other way
                var name = $"{d.DocTypeName} {d.DocNumber}".Trim();

                Add(d.DocDate, 0, name, d.Id, d.TotalAmount * toBase * sign);

                foreach (var a in d.Adjustments)
                    Add(a.AdjustmentDate, 1, $"Adjustment — {d.DocNumber}{(string.IsNullOrWhiteSpace(a.Reason) ? "" : ": " + a.Reason)}",
                        d.Id, a.Amount * toBase * sign);

                // A payment funded by a SWIFT between the two parties is matching only: the SWIFT line counts the money.
                foreach (var p in d.Payments.Where(p => p.SwiftTransferId is null || !countedSwiftIds.Contains(p.SwiftTransferId.Value)))
                    Add(p.PaymentDate, 2, $"Payment ({p.PaymentMethod}) — {d.DocNumber}",
                        d.Id, -p.PaidAmount * toBase * sign);
            }

            foreach (var s in transfers)
            {
                var toBase = s.ExchangeRate / baseRate.ExchangeRate;
                var sign = s.SentBySeller ? 1m : -1m;   // money from the buyer reduces what it owes; a refund from the seller increases it
                var unallocated = s.Amount - s.Allocated;
                var note = unallocated > 0
                    ? $" — {unallocated.ToString("N2", System.Globalization.CultureInfo.InvariantCulture)} {s.CurrencyCode} not allocated"
                    : string.Empty;

                // DocumentId 0: a SWIFT line isn't a document.
                Add(s.ReceivedDate ?? s.TransactionDate, 2, $"SWIFT {s.SwiftReference}{note}", 0, s.Amount * toBase * sign);
            }

            var ordered = entries.OrderBy(e => e.Date).ThenBy(e => e.Order).ThenBy(e => e.DocumentId).ToList();

            var opening = ordered.Where(e => from.HasValue && e.Date < from.Value).Sum(e => e.Amount);
            var balance = opening;
            var lines = new List<StatementLine>();

            foreach (var e in ordered.Where(e => (!from.HasValue || e.Date >= from.Value) && (!to.HasValue || e.Date <= to.Value)))
            {
                balance += e.Amount;
                lines.Add(new StatementLine
                {
                    Date = e.Date,
                    Description = e.Description,
                    DocumentId = e.DocumentId,
                    Debit = e.Amount > 0 ? e.Amount : 0m,
                    Credit = e.Amount < 0 ? -e.Amount : 0m,
                    Balance = balance
                });
            }

            // Party names from the first document, or from the first SWIFT when there are no documents.
            var first = docs.FirstOrDefault();
            var firstTransfer = transfers.FirstOrDefault();
            var sellerName = first is null ? null : first.IssuedBySeller ? first.SupplierName : first.BuyerName;
            var buyerName = first is null ? null : first.IssuedBySeller ? first.BuyerName : first.SupplierName;
            sellerName ??= firstTransfer is null ? null : firstTransfer.SentBySeller ? firstTransfer.SenderName : firstTransfer.ReceiverName;
            buyerName ??= firstTransfer is null ? null : firstTransfer.SentBySeller ? firstTransfer.ReceiverName : firstTransfer.SenderName;

            return new StatementReport
            {
                SellerName = sellerName ?? string.Empty,
                BuyerName = buyerName ?? string.Empty,
                From = from,
                To = to,
                BaseCurrencyCode = baseRate.Code,
                OpeningBalance = opening,
                TotalDebit = lines.Sum(l => l.Debit),
                TotalCredit = lines.Sum(l => l.Credit),
                ClosingBalance = balance,
                Lines = lines
            };
        }
        public async Task<IReadOnlyList<DocumentResponse>> GetChildrenAsync(
            int parentDocumentId, CancellationToken ct = default)
        {
            var result = await Operating()
                .AsNoTracking()
                .Where(x => x.ParentDocumentId == parentDocumentId)
                .OrderBy(x => x.DocDate)
                .Select(ToResponse())
                .ToListAsync(ct);

            await ApplyBaseRateAsync(result, ct);
            return result;
        }

        public async Task<IReadOnlyList<DocumentResponse>> GetAllAsTreeAsync(
            CancellationToken ct = default)
        {
            // ── Query واحدة تجلب كل المستندات ────────────────────────────────────
            var result = await Operating()
                .AsNoTracking()
                .OrderBy(x => x.DocDate)
                .Select(ToResponseFully())
                .ToListAsync(ct);

            await ApplyBaseRateToTreeAsync(result, ct);
            return BuildTree(await IncludeDescendantsAsync(result, ct));
        }

        public async Task<DocumentResponse?> GetTreeByDocumentIdAsync(
            int documentId, CancellationToken ct = default)
        {
            // ── نجلب كل المستندات مرة واحدة ──────────────────────────────────────
            var result = await _repo.Query()
                .AsNoTracking()
                .OrderBy(x => x.DocDate)
                .Select(ToResponseFully())
                .ToListAsync(ct);

            await ApplyBaseRateToTreeAsync(result, ct);

            // ── نبحث عن الجذر الذي ينتمي إليه هذا الـ document ───────────────────
            var rootId = FindRootId(result, documentId);
            if (rootId is null) return null;

            // ── نبني الشجرة كاملة ابتداءً من الجذر ───────────────────────────────
            var roots = BuildTree(await IncludeDescendantsAsync(result, ct));
            return roots.FirstOrDefault(r => r.Id == rootId);
        }

        // ══ Commands ══════════════════════════════════════════════════════════════

        public async Task<DocumentResponse> CreateAsync(
            CreateDocumentRequest createDto, CancellationToken ct = default)
        {
            EnsureNotFromDistribution(createDto.Side);
            await EnsureUniqueDocNumberAsync(createDto.DocNumber, excludeId: null, ct);

            var document = Document.Create(
                docNumber: createDto.DocNumber,
                docTypeId: createDto.DocTypeId,
                side: createDto.Side,
                docDate: createDto.DocDate,
                currencyId: createDto.CurrencyId,
                totalAmount: createDto.TotalAmount,
                voyageId: createDto.VoyageId,
                supplierId: createDto.SupplierId,
                buyerId: createDto.BuyerId,
                vesselId: createDto.VesselId,
                portId: createDto.PortId,
                parentDocumentId: createDto.ParentDocumentId,
                reference: createDto.Reference,
                docDue: createDto.DocDue);

            await _repo.AddAsync(document, ct);
            await _repo.SaveChangesAsync(ct);

            await BuildSearchVectorAsync(document, ct);
            await _repo.SaveChangesAsync(ct);

            return new DocumentResponse
            {
                Id = document.Id,
                DocNumber = document.DocNumber,
                DocDate = document.DocDate,
                TotalAmount = document.TotalAmount,
                NetAmount = document.TotalAmount,
                SupplierId = document.SupplierId,
                BuyerId = document.BuyerId,
                VesselId = document.VesselId,
                PortId = document.PortId,
                ParentDocumentId = document.ParentDocumentId,
                Reference = document.Reference,
                Side = document.Side,
                VoyageId = document.VoyageId,
                DocDue = document.DocDue,
            };
        }

        public async Task<IReadOnlyList<DocumentResponse>> CreateRangeAsync(
            IEnumerable<CreateDocumentRequest> commands, CancellationToken ct = default)
        {
            var documents = new List<Document>();

            foreach (var c in commands)
            {
                EnsureNotFromDistribution(c.Side);
                await EnsureUniqueDocNumberAsync(c.DocNumber, excludeId: null, ct);

                documents.Add(Document.Create(
                    docNumber: c.DocNumber,
                    docTypeId: c.DocTypeId,
                    side: c.Side,
                    docDate: c.DocDate,
                    currencyId: c.CurrencyId,
                    totalAmount: c.TotalAmount,
                    voyageId: c.VoyageId,
                    supplierId: c.SupplierId,
                    buyerId: c.BuyerId,
                    vesselId: c.VesselId,
                    portId: c.PortId,
                    parentDocumentId: c.ParentDocumentId,
                    reference: c.Reference,
                    docDue: c.DocDue));
            }

            await _repo.AddRangeAsync(documents, ct);
            await _repo.SaveChangesAsync(ct);

            foreach (var doc in documents)
                await BuildSearchVectorAsync(doc, ct);

            await _repo.SaveChangesAsync(ct);

            return documents
                .Select(doc => new DocumentResponse
                {
                    DocNumber = doc.DocNumber,
                    DocDate = doc.DocDate,
                    DocDue = doc.DocDue,
                    TotalAmount = doc.TotalAmount,
                    NetAmount = doc.TotalAmount,
                    SupplierId = doc.SupplierId,
                    BuyerId = doc.BuyerId,
                    VesselId = doc.VesselId,
                    PortId = doc.PortId,
                    ParentDocumentId = doc.ParentDocumentId,
                    Reference = doc.Reference,
                    Side = doc.Side,
                })
                .ToList();
        }

        public async Task UpdateAsync(
            int id, UpdateDocumentRequest updateDto, CancellationToken ct = default)
        {
            var document = await GetWithPaymentsOrThrowAsync(id, ct);
            EnsureNotFromDistribution(document.Side);
            EnsureNotFromDistribution(updateDto.Side);

            if (document.Payments.Count > 0 && updateDto.TotalAmount != document.TotalAmount)
                throw new InvalidOperationException(
                    "Cannot modify TotalAmount for a document that has payments. Add an adjustment instead.");


            // Parent changed from the form: the same group rules as Link / Unlink.
            int? keepGroupId = null;
            if (updateDto.ParentDocumentId != document.ParentDocumentId)
            {
                if (updateDto.ParentDocumentId is int newParentId)
                    await EnsureCanLinkAsync(document, newParentId, ct);
                else
                    keepGroupId = await GroupOfAsync(document, ct);
            }

            document.Update(
                docTypeId: updateDto.DocTypeId,
                side: updateDto.Side,
                docNumber: updateDto.DocNumber,
                docDate: updateDto.DocDate,
                currencyId: updateDto.CurrencyId,
                totalAmount: updateDto.TotalAmount,
                voyageId: updateDto.VoyageId,
                parentDocumentId: updateDto.ParentDocumentId,
                supplierId: updateDto.SupplierId,
                buyerId: updateDto.BuyerId,
                vesselId: updateDto.VesselId,
                portId: updateDto.PortId,
                reference: updateDto.Reference,
                docDue: updateDto.DocDue);


            // Unlinked from its parent: stays in the group it was in, now as a top-level document.
            if (keepGroupId is int groupId)
                document.AddToGroup(groupId);

            _repo.Update(document);
            await BuildSearchVectorAsync(document, ct);
            await _repo.SaveChangesAsync(ct);
        }

        public async Task LinkToParentAsync(
            int id, int parentDocumentId, CancellationToken ct = default)
        {
            var document = await GetOrThrowAsync(id, ct);
            EnsureNotFromDistribution(document.Side);

            var parentExists = await _repo.Query()
                .AsNoTracking()
                .AnyAsync(x => x.Id == parentDocumentId, ct);

            if (!parentExists)
                throw new KeyNotFoundException($"Parent document {parentDocumentId} not found.");

            await EnsureCanLinkAsync(document, parentDocumentId, ct);

            document.LinkToParent(parentDocumentId);
            _repo.Update(document);
            await _repo.SaveChangesAsync(ct);
        }

        public async Task UnlinkFromParentAsync(int id, CancellationToken ct = default)
        {
            var document = await GetOrThrowAsync(id, ct);
            // Stays in the group it was in through its parent, now as a top-level document.
            document.UnlinkFromParent(await GroupOfAsync(document, ct)); ;
            _repo.Update(document);
            await _repo.SaveChangesAsync(ct);
        }

        public async Task ActivateAsync(int id, CancellationToken ct = default)
        {
            var document = await GetOrThrowAsync(id, ct);
            EnsureNotFromDistribution(document.Side);
            document.Activate();
            _repo.Update(document);
            await _repo.SaveChangesAsync(ct);
        }

        public async Task DeactivateAsync(int id, CancellationToken ct = default)
        {
            var document = await GetOrThrowAsync(id, ct);
            EnsureNotFromDistribution(document.Side);
            document.Deactivate();
            _repo.Update(document);
            await _repo.SaveChangesAsync(ct);
        }

        public async Task DeleteAsync(int id, CancellationToken ct = default)
        {
            var document = await _repo.Query()
                .Include(x => x.Payments)
                .FirstOrDefaultAsync(x => x.Id == id, ct)
                ?? throw new KeyNotFoundException($"Document {id} not found.");

            EnsureNotFromDistribution(document.Side);

            // ── Guard 1: له مدفوعات ──────────────────────────────────────────────
            if (document.Payments.Any())
                throw new InvalidOperationException(
                    "Cannot delete a document that has payments. Deactivate it instead.");

            // ── Guard 2: له أبناء ────────────────────────────────────────────────
            var hasChildren = await _repo.Query()
                .AnyAsync(x => x.ParentDocumentId == id, ct);

            if (hasChildren)
                throw new InvalidOperationException(
                    "Cannot delete a document that has sub-documents. " +
                    "Delete or unlink the sub-documents first.");

            _repo.HardDelete(document);
            await _repo.SaveChangesAsync(ct);
        }

        // ══ Items ═════════════════════════════════════════════════════════════════

        public async Task<DocumentItemResponse> AddItemAsync(
            int documentId, string productName, decimal quantity, decimal unitPrice,
            string? unit = null, CancellationToken ct = default)
        {
            var document = await GetWithItemsOrThrowAsync(documentId, ct);

            var item = document.AddItem(productName, quantity, unitPrice, unit);

            _repo.Update(document);
            await _repo.SaveChangesAsync(ct);

            return new DocumentItemResponse
            {
                Id = item.Id,
                ProductName = item.ProductName,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                LineTotal = item.LineTotal,
                Unit = item.Unit,
            };
        }

        public async Task<IReadOnlyList<DocumentItemResponse>> AddItemsRangeAsync(
            int documentId, IEnumerable<AddDocumentItemRequest> commands,
            CancellationToken ct = default)
        {
            var document = await GetWithItemsOrThrowAsync(documentId, ct);

            var items = commands
                .Select(c => document.AddItem(c.ProductName, c.Quantity, c.UnitPrice, c.Unit))
                .ToList();

            _repo.Update(document);
            await _repo.SaveChangesAsync(ct);

            return items
                .Select(i => new DocumentItemResponse
                {
                    Id = i.Id,
                    ProductName = i.ProductName,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    LineTotal = i.LineTotal,
                    Unit = i.Unit,
                })
                .ToList();
        }

        public async Task UpdateItemAsync(
            int documentId, int itemId, string productName, decimal quantity,
            decimal unitPrice, string? unit = null, CancellationToken ct = default)
        {
            var document = await GetWithItemsOrThrowAsync(documentId, ct);
            document.UpdateItem(itemId, productName, quantity, unitPrice, unit);
            _repo.Update(document);
            await _repo.SaveChangesAsync(ct);
        }

        public async Task RemoveItemAsync(
            int documentId, int itemId, CancellationToken ct = default)
        {
            var document = await GetWithItemsOrThrowAsync(documentId, ct);
            document.RemoveItem(itemId);
            _repo.Update(document);
            await _repo.SaveChangesAsync(ct);
        }

        public async Task<IReadOnlyList<PriceHistoryResponse>> GetPriceHistoryAsync(
            string productName, DateOnly? from = null, DateOnly? to = null,
            int? supplierId = null, int? vesselId = null, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(productName))
                return [];

            var term = productName.Trim().ToLowerInvariant();

            var docs = Operating()
                .AsNoTracking()
                .Where(d => d.IsActive && d.Side == FinancialSide.Expense);

            if (from.HasValue)
                docs = docs.Where(d => d.DocDate >= from);

            if (to.HasValue)
                docs = docs.Where(d => d.DocDate <= to);

            if (supplierId.HasValue)
                docs = docs.Where(d => d.SupplierId == supplierId);

            if (vesselId.HasValue)
                docs = docs.Where(d => d.VesselId == vesselId);

            var results = await docs
                .SelectMany(d => d.Items, (doc, item) => new { doc, item })
                .Where(x => x.item.ProductName.ToLower().Contains(term))
                .OrderBy(x => x.doc.DocDate)
                .ThenBy(x => x.doc.Id)
                .ThenBy(x => x.item.Id)
                .Select(x => new PriceHistoryResponse
                {
                    DocumentId = x.doc.Id,
                    DocDate = x.doc.DocDate,
                    DocumentNumber = x.doc.DocNumber,
                    Buyer = x.doc.Buyer != null ? x.doc.Buyer.CompanyName : "",
                    SupplierId = x.doc.SupplierId,
                    Supplier = x.doc.Supplier != null ? x.doc.Supplier.CompanyName : "",
                    VesselName = x.doc.Vessel != null ? x.doc.Vessel.VesselName : "",
                    ProductName = x.item.ProductName,
                    UnitPrice = x.item.UnitPrice,
                    CurrencyCode = x.doc.Currency.CurrencyCode,
                    UnitPriceInBaseCurrency = x.item.UnitPrice * x.doc.Currency.ExchangeRate,
                    Quantity = x.item.Quantity,
                    Unit = x.item.Unit,
                })
                .ToListAsync(ct);

            await ApplyBaseRateAsync(results, ct);

            // نسبة التغير عن السعر السابق لنفس المورد فقط (في C# بعد سحب البيانات، مو بالـ query)
            foreach (var supplierRows in results.Where(r => r.SupplierId.HasValue).GroupBy(r => r.SupplierId))
            {
                PriceHistoryResponse? previous = null;

                foreach (var row in supplierRows)
                {
                    if (previous is not null && previous.UnitPriceInBaseCurrency != 0)
                    {
                        var change = (row.UnitPriceInBaseCurrency - previous.UnitPriceInBaseCurrency)
                                   / previous.UnitPriceInBaseCurrency * 100;

                        row.ChangePercent = Math.Round(change, 1);
                    }

                    previous = row;
                }
            }

            return results;
        }

        // ══ Adjustments ═══════════════════════════════════════════════════════════

        public async Task<AdjustmentResponse> AddAdjustmentAsync(
            CreateAdjustmentRequest request, CancellationToken ct = default)
        {
            var document = await GetWithAdjustmentsOrThrowAsync(
                d => d.Id == request.DocumentId,
                $"Document {request.DocumentId} not found.",
                ct);

            EnsureNotFromDistribution(document.Side);
            var adjustment = document.AddAdjustment(
                request.Amount,
                request.AdjustmentDate,
                request.Reason);

            _repo.Update(document);
            await _repo.SaveChangesAsync(ct);

            return ToAdjustmentResponse(document.Id, adjustment);
        }

        public async Task<AdjustmentResponse> UpdateAdjustmentAsync(
            int adjustmentId, UpdateAdjustmentRequest request, CancellationToken ct = default)
        {
            var document = await GetWithAdjustmentsOrThrowAsync(
                d => d.Adjustments.Any(a => a.Id == adjustmentId),
                $"Adjustment {adjustmentId} not found.",
                ct);

            EnsureNotFromDistribution(document.Side);
            document.UpdateAdjustment(
                adjustmentId,
                request.Amount,
                request.AdjustmentDate,
                request.Reason);

            _repo.Update(document);
            await _repo.SaveChangesAsync(ct);

            var updated = document.Adjustments.First(a => a.Id == adjustmentId);
            return ToAdjustmentResponse(document.Id, updated);
        }

        public async Task RemoveAdjustmentAsync(
            int adjustmentId, CancellationToken ct = default)
        {
            var document = await GetWithAdjustmentsOrThrowAsync(
                d => d.Adjustments.Any(a => a.Id == adjustmentId),
                $"Adjustment {adjustmentId} not found.",
                ct);

            EnsureNotFromDistribution(document.Side);
            document.RemoveAdjustment(adjustmentId);

            _repo.Update(document);
            await _repo.SaveChangesAsync(ct);
        }

        public async Task<DocumentReport> GetFilteredDocsReportAsync(
     DocumentFilterOptions options, CancellationToken ct = default)
        {
            var baseRate = await GetBaseCurrencyExchangeRate(ct);

            var query = _repo.Query()
                .AsNoTracking()
                .Include(v => v.Voyage)
                .Include(ve => ve.Vessel)
                .Include(p => p.Port)
                .Where(x => x.IsActive)
                .Where(x => x.Side == FinancialSide.Revenue || x.Side == FinancialSide.Expense);

            // ─── فلترة ───────────────────────────────────────────────────────────
            query = query
                .WhereSupplierIn(options.SupplierIds)
                .WhereBuyerIn(options.BuyerIds)
                .WhereDocTypeIn(options.DocTypeIds)
                .WhereVesselIn(options.VesselIds)
                .WhereVoyageIn(options.VoyageIds)
                .WherePaymentStatus(options.PaymentStatus)
                .WhereDue(options.DueStatus, options.DueSoonDays);

            if (options.Side.HasValue)
                query = query.Where(x => x.Side == options.Side.Value);
            else
                query = query.Where(x => x.Side == FinancialSide.Revenue || x.Side == FinancialSide.Expense);

            if (options.FromDate.HasValue || options.ToDate.HasValue)
            {
                if (options.FromDate.HasValue)
                    query = query.Where(x => x.DocDate >= options.FromDate.Value);

                if (options.ToDate.HasValue)
                    query = query.Where(x => x.DocDate <= options.ToDate.Value);
            }
            else if (options.LastDays.HasValue)
            {
                var threshold = DateTime.UtcNow.AddDays(-options.LastDays.Value);
                query = query.Where(x => x.DocDate.ToDateTime(TimeOnly.MinValue) >= threshold);
            }
            else
            {
                if (options.Year.HasValue)
                    query = query.Where(x => x.DocDate.Year == options.Year.Value);

                if (options.Month.HasValue)
                    query = query.Where(x => x.DocDate.Month == options.Month.Value);
            }

            // ─── ترتيب ───────────────────────────────────────────────────────────
            query = query.OrderByDescending(x => x.DocDate);

            var docs = await query
                .Select(x => new
                {
                    Id = x.Id,
                    Paid = x.Payments.Sum(p => (decimal?)p.PaidAmount) ?? 0m,
                    SupplierId = x.SupplierId,
                    BuyerId = x.BuyerId,
                    VesselId = x.VesselId,
                    DocTypeId = x.DocTypeId,
                    DocDate = x.DocDate,
                    DocDue = x.DocDue,
                    TotalAmount = x.TotalAmount,
                    Adjustments = x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m,
                    CurrencyId = x.CurrencyId,
                    CurrencyCode = x.Currency.CurrencyCode,
                    ExchangeRate = x.Currency.ExchangeRate,
                    SupplierName = x.Supplier != null ? x.Supplier.CompanyName : null,
                    BuyerName = x.Buyer != null ? x.Buyer.CompanyName : null,
                    VesselName = x.Vessel != null ? x.Vessel.VesselName : null,
                    DocTypeName = x.DocType != null ? x.DocType.Name : null,
                    DocNumber = x.DocNumber,
                    Side = x.Side,
                    VoyageId = x.VoyageId,
                    VoyageNumber = x.Voyage != null ? x.Voyage.VoyageNumber : null,
                    VoyageSummary = x.Voyage != null && x.Voyage.Stops.Any()
                        ? "From : " + x.Voyage.Stops.OrderBy(s => s.StopOrder).Select(s => s.Port.PortName).FirstOrDefault()
                          + " To : " + x.Voyage.Stops.OrderByDescending(s => s.StopOrder).Select(s => s.Port.PortName).FirstOrDefault()
                        : null,
                })
                .ToListAsync(ct);

            // ─── Adjustment rows — نفس الـ query المفلترة، نزول لمستوى التسوية ───
            // للعرض التفصيلي فقط — بالعملة الأصلية، لا تدخل في أي حساب أدناه
            var adjustments = await query
                .SelectMany(d => d.Adjustments, (d, adj) => new AdjustmentReportRow
                {
                    AdjustmentId = adj.Id,
                    AdjustmentDate = adj.AdjustmentDate,
                    Amount = adj.Amount,
                    Reason = adj.Reason,

                    DocumentId = d.Id,
                    DocNumber = d.DocNumber,
                    DocDate = d.DocDate,
                    DocTypeName = d.DocType != null ? d.DocType.Name : null,
                    CurrencyCode = d.Currency.CurrencyCode,

                    SupplierName = d.Supplier != null ? d.Supplier.CompanyName : null,
                    BuyerName = d.Buyer != null ? d.Buyer.CompanyName : null,
                    VesselName = d.Vessel != null ? d.Vessel.VesselName : null,
                    Side = d.Side,
                })
                .ToListAsync(ct);

            // ─── تحويل إلى DTO مع المبالغ بالعملة الأصلية والمبالغ بالعملة الأساسية ──
            var documents = docs
                .Select(x => new DocumentResponse
                {
                    Id = x.Id,
                    SupplierId = x.SupplierId,
                    BuyerId = x.BuyerId,
                    VesselId = x.VesselId,
                    DocTypeId = x.DocTypeId,
                    DocDate = x.DocDate,
                    DocDue = x.DocDue,
                    TotalAmount = x.TotalAmount,
                    AdjustmentsTotal = x.Adjustments,
                    NetAmount = x.TotalAmount + x.Adjustments,
                    PaidAmount = x.Paid,
                    Remaining = x.TotalAmount + x.Adjustments - x.Paid,
                    // PaymentStatus is computed from these two — without them every row showed "Unpaid"
                    TotalPaid = x.Paid,
                    RemainingBalance = x.TotalAmount + x.Adjustments - x.Paid,
                    IsFullyPaid = x.TotalAmount + x.Adjustments <= x.Paid,
                    CurrencyCode = x.CurrencyCode,
                    CurrencyId = x.CurrencyId,

                    // المبالغ بالعملة الأساسية للمقارنة
                    TotalAmountBase = (x.TotalAmount + x.Adjustments) * x.ExchangeRate / baseRate.ExchangeRate,
                    PaidAmountBase = x.Paid * x.ExchangeRate / baseRate.ExchangeRate,
                    RemainingBase = (x.TotalAmount + x.Adjustments - x.Paid) * x.ExchangeRate / baseRate.ExchangeRate,

                    SupplierName = x.SupplierName,
                    BuyerName = x.BuyerName,
                    VesselName = x.VesselName,
                    DocTypeName = x.DocTypeName,
                    DocNumber = x.DocNumber,
                    Side = x.Side,
                    VoyageId = x.VoyageId,
                    VoyageNumber = x.VoyageNumber,
                    VoyageSummary = x.VoyageSummary,
                })
                .ToList();

            var totalValueBase = documents.Sum(d => d.TotalAmountBase);
            var totalPaidBase = documents.Sum(d => d.PaidAmountBase);
            var totalRemainingBase = documents.Sum(d => d.RemainingBase);

            // ─── Adjustments reconciliation — base currency ──────────────────────
            // الأصلي محسوب بالطرح حتى تُقفل المعادلة تماماً:
            // TotalOriginalValue + TotalAdjustments == TotalValue
            var totalAdjustmentsBase = docs
                .Sum(x => x.Adjustments * x.ExchangeRate / baseRate.ExchangeRate);

            var totalOriginalValueBase = totalValueBase - totalAdjustmentsBase;

            // ─── Crew payroll (office-paid) ──────────────────────────────────────
            // An expense of its month and vessel from approval on; kept apart from the
            // document totals (TotalValue / Paid / Remaining stay documents only).
            var payroll = await GetOfficePayrollAsync(options, baseRate.ExchangeRate, ct);
            var payrollExpenseBase = payroll.Sum(p => p.AmountBase);
            // ─── Monthly ─────────────────────────────────────────────────────────
            var monthlySummary = documents
                .GroupBy(d => new { d.DocDate.Year, d.DocDate.Month })
                .Select(g => new MonthlyDocumentSummary
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    TotalValue = g.Sum(d => d.TotalAmountBase),
                    TotalPaid = g.Sum(d => d.PaidAmountBase),
                    TotalRemain = g.Sum(d => d.RemainingBase),
                    Revenue = g.Where(d => d.Side == FinancialSide.Revenue).Sum(d => d.TotalAmountBase),
                    Expense = g.Where(d => d.Side == FinancialSide.Expense).Sum(d => d.TotalAmountBase),
                    NetPosition = g.Where(d => d.Side == FinancialSide.Revenue).Sum(d => d.TotalAmountBase)
                                - g.Where(d => d.Side == FinancialSide.Expense).Sum(d => d.TotalAmountBase),
                    Count = g.Count(),
                })
                .OrderBy(m => m.Year).ThenBy(m => m.Month)
                .ToList();

            foreach (var g in payroll.GroupBy(p => new { p.Month.Year, p.Month.Month }))
            {
                var amount = g.Sum(p => p.AmountBase);
                var month = monthlySummary.FirstOrDefault(m => m.Year == g.Key.Year && m.Month == g.Key.Month);
                if (month is null)
                {
                    month = new MonthlyDocumentSummary { Year = g.Key.Year, Month = g.Key.Month };
                    monthlySummary.Add(month);
                }
                month.Expense += amount;
                month.NetPosition -= amount;
                month.PayrollExpense += amount;
            }
            monthlySummary = monthlySummary.OrderBy(m => m.Year).ThenBy(m => m.Month).ToList();

            // ─── Supplier ────────────────────────────────────────────────────────
            var supplierSummary = documents
                .Where(d => d.SupplierId.HasValue)
                .GroupBy(d => d.SupplierId!.Value)
                .Select(g => new SupplierDocumentSummary
                {
                    SupplierId = g.Key,
                    SupplierName = g.First().SupplierName ?? string.Empty,
                    TotalValue = g.Sum(d => d.TotalAmountBase),
                    TotalPaid = g.Sum(d => d.PaidAmountBase),
                    TotalRemain = g.Sum(d => d.RemainingBase),
                    Count = g.Count(),
                })
                .OrderBy(s => s.SupplierName)
                .ToList();

            // ─── Vessel ──────────────────────────────────────────────────────────
            var vesselSummary = documents
                .Where(d => d.VesselId.HasValue)
                .GroupBy(d => d.VesselId!.Value)
                .Select(g => new VesselDocumentSummary
                {
                    VesselId = g.Key,
                    VesselName = g.First().VesselName ?? string.Empty,
                    TotalValue = g.Sum(d => d.TotalAmountBase),
                    TotalPaid = g.Sum(d => d.PaidAmountBase),
                    TotalRemain = g.Sum(d => d.RemainingBase),
                    Revenue = g.Where(d => d.Side == FinancialSide.Revenue).Sum(d => d.TotalAmountBase),
                    Expense = g.Where(d => d.Side == FinancialSide.Expense).Sum(d => d.TotalAmountBase),
                    NetPosition = g.Where(d => d.Side == FinancialSide.Revenue).Sum(d => d.TotalAmountBase)
                                - g.Where(d => d.Side == FinancialSide.Expense).Sum(d => d.TotalAmountBase),
                    Count = g.Count(),
                })
                .OrderBy(v => v.VesselName)
                .ToList();



            foreach (var g in payroll.GroupBy(p => p.VesselId))
            {
                var amount = g.Sum(p => p.AmountBase);
                var vessel = vesselSummary.FirstOrDefault(v => v.VesselId == g.Key);
                if (vessel is null)
                {
                    vessel = new VesselDocumentSummary { VesselId = g.Key, VesselName = g.First().VesselName ?? string.Empty };
                    vesselSummary.Add(vessel);
                }
                vessel.Expense += amount;
                vessel.NetPosition -= amount;
                vessel.PayrollExpense += amount;
            }
            vesselSummary = vesselSummary.OrderBy(v => v.VesselName).ToList();

            // ─── Voyage ──────────────────────────────────────────────────────────
            var voyageSummary = documents
                .Where(d => d.VoyageId.HasValue)
                .GroupBy(d => d.VoyageId!.Value)
                .Select(g => new VoyageDocumentSummary
                {
                    VoyageId = g.Key,
                    VoyageNumber = g.First().VoyageNumber ?? string.Empty,
                    VoyageSummary = g.First().VoyageSummary ?? string.Empty,
                    VesselName = g.First().VesselName ?? string.Empty,
                    TotalValue = g.Sum(d => d.TotalAmountBase),
                    TotalPaid = g.Sum(d => d.PaidAmountBase),
                    TotalRemain = g.Sum(d => d.RemainingBase),
                    Revenue = g.Where(d => d.Side == FinancialSide.Revenue).Sum(d => d.TotalAmountBase),
                    Expense = g.Where(d => d.Side == FinancialSide.Expense).Sum(d => d.TotalAmountBase),
                    NetPosition = g.Where(d => d.Side == FinancialSide.Revenue).Sum(d => d.TotalAmountBase)
                                - g.Where(d => d.Side == FinancialSide.Expense).Sum(d => d.TotalAmountBase),
                    Count = g.Count(),
                })
                .OrderBy(v => v.VoyageNumber)
                .ToList();

            // ─── Financial side ──────────────────────────────────────────────────
            var sideSummaries = documents
                .GroupBy(d => d.Side)
                .Select(g => new FinancelSideDocumentSummary
                {
                    Side = g.Key.ToString(),
                    Count = g.Count(),
                    TotalValue = g.Sum(d => d.TotalAmountBase),
                    TotalPaid = g.Sum(d => d.PaidAmountBase),
                    TotalRemain = g.Sum(d => d.RemainingBase),
                })
                .ToList();

            var revenue = sideSummaries.Where(x => x.Side == FinancialSide.Revenue.ToString()).ToList();
            var expense = sideSummaries.Where(x => x.Side == FinancialSide.Expense.ToString()).ToList();
            var none = sideSummaries.Where(x => x.Side == FinancialSide.None.ToString()).ToList();

            // ─── Net Position ────────────────────────────────────────────────────
            var netPosition = revenue.Sum(x => x.TotalValue) - expense.Sum(x => x.TotalValue) - payrollExpenseBase;

            return new DocumentReport
            {
                Documents = documents,
                TotalValue = totalValueBase,
                TotalPaid = totalPaidBase,
                TotalRemaining = totalRemainingBase,
                TotalOriginalValue = totalOriginalValueBase,
                TotalAdjustments = totalAdjustmentsBase,
                Adjustments = adjustments,
                Count = documents.Count,
                MonthlySummary = monthlySummary,
                SupplierSummary = supplierSummary,
                VesselSummary = vesselSummary,
                RevenueSideSummary = revenue,
                ExpenseSideSummary = expense,
                VoyageSummary = voyageSummary,
                NoneSideSummary = none,
                NetPosition = netPosition,
                PayrollExpense = payrollExpenseBase,
                BaseCurrencyCode = await GetBaseCurrencyCode(ct),
            };
        }


        // ══ Office payroll for the reports ════════════════════════════════════════
        private sealed record PayrollLine(DateOnly Month, int VesselId, string? VesselName, decimal AmountBase);

        // Approved payrolls of office-paid contracts, in base currency. Master-paid contracts stay out:
        // their wages are paid on board (MGA) and booked as Crew Salaries documents; their payroll is for
        // checking only. Filters a payroll can't satisfy (supplier, buyer, type, voyage, payment or due
        // status, a non-expense side) return nothing. Dates apply to the payroll month.
        private async Task<List<PayrollLine>> GetOfficePayrollAsync(
            DocumentFilterOptions options, decimal baseRate, CancellationToken ct)
        {
            if (options.SupplierIds.Count > 0 || options.BuyerIds.Count > 0 || options.DocTypeIds.Count > 0 ||
                options.VoyageIds.Count > 0 || options.PaymentStatus.HasValue || options.DueStatus.HasValue ||
                (options.Side.HasValue && options.Side != FinancialSide.Expense))
                return [];

            var query = _payrollRepo.Query()
                .AsNoTracking()
                .Where(p => p.IsActive &&
                            p.Contract.WagesPaidBy == WagesPaidBy.Office &&
                            (p.Status == PayrollStatus.Approved ||
                             p.Status == PayrollStatus.PartiallyPaid ||
                             p.Status == PayrollStatus.FullyPaid));

            if (options.VesselIds.Count > 0)
                query = query.Where(p => options.VesselIds.Contains(p.Contract.VesselID));

            if (options.FromDate.HasValue || options.ToDate.HasValue)
            {
                if (options.FromDate.HasValue)
                    query = query.Where(p => p.PayrollMonth >= options.FromDate.Value);
                if (options.ToDate.HasValue)
                    query = query.Where(p => p.PayrollMonth <= options.ToDate.Value);
            }
            else if (options.LastDays.HasValue)
            {
                var threshold = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-options.LastDays.Value));
                query = query.Where(p => p.PayrollMonth >= threshold);
            }
            else
            {
                if (options.Year.HasValue)
                    query = query.Where(p => p.PayrollMonth.Year == options.Year.Value);
                if (options.Month.HasValue)
                    query = query.Where(p => p.PayrollMonth.Month == options.Month.Value);
            }

            return await query
                .Select(p => new PayrollLine(
                    p.PayrollMonth,
                    p.Contract.VesselID,
                    p.Contract.Vessel.VesselName,
                    p.GrossAmount * p.Currency.ExchangeRate / baseRate))
                .ToListAsync(ct);
        }

        // ══ Assets ════════════════════════════════════════════════════════════════
        // Asset documents only (AssetPurchase / AssetSale), newest first, one page at a time.
        // Same filters as the documents report; Side narrows to purchases or sales only.
        public async Task<PagedResponse<DocumentResponse>> GetFilteredAssetsAsync(
            DocumentFilterOptions options, PagedRequest request, CancellationToken ct = default)
        {
            var query = _repo.Query()
                .AsNoTracking()
                .Where(x => x.IsActive)
                .Where(x => x.Side == FinancialSide.AssetPurchase || x.Side == FinancialSide.AssetSale);

            if (options.Side is FinancialSide.AssetPurchase or FinancialSide.AssetSale)
                query = query.Where(x => x.Side == options.Side.Value);

            query = query
                .WhereSupplierIn(options.SupplierIds)
                .WhereBuyerIn(options.BuyerIds)
                .WhereDocTypeIn(options.DocTypeIds)
                .WhereVesselIn(options.VesselIds)
                .WhereVoyageIn(options.VoyageIds)
                .WherePaymentStatus(options.PaymentStatus);

            // Same date rules as the documents report: a range wins, then LastDays, then Year/Month.
            if (options.FromDate.HasValue || options.ToDate.HasValue)
            {
                if (options.FromDate.HasValue)
                    query = query.Where(x => x.DocDate >= options.FromDate.Value);

                if (options.ToDate.HasValue)
                    query = query.Where(x => x.DocDate <= options.ToDate.Value);
            }
            else if (options.LastDays.HasValue)
            {
                var since = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-options.LastDays.Value));
                query = query.Where(x => x.DocDate >= since);
            }
            else
            {
                if (options.Year.HasValue)
                    query = query.Where(x => x.DocDate.Year == options.Year.Value);

                if (options.Month.HasValue)
                    query = query.Where(x => x.DocDate.Month == options.Month.Value);
            }

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var term = request.SearchTerm.Trim();
                query = query.Where(x => x.DocNumber.Contains(term) || (x.Reference != null && x.Reference.Contains(term)));
            }

            var totalCount = await query.CountAsync(ct);

            var items = await query
                .OrderByDescending(x => x.DocDate)
                .ThenByDescending(x => x.Id)
                .Skip((request.Page - 1) * request.PageSize)
                .Take(request.PageSize)
                .Select(ToResponse())
                .ToListAsync(ct);

            await ApplyBaseRateAsync(items, ct);

            return new PagedResponse<DocumentResponse>
            {
                Items = items,
                TotalCount = totalCount,
                Page = request.Page,
                PageSize = request.PageSize,
                TotalPages = (int)Math.Ceiling(totalCount / (double)request.PageSize)
            };
        }

        // ══ Document groups ═══════════════════════════════════════════════════════
        // A child has no group of its own: it follows its top-level document.
        // Linking under a parent is allowed when the document is in no group, or when the parent's
        // tree is in the same group. Otherwise the user moves one of them first — nothing moves silently.
        private async Task EnsureCanLinkAsync(Document document, int parentDocumentId, CancellationToken ct)
        {
            var parentRoot = await _repo.Query().FindRootAsync(parentDocumentId, ct, forbiddenId: document.Id);
            var ownGroupId = await GroupOfAsync(document, ct);

            if (ownGroupId is null || ownGroupId == parentRoot.GroupId)
                return;

            var ownName = await GroupNameAsync(ownGroupId.Value, ct);

            throw new InvalidOperationException(parentRoot.GroupId is int parentGroupId
                ? $"This document is in group '{ownName}' and the parent is in group '{await GroupNameAsync(parentGroupId, ct)}'. " +
                  "Remove the document from its group first, or move the parent to the same group."
                : $"This document is in group '{ownName}' and the parent is not. " +
                  "Remove the document from the group first, or add the parent to the same group.");
        }

        // The group a document is in: its own when it's top-level, its root's when it's a child.
        private async Task<int?> GroupOfAsync(Document document, CancellationToken ct)
            => document.ParentDocumentId is int parentId
                ? (await _repo.Query().FindRootAsync(parentId, ct)).GroupId
                : document.DocumentGroupId;

        private async Task<string?> GroupNameAsync(int groupId, CancellationToken ct)
            => await _repo.Query()
                .Where(x => x.DocumentGroupId == groupId)
                .Select(x => x.DocumentGroup!.Name)
                .FirstOrDefaultAsync(ct);


        // Lists, searches and reports show operating documents only; assets (vessel purchase/sale)
        // and distributions to shareholders are kept out.
        private IQueryable<Document> Operating() =>
            _repo.Query().Where(x => x.Side != FinancialSide.AssetPurchase && x.Side != FinancialSide.AssetSale
                                     && !FinancialSideRules.Distribution.Contains(x.Side));

        // Its figures belong to the distribution: only payments and offsets are entered on the document itself.
        private static void EnsureNotFromDistribution(FinancialSide side)
        {
            if (FinancialSideRules.IsDistribution(side))
                throw new InvalidOperationException(
                    "Documents between a company and its shareholders are made and removed only from the Distributions page.");
        }

        // ══ Private — data access helpers ═════════════════════════════════════════

        private async Task<Document> GetOrThrowAsync(int id, CancellationToken ct)
            => await _repo.GetByIdAsync(id, ct)
               ?? throw new KeyNotFoundException($"Document {id} not found.");

        private async Task<Document> GetWithItemsOrThrowAsync(int id, CancellationToken ct)
            => await _repo.Query()
                   .Include(x => x.Items)
                   .FirstOrDefaultAsync(x => x.Id == id, ct)
               ?? throw new KeyNotFoundException($"Document {id} not found.");

        private async Task<Document> GetWithPaymentsOrThrowAsync(int id, CancellationToken ct)
            => await _repo.Query()
                   .Include(x => x.Payments)
                   .FirstOrDefaultAsync(x => x.Id == id, ct)
               ?? throw new KeyNotFoundException($"Document {id} not found.");

        /// <summary>
        /// يجلب الـ aggregate مع Payments و Adjustments معاً — مطلوبان معاً
        /// لأن guards التسوية في الدومين تقارن NetAmount مع TotalPaid.
        /// </summary>
        private async Task<Document> GetWithAdjustmentsOrThrowAsync(
            Expression<Func<Document, bool>> predicate,
            string notFoundMessage,
            CancellationToken ct)
            => await _repo.Query()
                   .Include(d => d.Payments)
                   .Include(d => d.Adjustments)
                   .FirstOrDefaultAsync(predicate, ct)
               ?? throw new KeyNotFoundException(notFoundMessage);

        private async Task EnsureUniqueDocNumberAsync(
            string docNumber, int? excludeId, CancellationToken ct)
        {
            var conflict = await _repo.Query()
                .AnyAsync(x => x.DocNumber == docNumber &&
                               (excludeId == null || x.Id != excludeId), ct);

            if (conflict)
                throw new InvalidOperationException(
                    $"Document number '{docNumber}' already exists.");
        }

        private async Task BuildSearchVectorAsync(Document document, CancellationToken ct)
        {
            // query واحدة تجلب كل المرتبطات دفعة واحدة
            var data = await _repo.Query()
                .AsNoTracking()
                .Where(x => x.Id == document.Id)
                .Select(x => new
                {
                    SupplierName = x.Supplier != null ? x.Supplier.CompanyName : null,
                    BuyerName = x.Buyer != null ? x.Buyer.CompanyName : null,
                    VesselName = x.Vessel != null ? x.Vessel.VesselName : null,
                    CurrencyCode = x.Currency.CurrencyCode,
                    DocTypeName = x.DocType != null ? x.DocType.Name : null,
                    Port = x.Port != null ? x.Port.PortName : null,
                    Reference = x.Reference,
                    Side = x.Side.ToString(),
                    docDue = x.DocDue.ToString()
                })
                .FirstOrDefaultAsync(ct);

            if (data is null) return;

            document.RebuildSearchVector(
                supplierName: data.SupplierName,
                buyerName: data.BuyerName,
                vesselName: data.VesselName,
                currencyCode: data.CurrencyCode,
                totalAmount: document.TotalAmount.ToString("F2"),
                port: data.Port,
                reference: data.Reference,
                docType: data.DocTypeName,
                side: data.Side,
                dueDate: data.docDue);
        }

        // ══ Private — base currency ═══════════════════════════════════════════════

        private async Task<string> GetBaseCurrencyCode(CancellationToken ct = default)
        {
            return await _currencyRepo.Query()
                .AsNoTracking()
                .Where(b => b.IsBaseCurrency == true)
                .Select(bc => bc.CurrencyCode)
                .FirstOrDefaultAsync(ct) ?? "";
        }

        private async Task<CurrencyResponse> GetBaseCurrencyExchangeRate(CancellationToken ct = default)
        {
            var result = await _currencyRepo.Query()
                .AsNoTracking()
                .Where(c => c.IsBaseCurrency == true)
                .Select(r => new CurrencyResponse
                {
                    Code = r.CurrencyCode,
                    ExchangeRate = r.ExchangeRate,
                })
                .FirstOrDefaultAsync(ct);

            if (result == null)
                throw new InvalidOperationException("there is not Base Currency was set");

            return result;
        }

        private async Task ApplyBaseRateAsync(
            DocumentResponse document, CancellationToken ct = default)
        {
            var baseC = await GetBaseCurrencyExchangeRate(ct);

            document.TotalAmountBase /= baseC.ExchangeRate;
            document.NetAmountBase /= baseC.ExchangeRate;
            document.PaidAmountBase /= baseC.ExchangeRate;
            document.RemainingBase /= baseC.ExchangeRate;
            document.CurrencyNameBase = baseC.Name;
            document.CurrencyCodeBase = baseC.Code;
        }

        private async Task ApplyBaseRateAsync(
            IEnumerable<DocumentResponse> documents, CancellationToken ct = default)
        {
            var baseC = await GetBaseCurrencyExchangeRate(ct);

            foreach (var document in documents)
            {
                document.TotalAmountBase /= baseC.ExchangeRate;
                document.NetAmountBase /= baseC.ExchangeRate;
                document.PaidAmountBase /= baseC.ExchangeRate;
                document.RemainingBase /= baseC.ExchangeRate;
                document.CurrencyNameBase = baseC.Name;
                document.CurrencyCodeBase = baseC.Code;
            }
        }

        private async Task ApplyBaseRateAsync(
            IEnumerable<PriceHistoryResponse> priceHistories, CancellationToken ct = default)
        {
            var baseC = await GetBaseCurrencyExchangeRate(ct);

            foreach (var p in priceHistories)
            {
                p.UnitPriceInBaseCurrency /= baseC.ExchangeRate;
                p.CurrencyCodeBase = baseC.Code;
            }
        }

        /// <summary>
        /// تطبيق base currency على flat list قبل بناء الشجرة.
        /// لا نحتاجها على DocumentTreeResponse حالياً لكن نتركها للتوسع.
        /// </summary>
        private async Task ApplyBaseRateToTreeAsync(
            IReadOnlyList<DocumentResponse> docs, CancellationToken ct)
        {
            if (!docs.Any()) return;

            // نجلب الـ base rate مرة واحدة فقط
            var baseC = await GetBaseCurrencyExchangeRate(ct);
            _ = baseC; // مستخدمة للتوسع لاحقاً إذا أضفت TotalAmountBase للـ TreeResponse
        }

        // ══ Private — tree helpers ════════════════════════════════════════════════

        /// <summary>
        /// يبني الشجرة هرمياً بشكل recursive.
        /// يأخذ كل المستندات flat ويرتبها كـ parent → children.
        /// </summary>
        private static List<DocumentResponse> BuildTree(IReadOnlyList<DocumentResponse> allDocs)
        {
            var ids = allDocs.Select(d => d.Id).ToHashSet();

            var lookup = allDocs.ToLookup(x =>
                x.ParentDocumentId.HasValue && ids.Contains(x.ParentDocumentId.Value)
                    ? x.ParentDocumentId
                    : null);

            return BuildTreeInternal(lookup, parentId: null, depth: 0);
        }


        private async Task<List<DocumentResponse>> IncludeDescendantsAsync(IReadOnlyList<DocumentResponse> docs, CancellationToken ct)
        {
            var all = docs.ToList();
            var knownIds = all.Select(d => d.Id).ToHashSet();
            var frontier = knownIds.ToList();

            while (frontier.Count > 0)
            {
                var children = await _repo.Query()
                    .AsNoTracking()
                    .Where(x => x.IsActive
                                && x.ParentDocumentId != null
                                && frontier.Contains(x.ParentDocumentId.Value))
                    .Select(ToResponse())
                    .ToListAsync(ct);

                children = children.Where(c => !knownIds.Contains(c.Id)).ToList();
                if (children.Count == 0) break;

                await ApplyBaseRateAsync(children, ct);

                all.AddRange(children);
                frontier = children.Select(c => c.Id).ToList();
                foreach (var id in frontier) knownIds.Add(id);
            }

            return all;
        }

        private static List<DocumentResponse> BuildTreeInternal(
            ILookup<int?, DocumentResponse> lookup, int? parentId, int depth)
        {
            var children = lookup[parentId].ToList();

            foreach (var child in children)
            {
                child.Depth = depth;
                child.Children = BuildTreeInternal(lookup, child.Id, depth + 1);
            }

            return children;
        }

        /// <summary>
        /// يصعد من أي document للجذر عبر ParentDocumentId.
        /// يعيد Id الجذر (الذي ParentDocumentId == null).
        /// </summary>
        private static int? FindRootId(
            IReadOnlyList<DocumentResponse> allDocs, int documentId)
        {
            var lookup = allDocs.ToDictionary(d => d.Id);

            if (!lookup.TryGetValue(documentId, out var current))
                return null;

            // نصعد حتى نصل للجذر
            while (current.ParentDocumentId.HasValue &&
                   lookup.TryGetValue(current.ParentDocumentId.Value, out var parent))
            {
                current = parent;
            }

            return current.Id;
        }

        // ══ Private — projections ═════════════════════════════════════════════════

        private static AdjustmentResponse ToAdjustmentResponse(
            int documentId, DocumentAdjustment adjustment)
            => new()
            {
                Id = adjustment.Id,
                DocumentId = documentId,
                Amount = adjustment.Amount,
                AdjustmentDate = adjustment.AdjustmentDate,
                Reason = adjustment.Reason,
            };

        private static Expression<Func<Document, DocumentResponse>> ToResponse()
        {
            return x => new DocumentResponse
            {
                Id = x.Id,
                DocNumber = x.DocNumber,
                DocTypeId = x.DocTypeId,
                DocTypeName = x.DocType.Name,
                DocDate = x.DocDate,
                DocDue = x.DocDue,
                Side = x.Side,

                SupplierId = x.SupplierId,
                SupplierName = x.Supplier!.CompanyName,
                BuyerId = x.BuyerId,
                BuyerName = x.Buyer!.CompanyName,
                VesselId = x.VesselId,
                VesselName = x.Vessel != null ? x.Vessel.VesselName : null,
                PortId = x.PortId,
                PortName = x.Port != null ? x.Port.PortName : null,
                VoyageId = x.VoyageId,
                VoyageNumber = x.Voyage != null ? x.Voyage.VoyageNumber : null,
                CurrencyId = x.CurrencyId,
                CurrencyCode = x.Currency.CurrencyCode,

                TotalAmount = x.TotalAmount,
                AdjustmentsTotal = x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m,
                NetAmount = x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m),
                TotalPaid = x.Payments.Sum(p => p.PaidAmount),
                RemainingBalance = x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m)
                                 - x.Payments.Sum(p => p.PaidAmount),
                IsFullyPaid = x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m)
                              <= x.Payments.Sum(p => p.PaidAmount),

                Reference = x.Reference,
                ParentDocumentId = x.ParentDocumentId,
                IsActive = x.IsActive,

                TotalAmountBase = x.TotalAmount * x.Currency.ExchangeRate,

                NetAmountBase = (x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m))
                                * x.Currency.ExchangeRate,

                PaidAmountBase = x.Payments.Sum(p => p.PaidAmount) * x.Currency.ExchangeRate,

                RemainingBase = (x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m)
                                 - x.Payments.Sum(p => p.PaidAmount)) * x.Currency.ExchangeRate,
            };
        }

        private static Expression<Func<Document, DocumentResponse>> ToResponseWithItems()
        {
            return x => new DocumentResponse
            {
                Id = x.Id,
                DocNumber = x.DocNumber,
                DocTypeId = x.DocTypeId,
                DocTypeName = x.DocType.Name,
                DocDate = x.DocDate,
                DocDue = x.DocDue,
                Side = x.Side,

                SupplierId = x.SupplierId,
                SupplierName = x.Supplier!.CompanyName,
                BuyerId = x.BuyerId,
                BuyerName = x.Buyer!.CompanyName,
                VesselId = x.VesselId,
                VesselName = x.Vessel != null ? x.Vessel.VesselName : null,
                PortId = x.PortId,
                PortName = x.Port != null ? x.Port.PortName : null,
                VoyageId = x.VoyageId,
                VoyageNumber = x.Voyage != null ? x.Voyage.VoyageNumber : null,
                CurrencyId = x.CurrencyId,
                CurrencyCode = x.Currency.CurrencyCode,

                TotalAmount = x.TotalAmount,
                AdjustmentsTotal = x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m,
                NetAmount = x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m),
                TotalPaid = x.Payments.Sum(p => p.PaidAmount),
                RemainingBalance = x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m)
                                 - x.Payments.Sum(p => p.PaidAmount),
                IsFullyPaid = x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m)
                              <= x.Payments.Sum(p => p.PaidAmount),

                Reference = x.Reference,
                ParentDocumentId = x.ParentDocumentId,
                IsActive = x.IsActive,

                Items = x.Items.Select(i => new DocumentItemResponse
                {
                    Id = i.Id,
                    ProductName = i.ProductName,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    LineTotal = i.LineTotal,
                    Unit = i.Unit,
                }).ToList(),

                // ملاحظة: مقارنة البنود تتم مع السعر الأصلي — البنود لا تشمل التسويات
                TotalItemsAmount = x.Items.Sum(i => i.LineTotal),
                Is_TotalAmount_Equal_TotalItemsAmount = x.TotalAmount == x.Items.Sum(i => i.LineTotal),
                TotalAmount_Minus_TotalItemsAmount = x.TotalAmount - x.Items.Sum(i => i.LineTotal),

                TotalAmountBase = x.TotalAmount * x.Currency.ExchangeRate,

                NetAmountBase = (x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m))
                                * x.Currency.ExchangeRate,

                PaidAmountBase = x.Payments.Sum(p => p.PaidAmount) * x.Currency.ExchangeRate,

                RemainingBase = (x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m)
                                 - x.Payments.Sum(p => p.PaidAmount)) * x.Currency.ExchangeRate,
            };
        }

        private static Expression<Func<Document, DocumentResponse>> ToResponseWithPayments()
        {
            return x => new DocumentResponse
            {
                Id = x.Id,
                DocNumber = x.DocNumber,
                DocTypeId = x.DocTypeId,
                DocTypeName = x.DocType.Name,
                DocDate = x.DocDate,
                DocDue = x.DocDue,
                Side = x.Side,

                SupplierId = x.SupplierId,
                SupplierName = x.Supplier!.CompanyName,
                BuyerId = x.BuyerId,
                BuyerName = x.Buyer!.CompanyName,
                VesselId = x.VesselId,
                VesselName = x.Vessel != null ? x.Vessel.VesselName : null,
                PortId = x.PortId,
                PortName = x.Port != null ? x.Port.PortName : null,
                VoyageId = x.VoyageId,
                CurrencyId = x.CurrencyId,
                CurrencyCode = x.Currency.CurrencyCode,

                TotalAmount = x.TotalAmount,
                AdjustmentsTotal = x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m,
                NetAmount = x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m),
                TotalPaid = x.Payments.Sum(p => p.PaidAmount),
                RemainingBalance = x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m)
                                 - x.Payments.Sum(p => p.PaidAmount),
                IsFullyPaid = x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m)
                              <= x.Payments.Sum(p => p.PaidAmount),

                Reference = x.Reference,
                ParentDocumentId = x.ParentDocumentId,
                IsActive = x.IsActive,

                Payments = x.Payments.Select(p => new PaymentResponse
                {
                    Id = p.Id,
                    SwiftTransferId = p.SwiftTransferId,
                    IsActive = p.IsActive,
                    DocumentId = p.DocumentId,
                    PaidAmount = p.PaidAmount,
                    SwiftAmount = p.SwiftAmount,
                    PaymentMethod = p.PaymentMethod,
                    PaymentDate = p.PaymentDate,
                    Discreption = p.Discreption,
                    SwiftTransfer = p.SwiftTransferId == null ? null : new SwiftTransferResponse
                    {
                        Id = p.SwiftTransferId ?? 0,
                        SwiftReference = p.SwiftTransfer!.SwiftReference,
                        PaymentReference = p.SwiftTransfer.PaymentReference,
                        Amount = p.SwiftTransfer.Amount,
                        AllocatedAmount = p.SwiftTransfer.AllocatedAmount,
                        UnallocatedAmount = p.SwiftTransfer.UnallocatedAmount,
                        IsFullyAllocated = p.SwiftTransfer.IsFullyAllocated,
                        CurrencyId = p.SwiftTransfer.CurrencyId,
                        CurrencyCode = p.SwiftTransfer.Currency.CurrencyCode,
                        SenderBankId = p.SwiftTransfer.SenderBankId,
                        SenderCompanyId = p.SwiftTransfer.SenderCompanyId,
                        SenderCompanyName = p.SwiftTransfer.SenderCompany!.CompanyName,
                        ReceiverBankId = p.SwiftTransfer.ReceiverBankId,
                        ReceiverCompanyId = p.SwiftTransfer.ReceiverCompanyId,
                        ReceiverCompanyName = p.SwiftTransfer.ReceiverCompany!.CompanyName,
                        TransactionDate = p.SwiftTransfer.TransactionDate,
                        IsActive = p.SwiftTransfer.IsActive,
                    },
                }).ToList(),

                Adjustments = x.Adjustments.Select(a => new AdjustmentResponse
                {
                    Id = a.Id,
                    DocumentId = a.DocumentId,
                    Amount = a.Amount,
                    AdjustmentDate = a.AdjustmentDate,
                    Reason = a.Reason,
                }).ToList(),

                TotalAmountBase = x.TotalAmount * x.Currency.ExchangeRate,

                NetAmountBase = (x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m))
                                * x.Currency.ExchangeRate,

                PaidAmountBase = x.Payments.Sum(p => p.PaidAmount) * x.Currency.ExchangeRate,

                RemainingBase = (x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m)
                                 - x.Payments.Sum(p => p.PaidAmount)) * x.Currency.ExchangeRate,
            };
        }

        private static Expression<Func<Document, DocumentResponse>> ToResponseFully()
        {
            return x => new DocumentResponse
            {
                Id = x.Id,
                DocNumber = x.DocNumber,
                DocTypeId = x.DocTypeId,
                DocTypeName = x.DocType.Name,
                DocDate = x.DocDate,
                DocDue = x.DocDue,
                Side = x.Side,

                SupplierId = x.SupplierId,
                SupplierName = x.Supplier!.CompanyName,
                BuyerId = x.BuyerId,
                BuyerName = x.Buyer!.CompanyName,
                VesselId = x.VesselId,
                VesselName = x.Vessel != null ? x.Vessel.VesselName : null,
                PortId = x.PortId,
                PortName = x.Port != null ? x.Port.PortName : null,
                VoyageId = x.VoyageId,
                CurrencyId = x.CurrencyId,
                CurrencyCode = x.Currency.CurrencyCode,

                TotalAmount = x.TotalAmount,
                AdjustmentsTotal = x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m,
                NetAmount = x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m),
                TotalPaid = x.Payments.Sum(p => p.PaidAmount),
                RemainingBalance = x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m)
                                 - x.Payments.Sum(p => p.PaidAmount),
                IsFullyPaid = x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m)
                              <= x.Payments.Sum(p => p.PaidAmount),

                Reference = x.Reference,
                ParentDocumentId = x.ParentDocumentId,
                IsActive = x.IsActive,

                Payments = x.Payments.Select(p => new PaymentResponse
                {
                    Id = p.Id,
                    IsActive = p.IsActive,
                    PaymentMethod = p.PaymentMethod,
                    SwiftTransferId = p.SwiftTransferId,
                    DocumentId = p.DocumentId,
                    Discreption = p.Discreption,
                    PaidAmount = p.PaidAmount,
                    SwiftAmount = p.SwiftAmount,
                    PaymentDate = p.PaymentDate,
                    SwiftTransfer = p.SwiftTransferId == null ? null : new SwiftTransferResponse
                    {
                        Id = p.SwiftTransferId ?? 0,
                        SwiftReference = p.SwiftTransfer!.SwiftReference,
                        PaymentReference = p.SwiftTransfer.PaymentReference,
                        Amount = p.SwiftTransfer.Amount,
                        AllocatedAmount = p.SwiftTransfer.AllocatedAmount,
                        UnallocatedAmount = p.SwiftTransfer.UnallocatedAmount,
                        IsFullyAllocated = p.SwiftTransfer.IsFullyAllocated,
                        CurrencyId = p.SwiftTransfer.CurrencyId,
                        CurrencyCode = p.SwiftTransfer.Currency.CurrencyCode,
                        SenderBankId = p.SwiftTransfer.SenderBankId,
                        SenderBankName = p.SwiftTransfer.SenderBank != null ? p.SwiftTransfer.SenderBank.Name : null,
                        SenderCompanyId = p.SwiftTransfer.SenderCompanyId,
                        SenderCompanyName = p.SwiftTransfer.SenderCompany!.CompanyName,
                        ReceiverBankId = p.SwiftTransfer.ReceiverBankId,
                        ReceiverBankName = p.SwiftTransfer.ReceiverBank != null ? p.SwiftTransfer.ReceiverBank.Name : null,
                        ReceiverCompanyId = p.SwiftTransfer.ReceiverCompanyId,
                        ReceiverCompanyName = p.SwiftTransfer.ReceiverCompany!.CompanyName,
                        TransactionDate = p.SwiftTransfer.TransactionDate,
                        IsActive = p.SwiftTransfer.IsActive,
                    },
                }).ToList(),

                Items = x.Items.Select(i => new DocumentItemResponse
                {
                    Id = i.Id,
                    ProductName = i.ProductName,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    LineTotal = i.LineTotal,
                    Unit = i.Unit,
                }).ToList(),

                Adjustments = x.Adjustments.Select(a => new AdjustmentResponse
                {
                    Id = a.Id,
                    DocumentId = a.DocumentId,
                    Amount = a.Amount,
                    AdjustmentDate = a.AdjustmentDate,
                    Reason = a.Reason,
                }).ToList(),

                // ملاحظة: مقارنة البنود تتم مع السعر الأصلي — البنود لا تشمل التسويات
                TotalItemsAmount = x.Items.Sum(i => i.LineTotal),
                Is_TotalAmount_Equal_TotalItemsAmount = x.TotalAmount == x.Items.Sum(i => i.LineTotal),
                TotalAmount_Minus_TotalItemsAmount = x.TotalAmount - x.Items.Sum(i => i.LineTotal),

                TotalAmountBase = x.TotalAmount * x.Currency.ExchangeRate,

                NetAmountBase = (x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m))
                                * x.Currency.ExchangeRate,

                PaidAmountBase = x.Payments.Sum(p => p.PaidAmount) * x.Currency.ExchangeRate,

                RemainingBase = (x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m)
                                 - x.Payments.Sum(p => p.PaidAmount)) * x.Currency.ExchangeRate,
            };
        }
    }
}