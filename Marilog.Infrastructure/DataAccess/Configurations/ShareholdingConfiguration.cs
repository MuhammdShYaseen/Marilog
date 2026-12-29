using Marilog.Domain.Entities.SystemEntities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marilog.Infrastructure.DataAccess.Configurations
{
    public class ShareholdingConfiguration : IEntityTypeConfiguration<Shareholding>
    {
        public void Configure(EntityTypeBuilder<Shareholding> builder)
        {
            builder.ToTable("Shareholdings");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id).UseIdentityColumn();
            builder.Property(x => x.Percentage).HasColumnType("decimal(9,6)");
            builder.Property(x => x.Notes).HasMaxLength(Shareholding.NotesMaxLength);
            builder.Property(x => x.IsActive).IsRequired().HasDefaultValue(true);
            builder.Property(x => x.CreatedAt).HasDefaultValueSql("GETDATE()");

            builder.HasOne(x => x.Company)
                   .WithMany()
                   .HasForeignKey(x => x.CompanyId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Holder)
                   .WithMany()
                   .HasForeignKey(x => x.HolderId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => x.CompanyId);
            builder.HasIndex(x => x.HolderId);
        }
    }
}
