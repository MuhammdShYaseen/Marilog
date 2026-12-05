using Marilog.Domain.Entities.SystemEntities;
using Marilog.Domain.Interfaces.Repositories;
using Marilog.Kernel.Enums;
using Marilog.Kernel.Licensing;
using Marilog.Ship.Domain.Entities;
using Marilog.Ship.Domain.Enums;
using Marilog.Ship.Services.License;
using Marilog.Ship.Services.Unlock;
using Microsoft.EntityFrameworkCore;

namespace Marilog.Ship.Services.Setup
{
    public class ShipSetupService : IShipSetupService
    {
        private readonly IRepository<ShipSetup> _setupRepo;
        private readonly IRepository<Mga> _mgaRepo;
        private readonly IRepository<Vessel> _vesselRepo;
        private readonly IRepository<Company> _companyRepo;
        private readonly IRepository<Currency> _currencyRepo;
        private readonly IRepository<CrewContract> _contractRepo;
        private readonly IRepository<UnlockLog> _unlockLogRepo;
        private readonly ShipLicenseGate _licenseGate;

        public ShipSetupService(
            IRepository<ShipSetup> setupRepo,
            IRepository<Mga> mgaRepo,
            IRepository<Vessel> vesselRepo,
            IRepository<Company> companyRepo,
            IRepository<Currency> currencyRepo,
            IRepository<CrewContract> contractRepo,
            IRepository<UnlockLog> unlockLogRepo,
            ShipLicenseGate licenseGate)
        {
            _setupRepo = setupRepo;
            _mgaRepo = mgaRepo;
            _vesselRepo = vesselRepo;
            _companyRepo = companyRepo;
            _currencyRepo = currencyRepo;
            _contractRepo = contractRepo;
            _unlockLogRepo = unlockLogRepo;
            _licenseGate = licenseGate;
        }

        // ── Status ───────────────────────────────────────────────────────────────

        public async Task<ShipSetupStatusResponse> GetStatusAsync(CancellationToken ct = default)
        {
            var setup = await _setupRepo.Query().AsNoTracking().FirstOrDefaultAsync(ct);

            var baseCurrency = await _currencyRepo.Query().AsNoTracking()
                .Where(x => x.IsBaseCurrency)
                .Select(x => new { x.Id, x.CurrencyCode })
                .FirstOrDefaultAsync(ct);

            var hasOpening = await _mgaRepo.Query().AnyAsync(x => x.IsOpening, ct);

            if (setup is null)
                return new ShipSetupStatusResponse(false, null, null, null, null, null, null, null,
                    WagesPaidBy.Master, baseCurrency?.Id, baseCurrency?.CurrencyCode, hasOpening, false, null);

            var vessel = await _vesselRepo.Query().AsNoTracking()
                .Where(x => x.Id == setup.VesselId)
                .Select(x => new
                {
                    x.VesselName,
                    x.IMONumber,
                    x.GrossTonnage,
                    x.FlagCountryID,
                    x.VesselTypeId,
                    CompanyName = x.Company.CompanyName
                })
                .FirstAsync(ct);

            return new ShipSetupStatusResponse(
                setup.IsCompleted, setup.VesselId, vessel.VesselName, vessel.CompanyName,
                vessel.IMONumber, vessel.GrossTonnage, vessel.FlagCountryID, vessel.VesselTypeId,
                setup.DefaultWagesPaidBy, baseCurrency?.Id, baseCurrency?.CurrencyCode, hasOpening,
                setup.LicenseProtected is not null,
                ShipLicenseGate.ReadSaved(setup.LicenseProtected)?.ExpiresAtUtc);
        }

        // ── Step 1: ship license, vessel details, base currency ──────────────────

        public async Task SaveVesselAsync(SaveShipVesselRequest request, CancellationToken ct = default)
        {
            var setup = await _setupRepo.Query().FirstOrDefaultAsync(ct);
            EnsureNotCompleted(setup);

            // A pasted license replaces the saved one (wrong vessel pasted earlier → paste the right one).
            var license = string.IsNullOrWhiteSpace(request.License) ? null : ReadPasted(request.License);
            if (license is null && setup?.LicenseProtected is null)
                throw new InvalidOperationException("Paste the ship license from the office first.");

            if (setup is null)
            {
                // First save: owner company → vessel → setup (each needs the Id of the one before).
                var company = Company.Create(null, null, license!.OwnerCompanyName, null);
                await _companyRepo.AddAsync(company, ct);
                await _companyRepo.SaveChangesAsync(ct);

                var vessel = Vessel.Create(company.Id, license.VesselName, license.ImoNumber,
                    request.GrossTonnage, request.FlagCountryId, null, request.VesselTypeId);
                await _vesselRepo.AddAsync(vessel, ct);
                await _vesselRepo.SaveChangesAsync(ct);

                setup = ShipSetup.Create(vessel.Id, request.DefaultWagesPaidBy);
                await _setupRepo.AddAsync(setup, ct);
            }
            else
            {
                var vessel = await _vesselRepo.GetByIdAsync(setup.VesselId, ct)
                    ?? throw new KeyNotFoundException($"Vessel {setup.VesselId} not found.");

                if (license is not null)
                    await ApplyIdentityAsync(vessel, license, ct);

                vessel.Update(vessel.VesselName, vessel.IMONumber, request.GrossTonnage,
                    request.FlagCountryId, vessel.Notes, request.VesselTypeId);
                setup.Update(request.DefaultWagesPaidBy);
            }

            if (license is not null)
            {
                setup.SetLicense(ShipKeyProtector.Protect(request.License!.Trim()));
                UseLicense(license, setup);
            }

            await _setupRepo.SaveChangesAsync(ct);
            await SetBaseCurrencyAsync(request.BaseCurrencyId, ct);
        }

        // ── Renewed license (setup completed) ────────────────────────────────────

        public async Task ImportLicenseAsync(string licenseText, CancellationToken ct = default)
        {
            var license = ReadPasted(licenseText);

            var setup = await _setupRepo.Query().FirstOrDefaultAsync(ct)
                ?? throw new InvalidOperationException("Complete the initial setup first.");

            var vessel = await _vesselRepo.GetByIdAsync(setup.VesselId, ct)
                ?? throw new KeyNotFoundException($"Vessel {setup.VesselId} not found.");

            var current = ShipLicenseGate.ReadSaved(setup.LicenseProtected);
            var currentImo = current?.ImoNumber ?? vessel.IMONumber;
            if (!string.Equals(currentImo, license.ImoNumber, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(
                    $"This license is for another vessel (IMO {license.ImoNumber}). This program belongs to IMO {currentImo}.");
            if (current is not null && current.CompanyId != license.CompanyId)
                throw new InvalidOperationException("This license belongs to another company.");

            // Renamed vessel or new owner in the office: the license brings the current names.
            await ApplyIdentityAsync(vessel, license, ct);
            setup.SetLicense(ShipKeyProtector.Protect(licenseText.Trim()));
            UseLicense(license, setup);

            await _setupRepo.SaveChangesAsync(ct);
        }

        // Vessel name, IMO and owner always come from the license.
        private async Task ApplyIdentityAsync(Vessel vessel, ShipLicense license, CancellationToken ct)
        {
            var company = await _companyRepo.GetByIdAsync(vessel.CompanyID, ct)
                ?? throw new KeyNotFoundException($"Company {vessel.CompanyID} not found.");

            company.Update(company.Website, company.RegistrationNumber, license.OwnerCompanyName,
                company.CountryId, company.ContactName, company.Address);
            vessel.Update(license.VesselName, license.ImoNumber, vessel.GrossTonnage,
                vessel.FlagCountryID, vessel.Notes, vessel.VesselTypeId);
        }

        private static ShipLicense ReadPasted(string licenseText)
        {
            var license = LicenseCodec.ReadShip(licenseText)
                ?? throw new InvalidOperationException(
                    "This is not a valid ship license. Copy the whole text from the office's email, or open the .lic file.");

            if (!LicenseSwitch.RunWithoutLicense
                && LicenseRules.GetState(license.ExpiresAtUtc, license.GraceDays, DateTime.UtcNow) == LicenseState.Expired)
                throw new InvalidOperationException(
                    $"This ship license ended on {license.ExpiresAtUtc:yyyy-MM-dd}. Ask the office for the new one.");

            return license;
        }

        // Before saving: an expired program must be able to save the renewal that ends its read-only state.
        private void UseLicense(ShipLicense license, ShipSetup setup) =>
            _licenseGate.Load(license, true, setup.LastSeenUtc);

        // Only one base currency is allowed by a unique index, so the old one is
        // cleared and saved before the new one is set.
        private async Task SetBaseCurrencyAsync(int currencyId, CancellationToken ct)
        {
            var target = await _currencyRepo.GetByIdAsync(currencyId, ct)
                ?? throw new KeyNotFoundException($"Currency {currencyId} not found.");
            if (target.IsBaseCurrency) return;

            var current = await _currencyRepo.Query().Where(x => x.IsBaseCurrency).ToListAsync(ct);
            foreach (var c in current) c.UnSetBase();
            await _currencyRepo.SaveChangesAsync(ct);

            target.SetAsBase();
            await _currencyRepo.SaveChangesAsync(ct);
        }

        // ── Crew ─────────────────────────────────────────────────────────────────

        public async Task SetContractWagesPaidByAsync(int crewContractId, WagesPaidBy wagesPaidBy,
            CancellationToken ct = default)
        {
            var contract = await _contractRepo.GetByIdAsync(crewContractId, ct)
                ?? throw new KeyNotFoundException($"Crew contract {crewContractId} not found.");

            contract.SetWagesPaidBy(wagesPaidBy);
            await _contractRepo.SaveChangesAsync(ct);
        }

        public async Task<IReadOnlyDictionary<int, WagesPaidBy>> GetWagesPaidByAsync(int vesselId,
            CancellationToken ct = default) =>
            await _contractRepo.Query().AsNoTracking()
                .Where(x => x.VesselID == vesselId)
                .ToDictionaryAsync(x => x.Id, x => x.WagesPaidBy, ct);

        // ── Opening balances ─────────────────────────────────────────────────────

        public async Task<OpeningBalancesResponse?> GetOpeningAsync(CancellationToken ct = default)
        {
            var opening = await _mgaRepo.Query().AsNoTracking()
                .Include(x => x.CrewLines)
                .Include(x => x.CashLines)
                .FirstOrDefaultAsync(x => x.IsOpening, ct);

            if (opening is null) return null;

            return new OpeningBalancesResponse(
                opening.FromDate,
                opening.MasterName,
                opening.ClosingBalance,
                opening.ExpectedCigarettes,
                opening.CrewLines.Select(x => new OpeningCrewBalanceItem(x.CrewContractId, x.Balance)).ToList(),
                opening.CashLines.Select(x => new OpeningCashItem(x.CurrencyId, x.Expected)).ToList());
        }

        public async Task SaveOpeningAsync(SaveOpeningBalancesRequest request, CancellationToken ct = default)
        {
            var setup = await _setupRepo.Query().FirstOrDefaultAsync(ct)
                ?? throw new InvalidOperationException("Save the vessel first.");
            EnsureNotCompleted(setup);

            if (request.CrewBalances.GroupBy(x => x.CrewContractId).Any(g => g.Count() > 1))
                throw new InvalidOperationException("A crew member appears more than once.");
            if (request.Cash.GroupBy(x => x.CurrencyId).Any(g => g.Count() > 1))
                throw new InvalidOperationException("A currency appears more than once.");

            var contractIds = request.CrewBalances.Select(x => x.CrewContractId).ToList();
            var validContracts = await _contractRepo.Query()
                .CountAsync(x => contractIds.Contains(x.Id) && x.VesselID == setup.VesselId, ct);
            if (validContracts != contractIds.Count)
                throw new InvalidOperationException("Some crew contracts do not belong to this vessel.");

            var currencyIds = request.Cash.Select(x => x.CurrencyId).ToList();
            if (await _currencyRepo.Query().CountAsync(x => currencyIds.Contains(x.Id), ct) != currencyIds.Count)
                throw new InvalidOperationException("Some currencies were not found.");

            var masterName = await GetMasterNameAsync(setup.VesselId, ct);

            var opening = await _mgaRepo.Query()
                .Include(x => x.CrewLines)
                .Include(x => x.CashLines)
                .FirstOrDefaultAsync(x => x.IsOpening, ct);

            if (opening is null)
            {
                opening = Mga.CreateOpening(request.AsOf, masterName,
                    request.MasterAccountBalance, request.CigarettesOnBoard);
                await _mgaRepo.AddAsync(opening, ct);
            }
            else
            {
                opening.UpdateOpening(request.AsOf, masterName,
                    request.MasterAccountBalance, request.CigarettesOnBoard);
            }

            foreach (var line in opening.CrewLines.Where(x => !contractIds.Contains(x.CrewContractId)).ToList())
                opening.RemoveOpeningCrewBalance(line.CrewContractId);
            foreach (var item in request.CrewBalances)
                opening.SetOpeningCrewBalance(item.CrewContractId, item.Balance);

            foreach (var line in opening.CashLines.Where(x => !currencyIds.Contains(x.CurrencyId)).ToList())
                opening.RemoveOpeningCash(line.CurrencyId);
            foreach (var item in request.Cash)
                opening.SetOpeningCash(item.CurrencyId, item.Amount);

            await _mgaRepo.SaveChangesAsync(ct);
        }

        public async Task<OpeningCheckResponse> CheckOpeningAsync(CancellationToken ct = default)
        {
            var opening = await _mgaRepo.Query().AsNoTracking()
                .Include(x => x.CrewLines)
                .Include(x => x.CashLines)
                .FirstOrDefaultAsync(x => x.IsOpening, ct)
                ?? throw new InvalidOperationException("Opening balances have not been entered.");

            var currencies = await _currencyRepo.Query().AsNoTracking()
                .Select(x => new { x.Id, x.CurrencyCode, x.ExchangeRate, x.IsBaseCurrency })
                .ToListAsync(ct);

            var baseCurrency = currencies.FirstOrDefault(x => x.IsBaseCurrency)
                ?? throw new InvalidOperationException("No base currency is set.");

            // Cash in base currency: amount × (USD per unit) ÷ (USD per base unit).
            var cash = opening.CashLines.Sum(line =>
            {
                var rate = currencies.First(x => x.Id == line.CurrencyId).ExchangeRate;
                return Math.Round(line.Expected * rate / baseCurrency.ExchangeRate, 2, MidpointRounding.AwayFromZero);
            });

            var crewTotal = opening.CrewLines.Sum(x => x.Balance);
            var difference = opening.ClosingBalance - crewTotal + cash + opening.ExpectedCigarettes;

            return new OpeningCheckResponse(baseCurrency.CurrencyCode, opening.ClosingBalance,
                crewTotal, cash, opening.ExpectedCigarettes, difference);
        }

        // ── Complete ─────────────────────────────────────────────────────────────

        public async Task CompleteAsync(string? differenceReason, CancellationToken ct = default)
        {
            var setup = await _setupRepo.Query().FirstOrDefaultAsync(ct)
                ?? throw new InvalidOperationException("Save the vessel first.");
            EnsureNotCompleted(setup);

            var check = await CheckOpeningAsync(ct);
            if (check.Difference != 0 && string.IsNullOrWhiteSpace(differenceReason))
                throw new InvalidOperationException(
                    $"The opening balances differ by {check.Difference:N2} {check.BaseCurrencyCode}. Write the reason to continue.");

            var opening = await _mgaRepo.Query()
                .Include(x => x.CrewLines)
                .Include(x => x.CashLines)
                .FirstAsync(x => x.IsOpening, ct);

            // Today's rates are kept with the opening cash: the first MGA revalues from them.
            var currencies = await _currencyRepo.Query().AsNoTracking()
                .Select(x => new { x.Id, x.ExchangeRate, x.IsBaseCurrency })
                .ToListAsync(ct);
            var baseRate = currencies.First(x => x.IsBaseCurrency).ExchangeRate;
            var ratesToBase = currencies.ToDictionary(x => x.Id,
                x => x.IsBaseCurrency ? 1m : x.ExchangeRate / baseRate);

            opening.CloseOpening(check.Difference != 0 ? differenceReason : null, ratesToBase);
            setup.Complete();

            // After an unlocked edit: keep the data as it is now locked again.
            var edit = await _unlockLogRepo.Query()
                .Where(x => x.Target == UnlockTarget.InitialSetup && x.UnlockedAt != null && x.DataAfter == null)
                .OrderByDescending(x => x.Id)
                .FirstOrDefaultAsync(ct);
            edit?.Finish(OpeningSnapshot.ToJson(opening));

            await _setupRepo.SaveChangesAsync(ct);
        }

        // ── Private ──────────────────────────────────────────────────────────────

        private async Task<string?> GetMasterNameAsync(int vesselId, CancellationToken ct) =>
            await _contractRepo.Query()
                .Where(x => x.VesselID == vesselId && x.IsActive && x.Rank.RankCode == "MASTER")
                .Select(x => x.Person.FullName)
                .FirstOrDefaultAsync(ct);

        private static void EnsureNotCompleted(ShipSetup? setup)
        {
            if (setup is { IsCompleted: true })
                throw new InvalidOperationException("The initial setup is completed and locked.");
        }
    }
}