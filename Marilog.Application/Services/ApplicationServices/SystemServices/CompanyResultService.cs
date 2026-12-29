using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Marilog.Domain.Entities.SystemEntities;
using Marilog.Domain.Interfaces.Repositories;
using Marilog.Kernel.Enums;
using Marilog.Kernel.Rules;
using Microsoft.EntityFrameworkCore;

namespace Marilog.Application.Services.ApplicationServices.SystemServices
{
    /// <summary>
    /// A company's result for a period: the vessels it owns (revenue - expenses - management fee),
    /// the fees it earns from vessels it manages for others, and, for the own company only, the
    /// office documents (no vessel). One level: another company's result is never pulled in.
    /// </summary>
    public class CompanyResultService : ICompanyResultService
    {
        private readonly IRepository<Company> _companyRepo;
        private readonly IRepository<Vessel> _vesselRepo;
        private readonly IRepository<ManagementAgreement> _agreementRepo;
        private readonly IRepository<Document> _documentRepo;
        private readonly ICurrencyService _currencyService;

        public CompanyResultService(IRepository<Company> companyRepo, IRepository<Vessel> vesselRepo,
            IRepository<ManagementAgreement> agreementRepo, IRepository<Document> documentRepo, ICurrencyService currencyService)
        {
            _companyRepo = companyRepo;
            _vesselRepo = vesselRepo;
            _agreementRepo = agreementRepo;
            _documentRepo = documentRepo;
            _currencyService = currencyService;
        }

        // Money in or out on one day, already in the result's currency. VesselId null = office.
        // Open: the part not collected, or not paid, yet.
        private sealed record Movement(int? VesselId, DateOnly Date, bool IsRevenue, decimal Amount, decimal Open);

        public async Task<CompanyResultResponse> GetAsync(int companyId, DateOnly from, DateOnly to, int currencyId,
            CancellationToken ct = default)
        {
            if (to < from) throw new ArgumentException("The end of the period can't be before its start.");

            var company = await _companyRepo.Query()
                .AsNoTracking()
                .Where(x => x.Id == companyId)
                .Select(x => new { x.CompanyName, x.IsOwnCompany })
                .FirstOrDefaultAsync(ct)
                ?? throw new KeyNotFoundException($"Company {companyId} not found.");

            var currency = await _currencyService.GetByIdAsync(currencyId, ct)
                ?? throw new KeyNotFoundException($"Currency {currencyId} not found.");

            var owned = await _vesselRepo.Query()
                .AsNoTracking()
                .Where(x => x.CompanyID == companyId)
                .OrderBy(x => x.VesselName)
                .Select(x => new { x.Id, x.VesselName })
                .ToListAsync(ct);
            var ownedIds = owned.Select(x => x.Id).ToList();

            // A company that manages its own vessel charges nobody: those agreements are left out.
            var agreements = await _agreementRepo.Query()
                .AsNoTracking()
                .Include(x => x.Vessel).ThenInclude(x => x.Company)
                .Include(x => x.Manager)
                .Include(x => x.Currency)
                .Where(x => (x.Vessel.CompanyID == companyId || x.ManagerId == companyId)
                            && x.Vessel.CompanyID != x.ManagerId
                            && x.FromDate <= to && (x.ToDate == null || x.ToDate >= from))
                .OrderBy(x => x.FromDate)
                .ToListAsync(ct);

            var movements = await GetMovementsAsync(
                ownedIds.Union(agreements.Select(x => x.VesselId)).ToList(), company.IsOwnCompany, from, to, currency.ExchangeRate, ct);
            var byVessel = movements.ToLookup(x => x.VesselId);

            decimal Fee(IEnumerable<ManagementAgreement> list) =>
                Round(list.Sum(x => FeeOf(x, from, to, byVessel[x.VesselId], currency.ExchangeRate)));

            // Vessels managed for others are in the movements only for their fee.
            var own = movements.Where(x => x.VesselId is not int id || ownedIds.Contains(id)).ToList();

            return new CompanyResultResponse
            {
                UncollectedRevenue = Round(own.Where(x => x.IsRevenue).Sum(x => x.Open)),
                UnpaidExpenses = Round(own.Where(x => !x.IsRevenue).Sum(x => x.Open)),

                CompanyId = companyId,
                CompanyName = company.CompanyName,
                From = from,
                To = to,
                CurrencyCode = currency.Code,

                Vessels = owned.Select(v =>
                {
                    var fees = agreements.Where(x => x.VesselId == v.Id).ToList();
                    return new CompanyResultVesselResponse
                    {
                        VesselId = v.Id,
                        VesselName = v.VesselName,
                        Revenue = Revenue(byVessel[v.Id]),
                        Expense = Expense(byVessel[v.Id]),
                        ManagerName = fees.Count == 0 ? null : string.Join(", ", fees.Select(x => x.Manager.CompanyName).Distinct()),
                        Fee = Fee(fees)
                    };
                }).ToList(),

                FeesEarned = agreements
                    .Where(x => x.ManagerId == companyId)
                    .GroupBy(x => x.VesselId)
                    .Select(g => new CompanyResultFeeResponse
                    {
                        VesselId = g.Key,
                        VesselName = g.First().Vessel.VesselName,
                        OwnerName = g.First().Vessel.Company.CompanyName,
                        Fee = Fee(g)
                    })
                    .OrderBy(x => x.VesselName)
                    .ToList(),

                Office = !company.IsOwnCompany ? null : new CompanyResultOfficeResponse
                {
                    Revenue = Revenue(byVessel[null]),
                    Expense = Expense(byVessel[null])
                }
            };
        }

        // ── Private ───────────────────────────────────────────────────────────────

        // The one place that decides what counts. Documents only: crew payroll is entered as expense
        // documents for now. When it gets its own handling, add its rows to this list and nothing else changes.
        private async Task<List<Movement>> GetMovementsAsync(List<int> vesselIds, bool withOffice,
            DateOnly from, DateOnly to, decimal targetRate, CancellationToken ct)
        {
            var documents = await _documentRepo.Query()
                .AsNoTracking()
                .Where(x => x.IsActive
                            && (x.Side == FinancialSide.Revenue || x.Side == FinancialSide.Expense)
                            && x.DocDate >= from && x.DocDate <= to
                            && ((x.VesselId != null && vesselIds.Contains(x.VesselId.Value))
                                || (withOffice && x.VesselId == null)))
                .Select(x => new
                {
                    x.VesselId,
                    x.DocDate,
                    x.Side,
                    NetAmount = x.TotalAmount + (x.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m),
                    Paid = x.Payments.Sum(p => (decimal?)p.PaidAmount) ?? 0m,
                    x.Currency.ExchangeRate
                })
                .ToListAsync(ct);

            return documents
                .Select(x => new Movement(x.VesselId, x.DocDate, x.Side == FinancialSide.Revenue,
                    Convert(x.NetAmount, x.ExchangeRate, targetRate),
                    Convert(x.NetAmount - x.Paid, x.ExchangeRate, targetRate)))
                .ToList();
        }

        private static decimal FeeOf(ManagementAgreement agreement, DateOnly from, DateOnly to,
            IEnumerable<Movement> movements, decimal targetRate)
        {
            if (ManagementFeeRules.Overlap(from, to, agreement.FromDate, agreement.ToDate) is not { } days)
                return 0m;

            if (!ManagementFeeRules.IsPercentage(agreement.FeeBasis))
                return Convert(ManagementFeeRules.FixedFee(agreement.FeeBasis, agreement.Amount, days.From, days.To),
                    agreement.Currency!.ExchangeRate, targetRate);

            var covered = movements.Where(x => x.Date >= days.From && x.Date <= days.To).ToList();
            return ManagementFeeRules.PercentageFee(agreement.FeeBasis, agreement.Amount,
                covered.Where(x => x.IsRevenue).Sum(x => x.Amount),
                covered.Where(x => !x.IsRevenue).Sum(x => x.Amount));
        }

        // Rates are USD per 1 unit: to USD first, then to the target currency.
        private static decimal Convert(decimal amount, decimal rate, decimal targetRate) => amount * rate / targetRate;

        private static decimal Revenue(IEnumerable<Movement> movements) => Round(movements.Where(x => x.IsRevenue).Sum(x => x.Amount));
        private static decimal Expense(IEnumerable<Movement> movements) => Round(movements.Where(x => !x.IsRevenue).Sum(x => x.Amount));
        private static decimal Round(decimal amount) => Math.Round(amount, 2, MidpointRounding.AwayFromZero);
    }
}
