using Marilog.Domain.Entities.SystemEntities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marilog.Infrastructure.DataAccess.Configurations
{
    public class DistributionConfiguration : IEntityTypeConfiguration<Distribution>
    {
        public void Configure(EntityTypeBuilder<Distribution> builder)
        {
            builder.ToTable("Distributions");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id).UseIdentityColumn();
            builder.Property(x => x.PeriodResult).HasColumnType("decimal(18,2)");
            builder.Property(x => x.RetainedBefore).HasColumnType("decimal(18,2)");
            builder.Property(x => x.UncollectedRevenue).HasColumnType("decimal(18,2)");
            builder.Property(x => x.ProposedAmount).HasColumnType("decimal(18,2)");
            builder.Property(x => x.Amount).HasColumnType("decimal(18,2)");
            builder.Property(x => x.Notes).HasMaxLength(Distribution.NotesMaxLength);
            builder.Property(x => x.IsActive).IsRequired().HasDefaultValue(true);
            builder.Property(x => x.CreatedAt).HasDefaultValueSql("GETDATE()");

            builder.HasOne(x => x.Company)
                   .WithMany()
                   .HasForeignKey(x => x.CompanyId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Currency)
                   .WithMany()
                   .HasForeignKey(x => x.CurrencyId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(x => x.Lines)
                   .WithOne()
                   .HasForeignKey(x => x.DistributionId)
                   .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(x => x.CompanyId);
        }
    }

    public class DistributionLineConfiguration : IEntityTypeConfiguration<DistributionLine>
    {
        public void Configure(EntityTypeBuilder<DistributionLine> builder)
        {
            builder.ToTable("DistributionLines");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id).UseIdentityColumn();
            builder.Property(x => x.Percentage).HasColumnType("decimal(9,6)");
            builder.Property(x => x.Amount).HasColumnType("decimal(18,2)");

            builder.HasOne(x => x.Holder)
                   .WithMany()
                   .HasForeignKey(x => x.HolderId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Document)
                   .WithMany()
                   .HasForeignKey(x => x.DocumentId)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
