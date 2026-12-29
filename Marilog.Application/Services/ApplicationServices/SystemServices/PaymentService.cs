using Marilog.Application.Extensions;
using Marilog.Contracts.DTOs.Reports.PaymentReports;
using Marilog.Contracts.DTOs.Requests.DocumentDTOs;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Marilog.Domain.Entities.SystemEntities;
using Marilog.Domain.Interfaces.Repositories;
using Marilog.Kernel.Enums;
using Marilog.Kernel.Rules;
using Microsoft.EntityFrameworkCore;

namespace Marilog.Application.Services.ApplicationServices.SystemServices
{
    public class PaymentService : IPaymentService
    {

        private readonly IRepository<Document> _repo;
        private readonly IRepository<SwiftTransfer> _swiftRepo;
        private readonly IRepository<Currency> _currencyRepo;
        private readonly IRepository<CrewPayroll> _payrollRepo;
        public PaymentService(IRepository<Document> documentRepo, IRepository<SwiftTransfer> swiftRepo,
            IRepository<Currency> currencyRepo, IRepository<CrewPayroll> payrollRepo)
        {
            _repo = documentRepo;
            _swiftRepo = swiftRepo;
            _currencyRepo = currencyRepo;
            _payrollRepo = payrollRepo;
        }
        public async Task<PaymentResponse> AddPaymentAsync(int documentId, AddPaymentRequest create, CancellationToken ct = default)
        {
            var document = await _repo.Query()
                .Include(p => p.Payments)
                .Include(a => a.Adjustments)
                .FirstOrDefaultAsync(x => x.Id == documentId, ct)
                ?? throw new KeyNotFoundException($"Document {documentId} not found.");


            if (create.Method == PaymentMethod.Offset)
                throw new InvalidOperationException("Offsets are recorded with the Offset action, not as a payment.");

            decimal? swiftAmount = null;

            if (create.SwiftTransferId.HasValue)
            {
                var swift = await _swiftRepo.Query()
                    .Where(x =>
                        x.Id == create.SwiftTransferId &&
                        x.IsActive &&
                        (x.SenderCompanyId == document.BuyerId ||
                         x.ReceiverCompanyId == document.SupplierId))
                    .Select(x => new { x.CurrencyId, x.Amount, Allocated = x.Payments.Sum(p => p.SwiftAmount ?? 0m), x.Status })
                    .FirstOrDefaultAsync(ct);

                if (swift is null)
                    throw new KeyNotFoundException(
                        "SwiftTransfer not found or not allowed for this document.");

                if (swift.Status != SwiftTransferStatus.Received)
                    throw new InvalidOperationException(
                        "Cannot allocate a payment to a cancelled or unreceived SwiftTransfer.");

                swiftAmount = await ResolveSwiftAmountAsync(
                    document.CurrencyId, swift.CurrencyId, create.PaidAmount, create.SwiftAmount, ct);

                var availableAmount = swift.Amount - swift.Allocated;

                if (swiftAmount > availableAmount)
                    throw new InvalidOperationException(
                        $"Amount taken from the SwiftTransfer ({swiftAmount:N2}) exceeds its unallocated amount ({availableAmount:N2}).");
            }

            var payment = document.AddPayment(
                create.SwiftTransferId,
                create.Method,
                create.PaidAmount,
                create.PaymentDate,
                create.Discreption,
                swiftAmount: swiftAmount);

            _repo.Update(document);
            await _repo.SaveChangesAsync(ct);

            return new PaymentResponse
            {
                Id = payment.Id,
                DocumentId = payment.DocumentId,
                SwiftTransferId = payment.SwiftTransferId,
                PaidAmount = payment.PaidAmount,
                SwiftAmount = payment.SwiftAmount,
                PaymentDate = payment.PaymentDate,
                PaymentMethod = payment.PaymentMethod,
                Discreption = payment.Discreption,
            };
        }

        public async Task<PaymentResponse> UpdatePaymentAsync(int documentId, int paymentId, UpdatePaymentRequest update, CancellationToken ct = default)
        {
            var document = await _repo.Query()
                .Include(x => x.Payments)
                .Include(x => x.Adjustments)
                .FirstOrDefaultAsync(x => x.Id == documentId, ct)
                ?? throw new KeyNotFoundException($"Document {documentId} not found.");

            var existingPayment = document.Payments.FirstOrDefault(x => x.Id == paymentId)
                ?? throw new KeyNotFoundException($"Payment {paymentId} not found.");

            if (existingPayment.PaymentMethod == PaymentMethod.Offset || update.Method == PaymentMethod.Offset)
                throw new InvalidOperationException("An offset can't be edited — remove it and offset again.");

            decimal? swiftAmount = null;

            if (update.SwiftTransferId.HasValue)
            {
                var swift = await _swiftRepo.Query()
                    .Where(x => x.Id == update.SwiftTransferId &&
                            x.IsActive &&
                            (x.SenderCompanyId == document.BuyerId || x.ReceiverCompanyId == document.SupplierId))
                    .Select(x => new { x.CurrencyId, x.Amount, Allocated = x.Payments.Sum(p => p.SwiftAmount ?? 0m), x.Status })
                    .FirstOrDefaultAsync(ct);

                if (swift is null)
                    throw new KeyNotFoundException("SwiftTransfer not found or not allowed for this document.");

                if (swift.Status != SwiftTransferStatus.Received)
                    throw new InvalidOperationException(
                        "Cannot allocate a payment to a cancelled or unreceived SwiftTransfer.");

                swiftAmount = await ResolveSwiftAmountAsync(
                    document.CurrencyId, swift.CurrencyId, update.PaidAmount, update.SwiftAmount, ct);

                // إذا نفس الـ SwiftTransfer القديم، لازم نرجع المبلغ القديم قبل ما نقارن
                var alreadyAllocated = existingPayment.SwiftTransferId == update.SwiftTransferId
                    ? existingPayment.SwiftAmount ?? 0m
                    : 0m;

                var availableAmount = swift.Amount - swift.Allocated + alreadyAllocated;

                if (swiftAmount > availableAmount)
                    throw new InvalidOperationException(
                        $"Amount taken from the SwiftTransfer ({swiftAmount:N2}) exceeds its unallocated amount ({availableAmount:N2}).");
            }

            document.UpdatePayment(
                paymentId,
                update.Method,
                update.SwiftTransferId,
                update.PaidAmount,
                update.PaymentDate,
                update.Discreption,
                swiftAmount);

            _repo.Update(document);
            await _repo.SaveChangesAsync(ct);

            var payment = document.Payments.First(x => x.Id == paymentId);

            return new PaymentResponse
            {
                Id = payment.Id,
                DocumentId = payment.DocumentId,
                SwiftTransferId = payment.SwiftTransferId,
                PaidAmount = payment.PaidAmount,
                SwiftAmount = payment.SwiftAmount,
                PaymentDate = payment.PaymentDate,
                PaymentMethod = payment.PaymentMethod,
                Discreption = payment.Discreption,
            };
        }
        public async Task RemovePaymentAsync(int documentId, int paymentId, CancellationToken ct)
        {
            var document = await GetWithPaymentsOrThrowAsync(documentId, ct);
            var payment = document.Payments.FirstOrDefault(p => p.Id == paymentId)
                ?? throw new KeyNotFoundException($"Payment {paymentId} not found.");
            var offsetKey = payment.OffsetKey;

            document.RemovePayment(paymentId);
            _repo.Update(document);

            // An offset is two payments: removing one side removes the other with it.
            if (offsetKey is not null)
            {
                var other = await _repo.Query()
                    .Include(x => x.Payments)
                    .FirstOrDefaultAsync(x => x.Id != documentId && x.Payments.Any(p => p.OffsetKey == offsetKey), ct);

                if (other is not null)
                {
                    other.RemovePayment(other.Payments.First(p => p.OffsetKey == offsetKey).Id);
                    _repo.Update(other);
                }
            }

            await _repo.SaveChangesAsync(ct);
        }

        // ══ Offset (set-off) ══════════════════════════════════════════════════════
        // Two open documents between the same two companies in opposite directions settle each
        // other without money moving: each gets an Offset payment of the same amount, linked by
        // one key so they are always removed together. The statement shows both lines, net zero.
        public async Task OffsetAsync(int documentId, OffsetPaymentRequest request, CancellationToken ct = default)
        {
            if (request.OtherDocumentId == documentId)
                throw new InvalidOperationException("A document can't be offset against itself.");
            if (request.Amount <= 0)
                throw new ArgumentException("Offset amount must be positive.");

            var docs = await _repo.Query()
                .Include(x => x.Payments)
                .Include(x => x.Adjustments)
                .Where(x => x.Id == documentId || x.Id == request.OtherDocumentId)
                .ToListAsync(ct);

            var first = docs.FirstOrDefault(x => x.Id == documentId)
                ?? throw new KeyNotFoundException($"Document {documentId} not found.");
            var second = docs.FirstOrDefault(x => x.Id == request.OtherDocumentId)
                ?? throw new KeyNotFoundException($"Document {request.OtherDocumentId} not found.");

            if (!first.IsActive || !second.IsActive)
                throw new InvalidOperationException("Both documents must be active.");

            if (first.SupplierId is null || first.BuyerId is null ||
                first.SupplierId != second.BuyerId || first.BuyerId != second.SupplierId)
                throw new InvalidOperationException(
                    "The documents must be between the same two companies, in opposite directions.");

            if (first.CurrencyId != second.CurrencyId)
                throw new InvalidOperationException("Both documents must be in the same currency.");

            var max = Math.Min(first.RemainingBalance, second.RemainingBalance);
            if (request.Amount > max)
                throw new InvalidOperationException(
                    $"Offset amount ({request.Amount:N2}) exceeds the open balance ({max:N2}).");

            var key = Guid.NewGuid();
            first.AddPayment(null, PaymentMethod.Offset, request.Amount, request.Date, $"Offset against {second.DocNumber}", key);
            second.AddPayment(null, PaymentMethod.Offset, request.Amount, request.Date, $"Offset against {first.DocNumber}", key);

            _repo.Update(first);
            _repo.Update(second);
            await _repo.SaveChangesAsync(ct);
        }



        // ══ Reports ═══════════════════════════════════════════════════════════════

        public async Task<PaymentsReport> GetPaymentsReportAsync(
            FilterPaymentOptionsRequest options, CancellationToken ct = default)
        {
            var baseRate = await GetBaseCurrencyExchangeRate(ct);

            var documentsQuery = _repo.Query()
                .AsNoTracking()
                .Where(p => p.IsActive && p.Side != FinancialSide.None);

            // ─── فلترة الكيانات (على مستوى المستند) ──────────────────────────────
            if (options.Side.HasValue)
                documentsQuery = documentsQuery.Where(p => p.Side == options.Side.Value);

            documentsQuery = documentsQuery
                .WhereSupplierIn(options.SupplierIds)
                .WhereBuyerIn(options.BuyerIds)
                .WhereDocTypeIn(options.DocTypeIds)
                .WhereVesselIn(options.VesselIds)
                .WhereVoyageIn(options.VoyageIds)
                .WherePaymentStatus(options.PaymentStatus);

            // ─── النزول لمستوى الدفعة الفعلي — هون المفتاح ───────────────────────
            var paymentsQuery = documentsQuery.SelectMany(
                d => d.Payments,
                (d, payment) => new { Document = d, Payment = payment });

            // An offset settles two documents without money moving — not a payment unless asked for.
            if (options.PaymentMethod != PaymentMethod.Offset)
                paymentsQuery = paymentsQuery.Where(x => x.Payment.PaymentMethod != PaymentMethod.Offset);

            // ─── فلترة على مستوى الدفعة نفسها ────────────────────────────────────
            if (options.FromDate.HasValue)
                paymentsQuery = paymentsQuery.Where(x => x.Payment.PaymentDate >= options.FromDate.Value);

            if (options.ToDate.HasValue)
                paymentsQuery = paymentsQuery.Where(x => x.Payment.PaymentDate <= options.ToDate.Value);

            if (!options.FromDate.HasValue && !options.ToDate.HasValue && options.LastDays.HasValue)
            {
                var threshold = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-options.LastDays.Value));
                paymentsQuery = paymentsQuery.Where(x => x.Payment.PaymentDate >= threshold);
            }

            if (options.PaymentMethod.HasValue)
                paymentsQuery = paymentsQuery.Where(x => x.Payment.PaymentMethod == options.PaymentMethod.Value);

            if (options.SwiftOnly == true)
                paymentsQuery = paymentsQuery.Where(x => x.Payment.SwiftTransferId != null);

            if (options.MinAmount.HasValue)
                paymentsQuery = paymentsQuery.Where(x => x.Payment.PaidAmount >= options.MinAmount.Value);

            if (options.MaxAmount.HasValue)
                paymentsQuery = paymentsQuery.Where(x => x.Payment.PaidAmount <= options.MaxAmount.Value);

            paymentsQuery = paymentsQuery.OrderByDescending(x => x.Payment.PaymentDate);

            var rows = await paymentsQuery
                .Select(x => new
                {
                    PaymentId = x.Payment.Id,
                    PaymentDate = x.Payment.PaymentDate,
                    PaidAmount = x.Payment.PaidAmount,
                    PaymentMethod = x.Payment.PaymentMethod,
                    SwiftTransferId = x.Payment.SwiftTransferId,
                    DocumentId = x.Document.Id,
                    DocNumber = x.Document.DocNumber,
                    DocDate = x.Document.DocDate,
                    DocDue = x.Document.DocDue,
                    DocTypeId = x.Document.DocTypeId,
                    DocTypeName = x.Document.DocType != null ? x.Document.DocType.Name : null,
                    Side = x.Document.Side,
                    CurrencyCode = x.Document.Currency.CurrencyCode,
                    ExchangeRate = x.Document.Currency.ExchangeRate,
                    SupplierId = x.Document.SupplierId,
                    SupplierName = x.Document.Supplier != null ? x.Document.Supplier.CompanyName : null,
                    BuyerId = x.Document.BuyerId,
                    BuyerName = x.Document.Buyer != null ? x.Document.Buyer.CompanyName : null,
                    VesselId = x.Document.VesselId,
                    VesselName = x.Document.Vessel != null ? x.Document.Vessel.VesselName : null,
                    VoyageId = x.Document.VoyageId,
                    VoyageNumber = x.Document.Voyage != null ? x.Document.Voyage.VoyageNumber : null,
                    PaymentDescription = x.Payment.Discreption
                })
                .ToListAsync(ct);

            var allPayments = rows
                .Select(r => new PaymentReportRow
                {
                    PaymentId = r.PaymentId,
                    PaymentDate = r.PaymentDate,
                    PaidAmount = r.PaidAmount,
                    PaidAmountBase = r.PaidAmount * r.ExchangeRate / baseRate.ExchangeRate,
                    PaymentMethod = r.PaymentMethod,
                    SwiftTransferId = r.SwiftTransferId,
                    DocumentId = r.DocumentId,
                    DocNumber = r.DocNumber,
                    DocDate = r.DocDate,
                    DocDue = r.DocDue,
                    DocTypeId = r.DocTypeId,
                    DocTypeName = r.DocTypeName,
                    Side = r.Side,
                    CurrencyCode = r.CurrencyCode,
                    SupplierId = r.SupplierId,
                    SupplierName = r.SupplierName,
                    BuyerId = r.BuyerId,
                    BuyerName = r.BuyerName,
                    VesselId = r.VesselId,
                    VesselName = r.VesselName,
                    VoyageId = r.VoyageId,
                    VoyageNumber = r.VoyageNumber,
                    PaymentDescription = r.PaymentDescription
                })
                .ToList();
            // Office payroll payments are cash going out like any expense payment.
            allPayments.AddRange(await GetPayrollDisbursementRowsAsync(options, baseRate.ExchangeRate, ct));
            allPayments = allPayments.OrderByDescending(p => p.PaymentDate).ToList();

            // Operating payments feed every total and summary below; asset payments only feed the Investing line.
            var payments = allPayments.Where(p => p.Side is FinancialSide.Revenue or FinancialSide.Expense).ToList();
            var assetPayments = allPayments.Where(p => p.Side is FinancialSide.AssetPurchase or FinancialSide.AssetSale).ToList();
            var financingPayments = allPayments.Where(p => FinancialSideRules.IsDistribution(p.Side)).ToList();
            // ─── الموقع المالي الفعلي (cash basis) ───────────────────────────────
            var cashIn = payments.Where(p => IsCashIn(p.Side)).Sum(p => p.PaidAmountBase);
            var cashOut = payments.Where(p => IsCashOut(p.Side)).Sum(p => p.PaidAmountBase);
            var netCashFlow = cashIn - cashOut;

            // Asset payments: shown on their own line, never added to Cash In / Cash Out / Net.
            var investingIn = assetPayments.Where(p => p.Side == FinancialSide.AssetSale).Sum(p => p.PaidAmountBase);
            var investingOut = assetPayments.Where(p => p.Side == FinancialSide.AssetPurchase).Sum(p => p.PaidAmountBase);

            // Money with the shareholders: cash calls received, distributions paid. A line of its own as well.
            var financingIn = financingPayments.Where(p => p.Side == FinancialSide.DistributionReceivable).Sum(p => p.PaidAmountBase);
            var financingOut = financingPayments.Where(p => p.Side == FinancialSide.DistributionPayable).Sum(p => p.PaidAmountBase);


            var monthlySummary = payments
                .GroupBy(p => new { p.PaymentDate.Year, p.PaymentDate.Month })
                .Select(g => new MonthlyPaymentSummary
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    CashIn = g.Where(p => IsCashIn(p.Side)).Sum(p => p.PaidAmountBase),
                    CashOut = g.Where(p => IsCashOut(p.Side)).Sum(p => p.PaidAmountBase),
                    NetCashFlow = g.Where(p => IsCashIn(p.Side)).Sum(p => p.PaidAmountBase)
                                - g.Where(p => IsCashOut(p.Side)).Sum(p => p.PaidAmountBase),
                    Count = g.Count(),
                })
                .OrderBy(m => m.Year).ThenBy(m => m.Month)
                .ToList();

            var methodSummary = payments
                .GroupBy(p => p.PaymentMethod)
                .Select(g => new PaymentMethodSummary
                {
                    Method = g.Key.ToString(),
                    TotalBase = g.Sum(p => p.PaidAmountBase),
                    CashIn = g.Where(p => IsCashIn(p.Side)).Sum(p => p.PaidAmountBase),
                    CashOut = g.Where(p => IsCashOut(p.Side)).Sum(p => p.PaidAmountBase),
                    Count = g.Count(),
                })
                .OrderByDescending(m => m.TotalBase)
                .ToList();

            var vesselSummary = payments
                .Where(p => p.VesselId.HasValue)
                .GroupBy(p => p.VesselId!.Value)
                .Select(g => new VesselPaymentSummary
                {
                    VesselId = g.Key,
                    VesselName = g.First().VesselName ?? string.Empty,
                    CashIn = g.Where(p => IsCashIn(p.Side)).Sum(p => p.PaidAmountBase),
                    CashOut = g.Where(p => IsCashOut(p.Side)).Sum(p => p.PaidAmountBase),
                    NetCashFlow = g.Where(p => IsCashIn(p.Side)).Sum(p => p.PaidAmountBase)
                                - g.Where(p => IsCashOut(p.Side)).Sum(p => p.PaidAmountBase),
                    Count = g.Count(),
                })
                .OrderByDescending(v => v.CashIn + v.CashOut)
                .ToList();

            var supplierSummary = payments
                .Where(p => p.SupplierId.HasValue)
                .GroupBy(p => p.SupplierId!.Value)
                .Select(g => new SupplierPaymentSummary
                {
                    SupplierId = g.Key,
                    SupplierName = g.First().SupplierName ?? string.Empty,
                    TotalPaidBase = g.Sum(p => p.PaidAmountBase),
                    Count = g.Count(),
                })
                .OrderByDescending(s => s.TotalPaidBase)
                .ToList();

            var buyerSummary = payments
                .Where(p => p.BuyerId.HasValue)
                .GroupBy(p => p.BuyerId!.Value)
                .Select(g => new BuyerPaymentSummary
                {
                    BuyerId = g.Key,
                    BuyerName = g.First().BuyerName ?? string.Empty,
                    TotalReceivedBase = g.Sum(p => p.PaidAmountBase),
                    Count = g.Count(),
                })
                .OrderByDescending(b => b.TotalReceivedBase)
                .ToList();

            var voyageSummary = payments
                .Where(p => p.VoyageId.HasValue)
                .GroupBy(p => p.VoyageId!.Value)
                .Select(g => new VoyagePaymentSummary
                {
                    VoyageId = g.Key,
                    VoyageNumber = g.First().VoyageNumber ?? string.Empty,
                    CashIn = g.Where(p => IsCashIn(p.Side)).Sum(p => p.PaidAmountBase),
                    CashOut = g.Where(p => IsCashOut(p.Side)).Sum(p => p.PaidAmountBase),
                    Count = g.Count(),
                })
                .OrderByDescending(v => v.CashIn + v.CashOut)
                .ToList();

            return new PaymentsReport
            {
                From = options.FromDate,
                To = options.ToDate,
                Payments = payments,
                CashIn = cashIn,
                CashOut = cashOut,
                NetCashFlow = netCashFlow,
                InvestingIn = investingIn,
                InvestingOut = investingOut,
                FinancingIn = financingIn,
                FinancingOut = financingOut,
                MonthlySummary = monthlySummary,
                MethodSummary = methodSummary,
                VesselSummary = vesselSummary,
                SupplierSummary = supplierSummary,
                BuyerSummary = buyerSummary,
                VoyageSummary = voyageSummary,
                Count = payments.Count,
                BaseCurrencyCode = await GetBaseCurrencyCode(ct),
            };
        }


        //===Privates=====================================================




        // ══ SWIFT amount ═════════════════════════════════════════════════════════
        // How much a payment takes from its SWIFT, in the SWIFT's currency.
        //  • Same currency as the document → the paid amount itself.
        //  • Different currency → the amount the user gives (the rate the bank actually applied),
        //    or, when none is given, the paid amount converted with Marilog's rates
        //    (currency → USD → currency, the same rule used everywhere else).
        // The result is stored on the payment, so later rate updates never change an allocation.
        private async Task<decimal> ResolveSwiftAmountAsync(int documentCurrencyId, int swiftCurrencyId,
            decimal paidAmount, decimal? requestedSwiftAmount, CancellationToken ct)
        {
            if (documentCurrencyId == swiftCurrencyId)
                return paidAmount;

            if (requestedSwiftAmount.HasValue)
            {
                if (requestedSwiftAmount.Value <= 0)
                    throw new ArgumentException("SWIFT amount must be positive.");

                return Math.Round(requestedSwiftAmount.Value, 2, MidpointRounding.AwayFromZero);
            }

            var rates = await _currencyRepo.Query()
                .AsNoTracking()
                .Where(c => c.Id == documentCurrencyId || c.Id == swiftCurrencyId)
                .Select(c => new { c.Id, c.ExchangeRate })
                .ToDictionaryAsync(c => c.Id, c => c.ExchangeRate, ct);

            if (!rates.TryGetValue(documentCurrencyId, out var documentRate) ||
                !rates.TryGetValue(swiftCurrencyId, out var swiftRate))
                throw new InvalidOperationException("Exchange rate not found for the document or SWIFT currency.");

            var converted = Math.Round(paidAmount * documentRate / swiftRate, 2, MidpointRounding.AwayFromZero);

            if (converted <= 0)
                throw new InvalidOperationException("Paid amount is too small to convert into the SWIFT currency.");

            return converted;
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

        private async Task<string> GetBaseCurrencyCode(CancellationToken ct = default)
        {
            return await _currencyRepo.Query()
                .AsNoTracking()
                .Where(b => b.IsBaseCurrency == true)
                .Select(bc => bc.CurrencyCode)
                .FirstOrDefaultAsync(ct) ?? "";
        }

        private async Task<Document> GetWithPaymentsOrThrowAsync(int id, CancellationToken ct)
            => await _repo.Query()
                   .Include(x => x.Payments)
                   .FirstOrDefaultAsync(x => x.Id == id, ct)
               ?? throw new KeyNotFoundException($"Document {id} not found.");


        // Money in: revenue and asset sales. Money out: expenses and asset purchases.
        private static bool IsCashIn(FinancialSide side) => side is FinancialSide.Revenue or FinancialSide.AssetSale;


        // ══ Office payroll disbursements for the payments report ══════════════════
        // Confirmed payments of office-paid payrolls are cash going out like any expense payment.
        // Master-paid contracts stay out (paid on board, booked as Crew Salaries documents).
        // Filters a payroll payment can't satisfy return nothing; the rest apply as for payments.
        private async Task<List<PaymentReportRow>> GetPayrollDisbursementRowsAsync(
            FilterPaymentOptionsRequest options, decimal baseRate, CancellationToken ct)
        {
            if (options.SupplierIds.Count > 0 || options.BuyerIds.Count > 0 || options.DocTypeIds.Count > 0 ||
                options.VoyageIds.Count > 0 || options.PaymentStatus.HasValue || options.SwiftOnly == true ||
                (options.Side.HasValue && options.Side != FinancialSide.Expense))
                return [];

            var query = _payrollRepo.Query()
                .AsNoTracking()
                .Where(p => p.IsActive && p.Contract.WagesPaidBy == WagesPaidBy.Office)
                .SelectMany(p => p.Disbursements, (p, d) => new { Payroll = p, Disbursement = d })
                .Where(x => x.Disbursement.Status == DisbursementStatus.Confirmed);

            if (options.VesselIds.Count > 0)
                query = query.Where(x => options.VesselIds.Contains(x.Payroll.Contract.VesselID));

            if (options.FromDate.HasValue)
                query = query.Where(x => x.Disbursement.PaidOn >= options.FromDate.Value);

            if (options.ToDate.HasValue)
                query = query.Where(x => x.Disbursement.PaidOn <= options.ToDate.Value);

            if (!options.FromDate.HasValue && !options.ToDate.HasValue && options.LastDays.HasValue)
            {
                var threshold = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-options.LastDays.Value));
                query = query.Where(x => x.Disbursement.PaidOn >= threshold);
            }

            if (options.PaymentMethod.HasValue)
                query = query.Where(x => x.Disbursement.Method == options.PaymentMethod.Value);

            if (options.MinAmount.HasValue)
                query = query.Where(x => x.Disbursement.Amount >= options.MinAmount.Value);

            if (options.MaxAmount.HasValue)
                query = query.Where(x => x.Disbursement.Amount <= options.MaxAmount.Value);

            var rows = await query
                .Select(x => new
                {
                    DisbursementId = x.Disbursement.Id,
                    x.Disbursement.PaidOn,
                    x.Disbursement.Amount,
                    x.Disbursement.Method,
                    x.Disbursement.Reference,
                    x.Disbursement.RecipientName,
                    x.Payroll.PayrollMonth,
                    PersonName = x.Payroll.Contract.Person.FullName,
                    VesselId = x.Payroll.Contract.VesselID,
                    VesselName = x.Payroll.Contract.Vessel.VesselName,
                    CurrencyCode = x.Payroll.Currency.CurrencyCode,
                    x.Payroll.Currency.ExchangeRate
                })
                .ToListAsync(ct);

            return rows
                .Select(r => new PaymentReportRow
                {
                    PaymentId = r.DisbursementId,
                    PaymentDate = r.PaidOn,
                    PaidAmount = r.Amount,
                    PaidAmountBase = r.Amount * r.ExchangeRate / baseRate,
                    PaymentMethod = r.Method,
                    DocNumber = $"Payroll {r.PayrollMonth:MMM yyyy}",
                    DocDate = r.PayrollMonth,
                    DocTypeName = "Crew payroll",
                    Side = FinancialSide.Expense,
                    CurrencyCode = r.CurrencyCode,
                    SupplierName = r.PersonName,   // the crew member paid — not a company, so no SupplierId
                    VesselId = r.VesselId,
                    VesselName = r.VesselName,
                    PaymentDescription = r.Reference ?? r.RecipientName
                })
                .ToList();
        }
        private static bool IsCashOut(FinancialSide side) => side is FinancialSide.Expense or FinancialSide.AssetPurchase;
    }
}
