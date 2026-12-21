using Marilog.Application.Interfaces.Licensing;
using Marilog.Kernel.Licensing;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Marilog.Infrastructure.Services.Licensing
{
    /// <summary>Typed HttpClient for the license server. BaseAddress = Licensing:ServerUrl.</summary>
    public sealed class LicenseServerClient : ILicenseServerClient
    {
        private static readonly string AppVersion =
            typeof(LicenseServerClient).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

        private readonly HttpClient _http;

        public LicenseServerClient(HttpClient http)
        {
            _http = http;
        }

        public Task<ActivateResponse> ActivateAsync(string activationCode, CancellationToken ct = default) =>
            SendAsync<ActivateResponse>(HttpMethod.Post, LicenseApi.ActivateRoute, null, new ActivateRequest(activationCode), ct);
        public Task<ActivateResponse> GetLicenseAsync(string companyKey, CancellationToken ct = default) =>
            SendAsync<ActivateResponse>(HttpMethod.Get, LicenseApi.LicenseRoute, companyKey, null, ct);
        public async Task<IReadOnlyList<ShipLicenseItem>> GetShipsAsync(string companyKey, CancellationToken ct = default) =>
            await SendAsync<List<ShipLicenseItem>>(HttpMethod.Get, LicenseApi.ShipsRoute, companyKey, null, ct);

        public Task<LicenseResponse> IssueShipAsync(string companyKey, IssueShipLicenseRequest request,
            CancellationToken ct = default) =>
            SendAsync<LicenseResponse>(HttpMethod.Post, LicenseApi.ShipsRoute, companyKey, request, ct);


        public Task<CertificateResponse> GetCertificateAsync(string companyKey, CertificateRequest request,
            CancellationToken ct = default) =>
            SendAsync<CertificateResponse>(HttpMethod.Post, LicenseApi.CertificateRoute, companyKey, request, ct);

        private async Task<T> SendAsync<T>(HttpMethod method, string route, string? companyKey, object? body,
            CancellationToken ct)
        {
            if (_http.BaseAddress is null)
                throw new InvalidOperationException("Licensing:ServerUrl is not set in appsettings.json.");

            using var message = new HttpRequestMessage(method, route);
            message.Headers.Add(LicenseApi.AppVersionHeader, AppVersion);
            if (companyKey is not null) message.Headers.Add(LicenseApi.CompanyKeyHeader, companyKey);
            if (body is not null) message.Content = JsonContent.Create(body);

            HttpResponseMessage response;
            try
            {
                response = await _http.SendAsync(message, ct);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
            {
                throw new InvalidOperationException(
                    "The license server could not be reached. Check the internet connection and try again.");
            }

            using (response)
            {
                if (response.IsSuccessStatusCode)
                    return await response.Content.ReadFromJsonAsync<T>(ct)
                        ?? throw new InvalidOperationException("The license server sent an empty answer.");

                var error = await ReadErrorAsync(response, ct);
                if (response.StatusCode == HttpStatusCode.Unauthorized)
                    throw new LicenseKeyReplacedException(error);

                throw new InvalidOperationException(error);
            }
        }

        // The server answers { "error": "..." }; anything else (e.g. 429 with no body) gets a plain message.
        private static async Task<string> ReadErrorAsync(HttpResponseMessage response, CancellationToken ct)
        {
            try
            {
                var error = await response.Content.ReadFromJsonAsync<LicenseApiError>(ct);
                if (!string.IsNullOrWhiteSpace(error?.Error)) return error.Error;
            }
            catch (JsonException)
            {
            }

            return (int)response.StatusCode == 429
                ? "Too many requests to the license server. Wait a minute and try again."
                : $"The license server refused the request ({(int)response.StatusCode}).";
        }
    }
}