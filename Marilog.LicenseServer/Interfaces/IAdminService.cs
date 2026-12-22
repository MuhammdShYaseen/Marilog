using Marilog.LicenseServer.Data;
using Marilog.LicenseServer.DTOs;

namespace Marilog.LicenseServer.Interfaces
{
    public interface IAdminService
    {
        // ── Queries ───────────────────────────────────────────────────────────────
        Task<DashboardView> GetDashboardAsync();
        Task<List<CompanyRow>> GetCompaniesAsync();
        Task<CompanyView?> GetCompanyAsync(int id);
        Task<List<ShipRow>> GetShipsAsync(int? companyId);
        Task<List<ActivityRow>> GetActivityAsync(int? companyId, int take);
        Task<List<CustomerRow>> GetCustomersAsync();

        // ── Commands ─────────────────────────────────────────────────────────────
        Task RecordAsync(ActivityAction action, string? details);
        Task<int> CreateCompanyAsync(CompanyForm form);
        Task UpdateCompanyAsync(int id, CompanyForm form);
        Task<DateOnly> RenewAsync(int id);
        Task<string> NewActivationCodeAsync(int id);
        Task SetActiveAsync(int id, bool isActive);
    }
}
