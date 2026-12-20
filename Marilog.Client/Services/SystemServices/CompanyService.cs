using Marilog.Contracts.Common;
using Marilog.Contracts.DTOs.Requests.CompanyDTOs;
using Marilog.Contracts.DTOs.Requests.ContactsRequestDTOs;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Marilog.Kernel.Enums;
using System.Net;
using System.Net.Http.Json;
using static System.Net.WebRequestMethods;

namespace Marilog.Client.Services.SystemServices
{
    public class CompanyService : ICompanyService
    {
        private readonly HttpClient _http;
        private const string Base = "api/companies";

        public CompanyService(HttpClient http) => _http = http;

        // ── Queries ───────────────────────────────────────────────────────────────

        public async Task<CompanyResponse?> GetByIdAsync(int id, CancellationToken ct = default)
        {
            return await _http.GetApiAsync<CompanyResponse>($"{Base}/{id}", ct);
        }

        public async Task<CompanyResponse?> GetWithVesselsAsync(int id, CancellationToken ct = default)
        {
            return await _http.GetApiAsync<CompanyResponse>($"{Base}/{id}/with-vessels", ct);
        }

        public async Task<IReadOnlyList<CompanyResponse>> GetAllAsync(CancellationToken ct = default)
        {
            return await _http.GetApiListAsync<CompanyResponse>(Base, ct);
          
        }

        public async Task<IReadOnlyList<CompanyResponse>> GetActiveAsync(CancellationToken ct = default)
        {
            return await _http.GetApiListAsync<CompanyResponse>($"{Base}/active", ct);
        }

        public async Task<IReadOnlyList<CompanyResponse>> SearchByNameAsync(string name, CancellationToken ct = default)
        {
            return await _http.GetApiListAsync<CompanyResponse>($"{Base}/search?name={Uri.EscapeDataString(name)}", ct);
        }

        // ── Commands ─────────────────────────────────────────────────────────────

        public async Task<CompanyResponse> CreateAsync(CreateCompanyRequest request,
                                  CancellationToken ct = default)
        {

            var http = await _http.PostAsJsonAsync(Base, request, ct);
            await http.EnsureSuccessWithMessageAsync(ct);

            var response = await http.Content.ReadFromJsonAsync<ApiResponse<CompanyResponse>>(ct);
            return response!.Data!;
        }

        public async Task<IReadOnlyList<CompanyResponse>> CreateRangeAsync(IEnumerable<CreateCompanyRequest> commands, CancellationToken ct = default)
        {
            var http = await _http.PostAsJsonAsync($"{Base}/batch", commands, ct);
            await http.EnsureSuccessWithMessageAsync(ct);

            var response = (await http.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<CompanyResponse>>>(ct))?.Data;
            return response ?? [];
        }

        public async Task UpdateAsync(int id, UpdateCompanyRequest request,
            CancellationToken ct = default)
        {
            var http = await _http.PutAsJsonAsync($"{Base}/{id}", request, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }

        public async Task UpdateOwnCompanyAsync(int companyId, UpdateOwnCompanyRequest request, CancellationToken ct = default)
        {
            var http = await _http.PutAsJsonAsync($"{Base}/{companyId}/own-company", request, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }

        public async Task<OwnCompanyNameResponse?> GetOwnCompanyNameAsync(CancellationToken ct = default)
        {
            var http = await _http.GetAsync($"{Base}/own-company", ct);
            await http.EnsureSuccessWithMessageAsync(ct);

            return http.StatusCode == HttpStatusCode.NoContent
                ? null
                : (await http.Content.ReadFromJsonAsync<ApiResponse<OwnCompanyNameResponse>>(ct))?.Data;
        }

        public async Task ActivateAsync(int id, CancellationToken ct = default)
        {
            var http = await _http.PatchAsync($"{Base}/{id}/activate", null, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }

        public async Task DeactivateAsync(int id, CancellationToken ct = default)
        {
            var http = await _http.PatchAsync($"{Base}/{id}/deactivate", null, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }

        public async Task DeleteAsync(int id, CancellationToken ct = default)
        {
            var http = await _http.DeleteAsync($"{Base}/{id}", ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }

        // ── Bank Accounts ─────────────────────────────────────────────────────────

        public async Task AddBankAccountAsync(int companyId, string iban, string bankName, string? swiftCode,
            int currencyId, string? accountHolderName, bool isPrimary, CancellationToken ct = default)
        {
            var request = new AddBankAccountRequest
            {
                IBAN = iban,
                BankName = bankName,
                SwiftCode = swiftCode,
                CurrencyId = currencyId,
                AccountHolderName = accountHolderName,
                IsPrimary = isPrimary
            };
            var http = await _http.PostAsJsonAsync($"{Base}/{companyId}/bank-accounts", request, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }

        public async Task UpdateBankAccountAsync(int companyId, string oldIban, string? newIban, string bankName, string? swiftCode,
            int currencyId, string? accountHolderName, bool isPrimary, CancellationToken ct = default)
        {
            var request = new UpdateBankAccountRequest
            {
                OldIBAN = oldIban,
                NewIban = newIban,
                BankName = bankName,
                SwiftCode = swiftCode,
                CurrencyId = currencyId,
                AccountHolderName = accountHolderName,
                IsPrimary = isPrimary
            };
            var http = await _http.PutAsJsonAsync($"{Base}/{companyId}/bank-accounts/{Uri.EscapeDataString(oldIban)}", request, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }

        public async Task RemoveBankAccountAsync(int companyId, string iban, CancellationToken ct = default)
        {
            var http = await _http.DeleteAsync($"{Base}/{companyId}/bank-accounts/{Uri.EscapeDataString(iban)}", ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }

        // ── Emails ────────────────────────────────────────────────────────────────

        public async Task AddEmailAsync(int companyId, string address, EmailRole role, string? label,
            bool isPrimary, CancellationToken ct = default)
        {
            var request = new AddEmailRequest
            {
                Address = address,
                Role = role,
                Label = label,
                IsPrimary = isPrimary
            };
            var http = await _http.PostAsJsonAsync($"{Base}/{companyId}/emails", request, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }

        public async Task UpdateEmailAsync(int companyId, string oldAddress, string newAddress, EmailRole role,
            string? label, bool isPrimary, CancellationToken ct = default)
        {
            var request = new AddEmailRequest
            {
                Address = newAddress,
                Role = role,
                Label = label,
                IsPrimary = isPrimary
            };
            var http = await _http.PutAsJsonAsync($"{Base}/{companyId}/emails/{Uri.EscapeDataString(oldAddress)}", request, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }

        public async Task RemoveEmailAsync(int companyId, string address, CancellationToken ct = default)
        {
            var http = await _http.DeleteAsync($"{Base}/{companyId}/emails/{Uri.EscapeDataString(address)}", ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }

        // ── Phones ────────────────────────────────────────────────────────────────

        public async Task AddPhoneAsync(int companyId, string number, PhoneType type, string? label,
            bool isPrimary, CancellationToken ct = default)
        {
            var request = new AddPhoneRequest
            {
                Number = number,
                Type = type,
                Label = label,
                IsPrimary = isPrimary
            };
            var http = await _http.PostAsJsonAsync($"{Base}/{companyId}/phones", request, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }

        public async Task UpdatePhoneAsync(int companyId, string oldNumber, PhoneType oldType, string newNumber,
            PhoneType newType, string? label, bool isPrimary, CancellationToken ct = default)
        {
            var request = new UpdatePhoneRequest
            {
                OldNumber = oldNumber,
                OldType = oldType,
                NewNumber = newNumber,
                NewType = newType,
                Label = label,
                IsPrimary = isPrimary
            };
            var http = await _http.PutAsJsonAsync($"{Base}/{companyId}/phones", request, ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }

        public async Task RemovePhoneAsync(int companyId, string number, PhoneType type, CancellationToken ct = default)
        {
            var http = await _http.DeleteAsync(
                $"{Base}/{companyId}/phones?number={Uri.EscapeDataString(number)}&type={type}", ct);
            await http.EnsureSuccessWithMessageAsync(ct);
        }
    }
}