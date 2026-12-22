using System.Text.Json.Nodes;

namespace Marilog.Claude
{
    /// <summary>The two tools Claude sees: read how the API works, and use it.</summary>
    public static class Tools
    {
        public const string Instructions =
            """
            Marilog is the company's maritime ERP: documents (invoices), payments, SWIFT transfers, vessels, voyages, laytime, crew, companies, certificates.
            You work in it through its API, as the signed-in user and with that user's permissions.
            - Before using an endpoint for the first time, read it with api_docs. Never guess a path or a field.
            - Records point to each other by id. Find the id by searching for the name; if there is no clear match, ask the user.
            - Answers leave out empty fields: a field in api_docs that is missing from an answer is null or an empty list.
            - Prefer filters and paging (page, pageSize) to reading everything.
            - A saved SWIFT transfer can't be edited, so be sure of its companies, amount and currency first.
            - Speak to the user in their language, with names rather than ids or technical terms.
            """;

        public static JsonArray List() => JsonNode.Parse(
            """
            [
              {
                "name": "api_docs",
                "title": "Read how Marilog works",
                "description": "Describes Marilog's API. Without search: its areas. With an area (\"documents\"): its endpoints. With one endpoint (\"POST api/documents\"): every field.",
                "inputSchema": {
                  "type": "object",
                  "properties": {
                    "search": { "type": "string", "description": "Words from the path, or one endpoint with its method." }
                  }
                },
                "annotations": { "readOnlyHint": true, "openWorldHint": false }
              },
              {
                "name": "api_call",
                "title": "Work in Marilog",
                "description": "Sends one request to Marilog's API and returns the answer. A file in the answer is saved in the user's Downloads folder.",
                "inputSchema": {
                  "type": "object",
                  "properties": {
                    "method": { "type": "string", "enum": ["GET", "POST", "PUT", "PATCH", "DELETE"] },
                    "path": { "type": "string", "description": "With its query string, e.g. api/vessels?page=1&pageSize=20" },
                    "body": { "description": "The JSON body. With files: the other form fields, as an object." },
                    "files": { "type": "array", "items": { "type": "string" }, "description": "Full paths of files on the user's computer to upload." }
                  },
                  "required": ["method", "path"]
                },
                "annotations": { "readOnlyHint": false, "destructiveHint": true, "openWorldHint": false }
              }
            ]
            """)!.AsArray();

        public static async Task<JsonObject> CallAsync(JsonObject? call, MarilogApi marilog)
        {
            var arguments = call?["arguments"] as JsonObject ?? [];
            try
            {
                var (ok, text) = call?["name"]?.GetValue<string>() switch
                {
                    "api_docs" => await marilog.SendAsync("GET",
                        $"api/claude/docs?search={Uri.EscapeDataString(arguments["search"]?.GetValue<string>() ?? "")}"),
                    "api_call" => await marilog.SendAsync(
                        arguments["method"]?.GetValue<string>() ?? "GET",
                        arguments["path"]?.GetValue<string>() ?? "",
                        arguments["body"],
                        (arguments["files"] as JsonArray)?.Select(f => f!.GetValue<string>()).ToList()),
                    _ => (false, "Unknown tool.")
                };
                return Answer(ok, text);
            }
            // Claude reads the reason and can correct the call or tell the user.
            catch (Exception ex)
            {
                return Answer(false, ex.Message);
            }
        }

        private static JsonObject Answer(bool ok, string text) => new()
        {
            ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = text }),
            ["isError"] = !ok
        };
    }
}
