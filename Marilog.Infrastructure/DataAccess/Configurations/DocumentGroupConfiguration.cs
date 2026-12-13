using Marilog.Domain.Entities.SystemEntities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marilog.Infrastructure.DataAccess.Configurations
{
    public class DocumentGroupConfiguration : IEntityTypeConfiguration<DocumentGroup>
    {
        public void Configure(EntityTypeBuilder<DocumentGroup> builder)
        {
            builder.ToTable("DocumentGroups");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id).UseIdentityColumn();
            builder.Property(x => x.Name).IsRequired().HasMaxLength(DocumentGroup.NameMaxLength);
            builder.Property(x => x.Description).HasMaxLength(DocumentGroup.DescriptionMaxLength);
            builder.Property(x => x.IsActive).IsRequired().HasDefaultValue(true);
            builder.Property(x => x.CreatedAt).HasDefaultValueSql("GETDATE()");

            // SQL Server's default collation is case-insensitive: "DA Salalah" and "da salalah" clash too.
            builder.HasIndex(x => x.Name).IsUnique();
        }
    }
}