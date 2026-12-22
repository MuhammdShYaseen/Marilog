using Microsoft.EntityFrameworkCore;

namespace Marilog.LicenseServer.Data
{
    public class LicenseDbContext(DbContextOptions<LicenseDbContext> options) : DbContext(options)
    {
        public DbSet<Company> Companies => Set<Company>();
        public DbSet<IssuedShipLicense> ShipLicenses => Set<IssuedShipLicense>();
        public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();
        public DbSet<AdminUser> AdminUsers => Set<AdminUser>();
        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<Release> Releases => Set<Release>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(LicenseDbContext).Assembly);

            // SQLite returns DateTime without a kind: every stored date here is UTC.
            foreach (var property in modelBuilder.Model.GetEntityTypes().SelectMany(t => t.GetProperties()))
            {
                if (property.ClrType == typeof(DateTime))
                    property.SetValueConverter(new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime, DateTime>(
                        v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc)));
                else if (property.ClrType == typeof(DateTime?))
                    property.SetValueConverter(new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime?, DateTime?>(
                        v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v));
            }
        }
    }
}