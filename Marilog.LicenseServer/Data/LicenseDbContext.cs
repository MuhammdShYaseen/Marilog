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
            modelBuilder.Entity<Company>(e =>
            {
                e.Property(x => x.Name).HasMaxLength(200).IsRequired();
                e.HasIndex(x => x.Name);   // not unique: two portal customers may register the same name
                e.Property(x => x.Notes).HasMaxLength(2000);
                e.Property(x => x.ActivationCode).HasMaxLength(19);
                e.HasIndex(x => x.ActivationCode).IsUnique();
                e.Property(x => x.CompanyKeyHash).HasMaxLength(64);
                e.HasIndex(x => x.CompanyKeyHash).IsUnique();
                e.Property(x => x.LastSeenVersion).HasMaxLength(50);
                e.Property(x => x.HostName).HasMaxLength(100);
                e.HasIndex(x => x.HostName).IsUnique();
                e.Property(x => x.LocalIp).HasMaxLength(15);
                e.HasMany(x => x.Ships).WithOne(x => x.Company)
                    .HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<IssuedShipLicense>(e =>
            {
                e.Property(x => x.ImoNumber).HasMaxLength(7).IsRequired();
                e.Property(x => x.VesselName).HasMaxLength(200).IsRequired();
                e.HasIndex(x => new { x.CompanyId, x.ImoNumber }).IsUnique();
            });

            modelBuilder.Entity<ActivityLog>(e =>
            {
                e.Property(x => x.Action).HasConversion<string>().HasMaxLength(40);
                e.Property(x => x.Details).HasMaxLength(1000);
                e.Property(x => x.Actor).HasMaxLength(100).IsRequired();
                e.Property(x => x.IpAddress).HasMaxLength(64);
                e.HasIndex(x => x.AtUtc);
                e.HasIndex(x => x.CompanyId);
                e.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<AdminUser>(e =>
            {
                e.Property(x => x.UserName).HasMaxLength(50).IsRequired();
                e.HasIndex(x => x.UserName).IsUnique();
                e.Property(x => x.PasswordHash).IsRequired();
                e.Property(x => x.TotpSecret).HasMaxLength(64).IsRequired();
            });

            modelBuilder.Entity<Customer>(e =>
            {
                e.Property(x => x.Email).HasMaxLength(200).IsRequired();
                e.HasIndex(x => x.Email).IsUnique();
                e.Property(x => x.PasswordHash).IsRequired();
                e.Property(x => x.CompanyName).HasMaxLength(200).IsRequired();
                e.Property(x => x.ContactName).HasMaxLength(200).IsRequired();
                e.Property(x => x.VerificationCodeHash).HasMaxLength(64);
                e.HasOne(x => x.Company).WithMany()
                    .HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Release>(e =>
            {
                e.Property(x => x.Product).HasConversion<string>().HasMaxLength(30);
                e.Property(x => x.Version).HasMaxLength(30).IsRequired();
                e.Property(x => x.Notes).HasMaxLength(4000);
                e.Property(x => x.SetupFileName).HasMaxLength(260).IsRequired();
                e.Property(x => x.PublishedBy).HasMaxLength(100).IsRequired();
                e.HasIndex(x => new { x.Product, x.PublishedAtUtc });
            });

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