using Marilog.LicenseServer.Data;

namespace Marilog.LicenseServer.Interfaces
{
    public interface IReleaseService
    {
        Task<Release> PublishAsync(ReleaseProduct product, string? version, string? notes,
            IReadOnlyList<IFormFile> files, string publishedBy, CancellationToken ct);
        Task<List<Release>> GetLatestAsync(CancellationToken ct = default);
        Task<List<Release>> GetAllAsync(CancellationToken ct = default);
        Task<(string Path, string FileName)?> GetLatestSetupAsync(ReleaseProduct product, CancellationToken ct);
    }
}
