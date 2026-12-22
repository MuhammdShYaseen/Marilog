using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marilog.LicenseServer.Data.Configurations
{
    public class IssuedShipLicenseConfiguration : IEntityTypeConfiguration<IssuedShipLicense>
    {
        public void Configure(EntityTypeBuilder<IssuedShipLicense> builder)
        {
            builder.Property(x => x.ImoNumber).HasMaxLength(7).IsRequired();
            builder.Property(x => x.VesselName).HasMaxLength(200).IsRequired();
            builder.HasIndex(x => new { x.CompanyId, x.ImoNumber }).IsUnique();
        }
    }
}
