using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marilog.LicenseServer.Data.Configurations
{
    public class ReleaseConfiguration : IEntityTypeConfiguration<Release>
    {
        public void Configure(EntityTypeBuilder<Release> builder)
        {
            builder.Property(x => x.Product).HasConversion<string>().HasMaxLength(30);
            builder.Property(x => x.Version).HasMaxLength(30).IsRequired();
            builder.Property(x => x.Notes).HasMaxLength(4000);
            builder.Property(x => x.SetupFileName).HasMaxLength(260).IsRequired();
            builder.Property(x => x.PublishedBy).HasMaxLength(100).IsRequired();
            builder.HasIndex(x => new { x.Product, x.PublishedAtUtc });
        }
    }
}
