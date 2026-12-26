using Marilog.Contracts.DTOs.Reports.DocumentReports;
using Marilog.Contracts.DTOs.Reports.PaymentReports;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Marilog.Domain.Entities.SystemEntities;
using Marilog.Kernel.Enums;

namespace Marilog.Application.Services.ApplicationServices.SystemServices
{
    // The owner page: only puts together what the other services already calculate.
    // Reports come back in the base currency; rates are USD per unit, so base amount * base rate = USD.
    public class OwnerDashboardService : IOwnerDashboardService
    {
        private const int MaxAttentionLines = 5;

        private readonly IDocumentService _documentService;
        private readonly IPaymentService _paymentService;
        private readonly IVesselService _vesselService;
        private readonly IVoyageService _voyageService;
        private readonly ISwiftTransferService _swiftService;
        private readonly ICrewContractService _crewService;
        private readonly ICurrencyService _currencyService;
        private readonly ICompanyService _companyService;

        public OwnerDashboardService(IDocumentService documentService, IPaymentService paymentService, IVesselService vesselService,
            IVoyageService voyageService, ISwiftTransferService swiftService, ICrewContractService crewService,
            ICurrencyService currencyService, ICompanyService companyService)
        {
            _documentService = documentService;
            _paymentService = paymentService;
            _vesselService = vesselService;
            _voyageService = voyageService;
            _swiftService = swiftService;
            _crewService = crewService;
            _currencyService = currencyService;
            _companyService = companyService;
        }

        public async Task<OwnerDashboardResponse> GetAsync(CancellationToken ct = default)
        {
            // Sequential execution: the services share one DbContext

            var usdRate = await GetUsdRateAsync(ct);

            var aging = await _documentService.GetAgingAsync(ct);
            var owedToUs = ToBalance(aging.Revenues, usdRate);
            var weOwe = ToBalance(aging.Expenses, usdRate);

            var month = await GetMonthAsync([], usdRate, ct);

            var vessels = await _vesselService.GetActiveAsync(ct);
            var voyages = await _voyageService.GetByStatusAsync(VoyageStatus.UNDERWAY, ct);
            var (unallocatedCount, unallocatedAmount) = await GetUnallocatedMoneyAsync(ct);
            var expiredContracts = await _crewService.GetExpiredAsync(ct);

            // In the order of OwnerAttentionKind
            var attention = new List<OwnerAttentionResponse>
            {
                new() { Kind = OwnerAttentionKind.PayablesOverdue, Count = weOwe.OverdueCount, Amount = weOwe.Overdue },
                new() { Kind = OwnerAttentionKind.ReceivablesOverdue, Count = owedToUs.OverdueCount, Amount = owedToUs.Overdue },
                new() { Kind = OwnerAttentionKind.VesselsWithExpiredCertificates, Count = vessels.Count(v => v.ExpiredCertificates > 0) },
                new() { Kind = OwnerAttentionKind.UnallocatedMoney, Count = unallocatedCount, Amount = unallocatedAmount },
                new() { Kind = OwnerAttentionKind.CertificatesExpiring, Count = vessels.Sum(v => v.ExpiringCertificates) },
                new() { Kind = OwnerAttentionKind.ExpiredCrewContracts, Count = expiredContracts.Count }
            };

            return new OwnerDashboardResponse
            {
                AsOf = DateTime.Now,
                CurrencyCode = Currency.PivotCurrencyCode,
                OwedToUs = owedToUs,
                WeOwe = weOwe,
                ThisPeriod = month.ThisPeriod,
                PreviousPeriod = month.PreviousPeriod,
                Attention = attention.Where(a => a.Count > 0).Take(MaxAttentionLines).ToList(),
                Vessels = vessels.Select(v => ToVessel(v, voyages.FirstOrDefault(x => x.VesselId == v.Id))).ToList()
            };
        }

        public async Task<OwnerMonthResponse> GetVesselMonthAsync(int vesselId, CancellationToken ct = default)
            => await GetMonthAsync([vesselId], await GetUsdRateAsync(ct), ct);

        private async Task<decimal> GetUsdRateAsync(CancellationToken ct)
        {
            var baseCurrency = await _currencyService.GetBaseCurrencyAsync(ct)
                ?? throw new InvalidOperationException("Base currency is not set.");
            return baseCurrency.ExchangeRate;
        }

        // The 1st of this month to today, and the same days of last month. No vessel ids = everything.
        private async Task<OwnerMonthResponse> GetMonthAsync(List<int> vesselIds, decimal usdRate, CancellationToken ct)
        {
            // AddMonths stops at the last day of a shorter month: 31 Mar is compared with 28 Feb
            var today = DateOnly.FromDateTime(DateTime.Today);
            var monthStart = new DateOnly(today.Year, today.Month, 1);

            return new OwnerMonthResponse
            {
                ThisPeriod = await GetPeriodAsync(monthStart, today, vesselIds, usdRate, ct),
                PreviousPeriod = await GetPeriodAsync(monthStart.AddMonths(-1), today.AddMonths(-1), vesselIds, usdRate, ct)
            };
        }

        private static OwnerBalanceResponse ToBalance(IReadOnlyList<AgingRow> rows, decimal usdRate)
        {
            var companies = rows
                .Select(r => new OwnerCompanyBalanceResponse
                {
                    CompanyId = r.CompanyId,
                    CompanyName = r.CompanyName,
                    Total = r.Total * usdRate,
                    Overdue = (r.Total - r.NotDue) * usdRate
                })
                .OrderByDescending(c => c.Total)
                .ToList();

            return new OwnerBalanceResponse
            {
                Total = companies.Sum(c => c.Total),
                Overdue = companies.Sum(c => c.Overdue),
                OverdueCount = rows.Sum(r => r.OverdueCount),
                DueWithin30 = rows.Sum(r => r.DueWithin30) * usdRate,
                Companies = companies
            };
        }

        // Same figures as the documents and payments reports: asset purchases and sales stay out,
        // office payroll is an expense, and an offset between two documents is not money moving.
        private async Task<OwnerPeriodResponse> GetPeriodAsync(DateOnly from, DateOnly to, List<int> vesselIds, decimal usdRate, CancellationToken ct)
        {
            var report = await _documentService.GetFilteredDocsReportAsync(
                new DocumentFilterOptions { FromDate = from, ToDate = to, VesselIds = vesselIds }, ct);
            var payments = await _paymentService.GetPaymentsReportAsync(
                new FilterPaymentOptionsRequest { FromDate = from, ToDate = to, VesselIds = vesselIds }, ct);

            return new OwnerPeriodResponse
            {
                From = from,
                To = to,
                Revenue = report.RevenueSideSummary.Sum(s => s.TotalValue) * usdRate,
                Expenses = (report.ExpenseSideSummary.Sum(s => s.TotalValue) + report.PayrollExpense) * usdRate,
                Profit = report.NetPosition * usdRate,
                Received = payments.CashIn * usdRate,
                Paid = payments.CashOut * usdRate
            };
        }

        // Money that reached us and is not matched to an invoice yet. Our own outgoing SWIFTs
        // can be marked Received too, so the ones we sent are left out.
        private async Task<(int Count, decimal Amount)> GetUnallocatedMoneyAsync(CancellationToken ct)
        {
            var ownName = (await _companyService.GetOwnCompanyNameAsync(ct))?.Name;
            var rates = (await _currencyService.GetAllAsync(ct)).ToDictionary(c => c.Id, c => c.ExchangeRate);

            var swifts = (await _swiftService.GetUnallocatedAsync(ct))
                .Where(s => s.Status == SwiftTransferStatus.Received
                         && (ownName is null || s.SenderCompanyName != ownName))
                .ToList();

            return (swifts.Count, swifts.Sum(s => s.UnallocatedAmount * rates[s.CurrencyId]));
        }

        private static OwnerVesselResponse ToVessel(VesselResponse vessel, VoyageResponse? voyage) => new()
        {
            Id = vessel.Id,
            Name = vessel.Name,
            IMONumber = vessel.IMONumber,
            ExpiredCertificates = vessel.ExpiredCertificates,
            ExpiringCertificates = vessel.ExpiringCertificates,
            VoyageId = voyage?.VoyageId,
            VoyageNumber = voyage?.VoyageNumber,
            DeparturePortName = voyage?.DeparturePortName,
            ArrivalPortName = voyage?.ArrivalPortName
        };
    }
}