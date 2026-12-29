using Marilog.Application.Interfaces.UserIdentity;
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
    /// The calendar is a view: it reads the dates where they already live (documents, certificates,
    /// passports, contracts, crew contracts, voyages) plus the user's own reminders. Nothing is copied.
    /// Each kind is included only when the user can read its records.
    /// </summary>
    public class CalendarService : ICalendarService
    {
        private const int MaxRangeDays = 100;

        private readonly IRepository<Document> _documents;
        private readonly IRepository<Vessel> _vessels;
        private readonly IRepository<Person> _persons;
        private readonly IRepository<AContract> _contracts;
        private readonly IRepository<CrewContract> _crewContracts;
        private readonly IRepository<Voyage> _voyages;
        private readonly IRepository<Reminder> _reminders;
        private readonly ICurrentUserService _currentUser;

        public CalendarService(
            IRepository<Document> documents,
            IRepository<Vessel> vessels,
            IRepository<Person> persons,
            IRepository<AContract> contracts,
            IRepository<CrewContract> crewContracts,
            IRepository<Voyage> voyages,
            IRepository<Reminder> reminders,
            ICurrentUserService currentUser)
        {
            _documents = documents;
            _vessels = vessels;
            _persons = persons;
            _contracts = contracts;
            _crewContracts = crewContracts;
            _voyages = voyages;
            _reminders = reminders;
            _currentUser = currentUser;
        }

        public async Task<IReadOnlyList<CalendarItemResponse>> GetAsync(DateOnly from, DateOnly to,
            IReadOnlyCollection<EntityType>? readableTypes = null, CancellationToken ct = default)
        {
            if (to < from)
                throw new ArgumentException("'to' can't be before 'from'.");

            if (to.DayNumber - from.DayNumber > MaxRangeDays)
                throw new ArgumentException($"The calendar range can't be longer than {MaxRangeDays} days.");

            bool CanRead(EntityType type) => readableTypes is null || readableTypes.Contains(type);

            var items = new List<CalendarItemResponse>();

            if (CanRead(EntityType.Document)) await AddDocumentsAsync(from, to, items, ct);
            if (CanRead(EntityType.VesselCertificate)) await AddVesselCertificatesAsync(from, to, items, ct);
            if (CanRead(EntityType.PersonCertificate)) await AddPersonCertificatesAsync(from, to, items, ct);
            if (CanRead(EntityType.Person)) await AddPassportsAsync(from, to, items, ct);
            if (CanRead(EntityType.AContract)) await AddContractsAsync(from, to, items, ct);
            if (CanRead(EntityType.CrewContract)) await AddCrewContractsAsync(from, to, items, ct);
            if (CanRead(EntityType.Voyage)) await AddVoyagesAsync(from, to, items, ct);
            if (CanRead(EntityType.Reminder)) await AddRemindersAsync(from, to, items, ct);

            return items
                .OrderBy(i => i.Date)
                .ThenBy(i => i.Kind)
                .ThenBy(i => i.Title)
                .ToList();
        }

        // ── Unpaid documents by due date ─────────────────────────────────────────
        private async Task AddDocumentsAsync(DateOnly from, DateOnly to, List<CalendarItemResponse> items, CancellationToken ct)
        {
            // No due date: due 30 days after the document date (DocumentDueRules)
            var undatedFrom = from.AddDays(-DocumentDueRules.DefaultDueDays);
            var undatedTo = to.AddDays(-DocumentDueRules.DefaultDueDays);

            var rows = await _documents.Query()
                .AsNoTracking()
                .Where(d => d.IsActive && FinancialSideRules.Own.Contains(d.Side)
                         && ((d.DocDue >= from && d.DocDue <= to)
                          || (d.DocDue == null && d.DocDate >= undatedFrom && d.DocDate <= undatedTo)))
                .Select(d => new
                {
                    d.Id,
                    d.DocNumber,
                    d.DocDate,
                    d.DocDue,
                    d.Side,
                    d.Currency.CurrencyCode,
                    SupplierName = d.Supplier != null ? d.Supplier.CompanyName : null,
                    BuyerName = d.Buyer != null ? d.Buyer.CompanyName : null,
                    Remaining = d.TotalAmount
                                + (d.Adjustments.Sum(a => (decimal?)a.Amount) ?? 0m)
                                - (d.Payments.Sum(p => (decimal?)p.PaidAmount) ?? 0m)
                })
                .ToListAsync(ct);

            foreach (var d in rows.Where(r => r.Remaining > 0))
            {
                var owedToUs = d.Side is FinancialSide.Revenue or FinancialSide.AssetSale;
                items.Add(new CalendarItemResponse
                {
                    Date = DocumentDueRules.EffectiveDue(d.DocDate, d.DocDue),
                    Kind = CalendarItemKind.DocumentDue,
                    Title = $"{d.DocNumber} due",
                    Detail = $"{(owedToUs ? "Owed to us" : "We owe")} {d.Remaining:N2} {d.CurrencyCode}"
                             + ((owedToUs ? d.BuyerName : d.SupplierName) is { } company ? $" · {company}" : ""),
                    EntityType = EntityType.Document,
                    EntityId = d.Id
                });
            }
        }

        // ── Certificates by expiry ───────────────────────────────────────────────
        private async Task AddVesselCertificatesAsync(DateOnly from, DateOnly to, List<CalendarItemResponse> items, CancellationToken ct)
        {
            var rows = await _vessels.Query()
                .AsNoTracking()
                .Where(v => v.IsActive)
                .SelectMany(v => v.Certificates
                    .Where(c => c.Certificate.ExpiryDate != null && c.Certificate.ExpiryDate >= from && c.Certificate.ExpiryDate <= to)
                    .Select(c => new
                    {
                        c.Id,
                        Owner = v.VesselName,
                        Name = c.Certificate.CertificateName,
                        Expiry = c.Certificate.ExpiryDate!.Value
                    }))
                .ToListAsync(ct);

            items.AddRange(rows.Select(c => new CalendarItemResponse
            {
                Date = c.Expiry,
                Kind = CalendarItemKind.VesselCertificate,
                Title = $"{c.Owner} — {c.Name}",
                Detail = "Certificate expires",
                EntityType = EntityType.VesselCertificate,
                EntityId = c.Id
            }));
        }

        private async Task AddPersonCertificatesAsync(DateOnly from, DateOnly to, List<CalendarItemResponse> items, CancellationToken ct)
        {
            var rows = await _persons.Query()
                .AsNoTracking()
                .Where(p => p.IsActive)
                .SelectMany(p => p.Certificates
                    .Where(c => c.Certificate.ExpiryDate != null && c.Certificate.ExpiryDate >= from && c.Certificate.ExpiryDate <= to)
                    .Select(c => new
                    {
                        c.Id,
                        Owner = p.FullName,
                        Name = c.Certificate.CertificateName,
                        Expiry = c.Certificate.ExpiryDate!.Value
                    }))
                .ToListAsync(ct);

            items.AddRange(rows.Select(c => new CalendarItemResponse
            {
                Date = c.Expiry,
                Kind = CalendarItemKind.PersonCertificate,
                Title = $"{c.Owner} — {c.Name}",
                Detail = "Certificate expires",
                EntityType = EntityType.PersonCertificate,
                EntityId = c.Id
            }));
        }

        private async Task AddPassportsAsync(DateOnly from, DateOnly to, List<CalendarItemResponse> items, CancellationToken ct)
        {
            var rows = await _persons.Query()
                .AsNoTracking()
                .Where(p => p.IsActive && p.PassportExpiry != null && p.PassportExpiry >= from && p.PassportExpiry <= to)
                .Select(p => new { p.Id, p.FullName, p.PassportNo, Expiry = p.PassportExpiry!.Value })
                .ToListAsync(ct);

            items.AddRange(rows.Select(p => new CalendarItemResponse
            {
                Date = p.Expiry,
                Kind = CalendarItemKind.Passport,
                Title = $"{p.FullName} — passport",
                Detail = p.PassportNo is null ? "Passport expires" : $"Passport {p.PassportNo} expires",
                EntityType = EntityType.Person,
                EntityId = p.Id
            }));
        }

        // ── Contracts by expiry, crew contracts by sign-off ──────────────────────
        private async Task AddContractsAsync(DateOnly from, DateOnly to, List<CalendarItemResponse> items, CancellationToken ct)
        {
            var rows = await _contracts.Query()
                .AsNoTracking()
                .Where(c => c.IsActive && c.ExpiryDate != null && c.ExpiryDate >= from && c.ExpiryDate <= to)
                .Select(c => new { c.Id, c.ContractNumber, Expiry = c.ExpiryDate!.Value })
                .ToListAsync(ct);

            items.AddRange(rows.Select(c => new CalendarItemResponse
            {
                Date = c.Expiry,
                Kind = CalendarItemKind.Contract,
                Title = $"Contract {c.ContractNumber}",
                Detail = "Contract expires",
                EntityType = EntityType.AContract,
                EntityId = c.Id
            }));
        }

        private async Task AddCrewContractsAsync(DateOnly from, DateOnly to, List<CalendarItemResponse> items, CancellationToken ct)
        {
            var rows = await _crewContracts.Query()
                .AsNoTracking()
                .Where(c => c.IsActive && c.SignOffDate != null && c.SignOffDate >= from && c.SignOffDate <= to)
                .Select(c => new
                {
                    c.Id,
                    c.Person.FullName,
                    c.Vessel.VesselName,
                    SignOff = c.SignOffDate!.Value
                })
                .ToListAsync(ct);

            items.AddRange(rows.Select(c => new CalendarItemResponse
            {
                Date = c.SignOff,
                Kind = CalendarItemKind.CrewContract,
                Title = $"{c.FullName} — sign off",
                Detail = c.VesselName,
                EntityType = EntityType.CrewContract,
                EntityId = c.Id
            }));
        }

        // ── Voyages: start and end ───────────────────────────────────────────────
        private async Task AddVoyagesAsync(DateOnly from, DateOnly to, List<CalendarItemResponse> items, CancellationToken ct)
        {
            var start = from.ToDateTime(TimeOnly.MinValue);
            var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue);   // exclusive

            var rows = await _voyages.Query()
                .AsNoTracking()
                .Where(v => (v.StartDate != null && v.StartDate >= start && v.StartDate < end)
                         || (v.EndDate != null && v.EndDate >= start && v.EndDate < end))
                .Select(v => new { v.Id, v.VoyageNumber, v.Vessel.VesselName, v.StartDate, v.EndDate })
                .ToListAsync(ct);

            foreach (var v in rows)
            {
                if (v.StartDate is { } s && s >= start && s < end)
                    items.Add(VoyageItem(v.Id, DateOnly.FromDateTime(s), $"{v.VesselName} — voyage {v.VoyageNumber}", "Voyage starts"));

                if (v.EndDate is { } e && e >= start && e < end)
                    items.Add(VoyageItem(v.Id, DateOnly.FromDateTime(e), $"{v.VesselName} — voyage {v.VoyageNumber}", "Voyage ends"));
            }

            static CalendarItemResponse VoyageItem(int id, DateOnly date, string title, string detail) => new()
            {
                Date = date,
                Kind = CalendarItemKind.Voyage,
                Title = title,
                Detail = detail,
                EntityType = EntityType.Voyage,
                EntityId = id
            };
        }

        // ── The user's own reminders (repeating ones expanded) ───────────────────
        private async Task AddRemindersAsync(DateOnly from, DateOnly to, List<CalendarItemResponse> items, CancellationToken ct)
        {
            if (_currentUser.UserId is not Guid userId) return;

            var reminders = await _reminders.Query()
                .AsNoTracking()
                .Where(r => r.UserId == userId && r.Date <= to && (r.RepeatUntil == null || r.RepeatUntil >= from))
                .ToListAsync(ct);

            foreach (var r in reminders)
                foreach (var date in r.OccurrencesBetween(from, to))
                    items.Add(new CalendarItemResponse
                    {
                        Date = date,
                        Kind = CalendarItemKind.Reminder,
                        Title = r.Title,
                        Detail = r.Notes,
                        EntityType = EntityType.Reminder,
                        EntityId = r.Id
                    });
        }
    }
}