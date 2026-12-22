using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;

namespace Marilog.Claude
{
    /// <summary>Sends requests to Marilog with the user's key.</summary>
    public sealed class MarilogApi : IDisposable
    {
        // A longer answer would fill Claude's memory: it is cut, and Claude is told to ask for less.
        private const int MaxText = 60_000;

        private readonly string _address;
        private readonly HttpClient _http = new() { Timeout = TimeSpan.FromMinutes(5) };

        public MarilogApi(string? address, string? key)
        {
            _address = (address ?? "").Trim().TrimEnd('/');
            if (!string.IsNullOrWhiteSpace(key))
                _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", key.Trim());
        }

        public async Task<(bool Ok, string Text)> SendAsync(
            string method, string path, JsonNode? body = null, IReadOnlyList<string>? files = null)
        {
            if (_address == "" || _http.DefaultRequestHeaders.Authorization is null)
                return (false, "The Marilog address or key is missing. Copy both from the Connect Claude page in Marilog into this extension's settings.");

            // Always this Marilog: the key never goes to another address.
            using var request = new HttpRequestMessage(new HttpMethod(method.ToUpperInvariant()), $"{_address}/{path.TrimStart('/')}");
            request.Content = files is { Count: > 0 } ? Form(body, files) : JsonBody(body);

            HttpResponseMessage response;
            try
            {
                response = await _http.SendAsync(request);
            }
            catch (HttpRequestException ex)
            {
                return (false, $"Marilog did not answer at {_address}. Check that it is running and that the address is right. ({ex.Message})");
            }

            using (response)
                return await ReadAsync(response);
        }

        private static async Task<(bool, string)> ReadAsync(HttpResponseMessage response)
        {
            var type = response.Content.Headers.ContentType?.MediaType ?? "";

            // An unknown address gets Marilog's web page instead of an answer.
            if (type == "text/html")
                return (false, "There is no such endpoint. Find the right path with api_docs.");

            if (response.IsSuccessStatusCode && type != "" && !type.Contains("json") && !type.StartsWith("text/"))
                return (true, $"File saved: {await SaveAsync(response)}");

            var text = await response.Content.ReadAsStringAsync();
            if (text.Length > MaxText)
                text = text[..MaxText] + "\n\n[Cut: the answer is too long. Ask for less with filters or paging.]";

            return response.IsSuccessStatusCode
                ? (true, text == "" ? "Done." : text)
                : (false, $"{(int)response.StatusCode} {response.ReasonPhrase}\n{text}");
        }

        private static StringContent? JsonBody(JsonNode? body)
        {
            if (body is null) return null;

            // Sometimes the body arrives as text that holds the JSON.
            var json = body is JsonValue value && value.TryGetValue<string>(out var text) && text.TrimStart() is ['{' or '[', ..]
                ? text
                : body.ToJsonString();
            return new StringContent(json, Encoding.UTF8, "application/json");
        }

        private static MultipartFormDataContent Form(JsonNode? fields, IReadOnlyList<string> files)
        {
            var form = new MultipartFormDataContent();
            foreach (var (name, value) in fields as JsonObject ?? [])
            {
                if (value is not null)
                    form.Add(new StringContent(value.ToString()), name);
            }

            foreach (var path in files)
            {
                var file = new StreamContent(File.OpenRead(path));
                file.Headers.ContentType = new MediaTypeHeaderValue(ContentType(path));
                form.Add(file, "Files", Path.GetFileName(path));
            }
            return form;
        }

        private static string ContentType(string path) => Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".txt" => "text/plain",
            _ => "application/octet-stream"
        };

        private static async Task<string> SaveAsync(HttpResponseMessage response)
        {
            var header = response.Content.Headers.ContentDisposition;
            var name = Path.GetFileName((header?.FileNameStar ?? header?.FileName ?? "").Trim('"'));
            if (name == "") name = "marilog-file";

            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            Directory.CreateDirectory(folder);

            // Never over an existing file: "invoice (2).pdf".
            var path = Path.Combine(folder, name);
            for (var i = 2; File.Exists(path); i++)
                path = Path.Combine(folder, $"{Path.GetFileNameWithoutExtension(name)} ({i}){Path.GetExtension(name)}");

            await using var file = File.Create(path);
            await response.Content.CopyToAsync(file);
            return path;
        }

        public void Dispose() => _http.Dispose();
    }
}
