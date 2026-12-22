using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Marilog.LicenseServer.Services.Https
{
    /// <summary>The DNS records of the domain in Cloudflare (API v4, token with DNS:Edit on this zone only).</summary>
    public sealed class CloudflareDns(HttpClient http, HttpsSettings settings)
    {
        /// <summary>Creates or changes the A record host → ip (not proxied: an address on the customer's network).</summary>
        public async Task SetAddressAsync(string host, string ip, CancellationToken ct)
        {
            var found = await SendAsync<List<DnsRecord>>(HttpMethod.Get,
                $"{Records}?type=A&name={Uri.EscapeDataString(host)}", null, ct);
            var record = new NewDnsRecord("A", host, ip, 300, false);

            if (found.Count == 0)
                await SendAsync<DnsRecord>(HttpMethod.Post, Records, record, ct);
            else
                await SendAsync<DnsRecord>(HttpMethod.Put, $"{Records}/{found[0].Id}", record, ct);
        }

        /// <summary>A TXT record for a Let's Encrypt check; returns its id for DeleteAsync.</summary>
        public async Task<string> AddTxtAsync(string name, string value, CancellationToken ct) =>
            (await SendAsync<DnsRecord>(HttpMethod.Post, Records, new NewDnsRecord("TXT", name, value, 60, false), ct)).Id;

        public Task DeleteAsync(string recordId, CancellationToken ct) =>
            SendAsync<DnsRecord>(HttpMethod.Delete, $"{Records}/{recordId}", null, ct);

        /// <summary>Removes the A record of host, if there is one (a company's old HTTPS name).</summary>
        public async Task DeleteAddressAsync(string host, CancellationToken ct)
        {
            var found = await SendAsync<List<DnsRecord>>(HttpMethod.Get,
                $"{Records}?type=A&name={Uri.EscapeDataString(host)}", null, ct);
            foreach (var record in found)
                await DeleteAsync(record.Id, ct);
        }
        private string Records => $"zones/{settings.CloudflareZoneId}/dns_records";

        private async Task<T> SendAsync<T>(HttpMethod method, string path, object? body, CancellationToken ct)
        {
            using var message = new HttpRequestMessage(method, path);
            message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.CloudflareToken);
            if (body is not null) message.Content = JsonContent.Create(body);

            using var response = await http.SendAsync(message, ct);
            var answer = await response.Content.ReadFromJsonAsync<Answer<T>>(ct);
            if (!response.IsSuccessStatusCode || answer is not { Success: true, Result: not null })
            {
                var errors = answer?.Errors is { Count: > 0 } list
                    ? string.Join("; ", list.Select(e => $"{e.Code} {e.Message}"))
                    : "no details";
                throw new InvalidOperationException($"Cloudflare refused {method} {path} ({(int)response.StatusCode}): {errors}");
            }
            return answer.Result!;
        }

        private sealed record Answer<T>(bool Success, T? Result, List<Error>? Errors);
        private sealed record Error(int Code, string Message);
        private sealed record DnsRecord(string Id);
        private sealed record NewDnsRecord(string Type, string Name, string Content, int Ttl, bool Proxied);
    }
}