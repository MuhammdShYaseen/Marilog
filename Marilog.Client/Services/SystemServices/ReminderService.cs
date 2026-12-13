using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.Requests.ReminderDTOs;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using System.Net.Http.Json;

namespace Marilog.Client.Services.SystemServices
{
    public class ReminderService : IReminderService
    {
        private readonly HttpClient _http;
        private const string Base = "api/reminders";

        public ReminderService(HttpClient http) => _http = http;

        public async Task<IReadOnlyList<ReminderResponse>> GetMineAsync(CancellationToken ct = default)
        {
            var response = await _http.GetCheckedAsync<ApiResponse<IReadOnlyList<ReminderResponse>>>(Base, ct);
            return response?.Data ?? [];
        }

        public async Task<ReminderResponse?> GetByIdAsync(int id, CancellationToken ct = default)
        {
            var response = await _http.GetCheckedAsync<ApiResponse<ReminderResponse>>($"{Base}/{id}", ct);
            return response?.Data;
        }

        public async Task<ReminderResponse> CreateAsync(ReminderRequest request, CancellationToken ct = default)
        {
            var http = await _http.PostAsJsonAsync(Base, request, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
            var response = await http.Content.ReadFromJsonAsync<ApiResponse<ReminderResponse>>(ct);
            return response!.Data!;
        }

        public async Task UpdateAsync(int id, ReminderRequest request, CancellationToken ct = default)
        {
            var http = await _http.PutAsJsonAsync($"{Base}/{id}", request, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }

        public async Task DeleteAsync(int id, CancellationToken ct = default)
        {
            var http = await _http.DeleteAsync($"{Base}/{id}", ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }
    }
}