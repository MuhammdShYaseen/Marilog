using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Marilog.Kernel.Enums;

namespace Marilog.Client.Services.SystemServices
{
    public class CalendarService : ICalendarService
    {
        private readonly HttpClient _http;
        private const string Base = "api/calendar";

        public CalendarService(HttpClient http) => _http = http;

        // readableTypes is decided by the server; the client leaves it null.
        public async Task<IReadOnlyList<CalendarItemResponse>> GetAsync(DateOnly from, DateOnly to,
            IReadOnlyCollection<EntityType>? readableTypes = null, CancellationToken ct = default)
        {
            var url = $"{Base}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}";
            var response = await _http.GetCheckedAsync<ApiResponse<IReadOnlyList<CalendarItemResponse>>>(url, ct);
            return response?.Data ?? [];
        }
    }
}