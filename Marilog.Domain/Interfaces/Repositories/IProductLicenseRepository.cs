using Marilog.Domain.Entities.SystemEntities;

namespace Marilog.Domain.Interfaces.Repositories
{
    /// <summary>ProductLicense is not an Entity, so it has its own repository.</summary>
    public interface IProductLicenseRepository
    {
        /// <summary>The single row; created and saved the first time it is asked for.</summary>
        Task<ProductLicense> GetAsync(CancellationToken ct = default);

        Task SaveChangesAsync(CancellationToken ct = default);
    }
}