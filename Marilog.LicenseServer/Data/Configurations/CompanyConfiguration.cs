using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marilog.LicenseServer.Data.Configurations
{
    public class CompanyConfiguration : IEntityTypeConfiguration<Company>
    {
        public void Configure(EntityTypeBuilder<Company> builder)
        {
            builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
            builder.HasIndex(x => x.Name);   // not unique: two portal customers may register the same name
            builder.Property(x => x.Notes).HasMaxLength(2000);
            builder.Property(x => x.ActivationCode).HasMaxLength(19);
            builder.HasIndex(x => x.ActivationCode).IsUnique();
            builder.Property(x => x.CompanyKeyHash).HasMaxLength(64);
            builder.HasIndex(x => x.CompanyKeyHash).IsUnique();
            builder.Property(x => x.LastSeenVersion).HasMaxLength(50);
            builder.Property(x => x.HostName).HasMaxLength(100);
            builder.HasIndex(x => x.HostName).IsUnique();
            builder.Property(x => x.LocalIp).HasMaxLength(15);
            builder.HasMany(x => x.Ships).WithOne(x => x.Company)
                .HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
