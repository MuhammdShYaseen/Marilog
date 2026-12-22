using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marilog.LicenseServer.Data.Configurations
{
    public class ActivityLogConfiguration : IEntityTypeConfiguration<ActivityLog>
    {
        public void Configure(EntityTypeBuilder<ActivityLog> builder)
        {
            builder.Property(x => x.Action).HasConversion<string>().HasMaxLength(40);
            builder.Property(x => x.Details).HasMaxLength(1000);
            builder.Property(x => x.Actor).HasMaxLength(100).IsRequired();
            builder.Property(x => x.IpAddress).HasMaxLength(64);
            builder.HasIndex(x => x.AtUtc);
            builder.HasIndex(x => x.CompanyId);
            builder.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
