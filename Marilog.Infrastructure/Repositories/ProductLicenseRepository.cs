using Marilog.Domain.Entities.SystemEntities;
using Marilog.Domain.Interfaces.Repositories;
using Marilog.Infrastructure.DataAccess.ContextDb;
using Microsoft.EntityFrameworkCore;

namespace Marilog.Infrastructure.Repositories
{
    public sealed class ProductLicenseRepository : IProductLicenseRepository
    {
        private readonly MarilogContext _db;

        public ProductLicenseRepository(MarilogContext db)
        {
            _db = db;
        }

        public async Task<ProductLicense> GetAsync(CancellationToken ct = default)
        {
            var row = await _db.Set<ProductLicense>().OrderBy(x => x.Id).FirstOrDefaultAsync(ct);
            if (row is not null) return row;

            row = ProductLicense.Create(DateTime.UtcNow);
            _db.Set<ProductLicense>().Add(row);
            await _db.SaveChangesAsync(ct);
            return row;
        }

        public Task SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
    }
}