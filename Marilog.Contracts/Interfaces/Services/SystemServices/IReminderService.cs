using Marilog.Contracts.DTOs.Requests.ReminderDTOs;
using Marilog.Contracts.DTOs.Responses;

namespace Marilog.Contracts.Interfaces.Services.SystemServices
{
    // The current user's own reminders only.
    public interface IReminderService
    {
        Task<IReadOnlyList<ReminderResponse>> GetMineAsync(CancellationToken ct = default);
        Task<ReminderResponse?> GetByIdAsync(int id, CancellationToken ct = default);
        Task<ReminderResponse> CreateAsync(ReminderRequest request, CancellationToken ct = default);
        Task UpdateAsync(int id, ReminderRequest request, CancellationToken ct = default);
        Task DeleteAsync(int id, CancellationToken ct = default);
    }
}