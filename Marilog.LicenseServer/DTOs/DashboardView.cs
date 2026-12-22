namespace Marilog.LicenseServer.DTOs
{
    public sealed record DashboardView(int Active, int ExpiringSoon, int InGrace, int Expired, int Inactive,
        int NotActivated, int Ships, List<CompanyRow> NeedAttention, List<ActivityRow> RecentActivity);
}
