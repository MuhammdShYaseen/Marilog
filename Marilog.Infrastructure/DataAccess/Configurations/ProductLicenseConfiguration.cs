using Marilog.Domain.Entities.SystemEntities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marilog.Infrastructure.DataAccess.Configurations
{
    public sealed class ProductLicenseConfiguration : IEntityTypeConfiguration<ProductLicense>
    {
        public void Configure(EntityTypeBuilder<ProductLicense> builder)
        {
            builder.ToTable("ProductLicenses");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.LicenseText).HasColumnType("nvarchar(max)");
            builder.Property(x => x.CompanyKey).HasMaxLength(100);
            builder.Property(x => x.UnlockSecret).IsRequired().HasMaxLength(100);

            builder.Property(x => x.LastSeenUtc)
                   .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
            builder.Property(x => x.LastRefreshUtc)
                   .HasConversion(v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);
        }
    }
}