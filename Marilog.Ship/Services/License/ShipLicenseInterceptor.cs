using Marilog.Ship.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Marilog.Ship.Services.License
{
    /// <summary>
    /// Read only when the ship license does not allow changes. The one change always allowed is
    /// the setup row itself: that is how a new license gets in.
    /// </summary>
    public sealed class ShipLicenseInterceptor : SaveChangesInterceptor
    {
        private readonly ShipLicenseGate _gate;

        public ShipLicenseInterceptor(ShipLicenseGate gate) => _gate = gate;

        public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
        {
            EnsureCanWrite(eventData.Context);
            return base.SavingChanges(eventData, result);
        }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            EnsureCanWrite(eventData.Context);
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }

        private void EnsureCanWrite(DbContext? context)
        {
            if (context is null) return;

            var check = _gate.Check(DateTime.UtcNow);
            if (check.CanWrite) return;

            var changesOtherData = context.ChangeTracker.Entries().Any(e =>
                e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
                && e.Entity is not ShipSetup);

            if (changesOtherData)
                throw new InvalidOperationException(check.Message);
        }
    }
}