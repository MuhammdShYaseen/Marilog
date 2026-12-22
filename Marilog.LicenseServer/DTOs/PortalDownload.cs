using Marilog.LicenseServer.Data;

namespace Marilog.LicenseServer.DTOs
{
    public sealed record PortalDownload(ReleaseProduct Product, string Title, string? Version, string? Notes,
        DateTime? PublishedAtUtc);
}
