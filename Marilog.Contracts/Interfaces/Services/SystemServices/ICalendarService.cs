using Marilog.Contracts.DTOs.Responses;
using Marilog.Kernel.Enums;

namespace Marilog.Contracts.Interfaces.Services.SystemServices
{
    public interface ICalendarService
    {
        /// <summary>
        /// Everything dated from..to (both included): due dates, expiries, crew sign-offs, voyages and the user's reminders.
        /// readableTypes: set by the server from the user's permissions; the client leaves it null.
        /// </summary>
        Task<IReadOnlyList<CalendarItemResponse>> GetAsync(DateOnly from, DateOnly to,
            IReadOnlyCollection<EntityType>? readableTypes = null, CancellationToken ct = default);
    }
}