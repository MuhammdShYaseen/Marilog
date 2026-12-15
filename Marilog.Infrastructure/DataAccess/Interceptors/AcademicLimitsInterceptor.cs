using Marilog.Application.Services.ApplicationServices.Licensing;
using Marilog.Domain.Entities.Certificates;
using Marilog.Domain.Entities.LaytimeEntities;
using Marilog.Domain.Entities.SystemEntities;
using Marilog.Kernel.Licensing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Reflection;

namespace Marilog.Infrastructure.DataAccess.Interceptors
{
    /// <summary>
    /// Marilog Academic (free, not for commercial use): a fixed number of records in the main tables.
    /// Only with an Academic license — the other editions are never limited. Tables not listed here
    /// (lookups, users, audit, document lines...) are not limited, and neither is any table added later.
    /// </summary>
    public sealed class AcademicLimitsInterceptor : SaveChangesInterceptor
    {
        private const int VesselLimit = 2;
        private const int RecordLimit = 50;

        private static readonly Dictionary<Type, (int Limit, string Name)> Limits = new()
        {
            [typeof(Vessel)] = (VesselLimit, "vessels"),
            [typeof(Document)] = (RecordLimit, "documents"),
            [typeof(Company)] = (RecordLimit, "companies"),
            [typeof(Person)] = (RecordLimit, "persons"),
            [typeof(Voyage)] = (RecordLimit, "voyages"),
            [typeof(AContract)] = (RecordLimit, "contracts"),
            [typeof(CrewContract)] = (RecordLimit, "crew contracts"),
            [typeof(CrewPayroll)] = (RecordLimit, "crew payrolls"),
            [typeof(Payment)] = (RecordLimit, "payments"),
            [typeof(SwiftTransfer)] = (RecordLimit, "SWIFT transfers"),
            [typeof(BillOfLading)] = (RecordLimit, "bills of lading"),
            [typeof(LaytimeCalculation)] = (RecordLimit, "laytime calculations"),
            [typeof(StoredFile)] = (RecordLimit, "files"),
            [typeof(InboxEntry)] = (RecordLimit, "correspondence entries"),
            [typeof(DocumentGroup)] = (RecordLimit, "document groups"),
            [typeof(Reminder)] = (RecordLimit, "reminders"),
            [typeof(VesselCertificate)] = (RecordLimit, "vessel certificates"),
            [typeof(PersonCertificate)] = (RecordLimit, "person certificates"),
            [typeof(CharterTerms)] = (RecordLimit, "charter terms"),
            [typeof(DocumentAdjustment)] = (RecordLimit, "adjustments"),
            [typeof(CreditBalance)] = (RecordLimit, "credit balances"),
            [typeof(DocumentTemplate)] = (RecordLimit, "document templates")
        };

        private static readonly MethodInfo CountOf = typeof(AcademicLimitsInterceptor)
            .GetMethod(nameof(CountOfType), BindingFlags.NonPublic | BindingFlags.Static)!;

        private static readonly MethodInfo CountOfAsync = typeof(AcademicLimitsInterceptor)
            .GetMethod(nameof(CountOfTypeAsync), BindingFlags.NonPublic | BindingFlags.Static)!;

        private readonly LicenseGate _gate;

        public AcademicLimitsInterceptor(LicenseGate gate) => _gate = gate;

        public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
        {
            foreach (var (type, added) in AddedToLimitedTables(eventData.Context))
                EnsureRoom(type, added, (int)CountOf.MakeGenericMethod(type).Invoke(null, [eventData.Context])!);

            return base.SavingChanges(eventData, result);
        }

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            foreach (var (type, added) in AddedToLimitedTables(eventData.Context))
                EnsureRoom(type, added,
                    await (Task<int>)CountOfAsync.MakeGenericMethod(type).Invoke(null, [eventData.Context, cancellationToken])!);

            return await base.SavingChangesAsync(eventData, result, cancellationToken);
        }

        private List<(Type Type, int Added)> AddedToLimitedTables(DbContext? context)
        {
            if (context is null || _gate.License?.Edition != LicenseEdition.Academic) return [];

            return context.ChangeTracker.Entries()
                .Where(e => e.State == EntityState.Added && Limits.ContainsKey(e.Metadata.ClrType))
                .GroupBy(e => e.Metadata.ClrType)
                .Select(g => (Type: g.Key, Added: g.Count()))
                .ToList();
        }

        private static void EnsureRoom(Type type, int added, int existing)
        {
            var (limit, name) = Limits[type];
            if (existing + added > limit)
                throw new InvalidOperationException(
                    $"Marilog Academic allows up to {limit} {name}. This copy already has {existing}.");
        }

        // Counted through the table's query filters: deleted records free their place.
        private static int CountOfType<T>(DbContext context) where T : class => context.Set<T>().Count();

        private static Task<int> CountOfTypeAsync<T>(DbContext context, CancellationToken ct) where T : class =>
            context.Set<T>().CountAsync(ct);
    }
}