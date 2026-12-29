using Marilog.Domain.Entities.SystemEntities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marilog.Infrastructure.DataAccess.Configurations
{
    public class ManagementAgreementConfiguration : IEntityTypeConfiguration<ManagementAgreement>
    {
        public void Configure(EntityTypeBuilder<ManagementAgreement> builder)
        {
            builder.ToTable("ManagementAgreements");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id).UseIdentityColumn();
            builder.Property(x => x.Amount).HasColumnType("decimal(18,4)");
            builder.Property(x => x.Notes).HasMaxLength(ManagementAgreement.NotesMaxLength);
            builder.Property(x => x.IsActive).IsRequired().HasDefaultValue(true);
            builder.Property(x => x.CreatedAt).HasDefaultValueSql("GETDATE()");

            builder.HasOne(x => x.Vessel)
                   .WithMany()
                   .HasForeignKey(x => x.VesselId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Manager)
                   .WithMany()
                   .HasForeignKey(x => x.ManagerId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Currency)
                   .WithMany()
                   .HasForeignKey(x => x.CurrencyId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => x.VesselId);
            builder.HasIndex(x => x.ManagerId);
        }
    }
}
