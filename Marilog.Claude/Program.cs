using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Marilog.Claude
{
    /// <summary>
    /// Claude starts this program and talks to it in MCP: one JSON message per line on standard input and output.
    /// The two settings come from the installation in Claude: MARILOG_ADDRESS and MARILOG_KEY.
    /// </summary>
    public static class Program
    {
        private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

        public static async Task Main()
        {
            var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
            using var input = new StreamReader(Console.OpenStandardInput(), utf8);
            await using var output = new StreamWriter(Console.OpenStandardOutput(), utf8) { AutoFlush = true, NewLine = "\n" };

            using var marilog = new MarilogApi(
                Environment.GetEnvironmentVariable("MARILOG_ADDRESS"),
                Environment.GetEnvironmentVariable("MARILOG_KEY"));

            // The first contact: the Connect Claude page then shows that Claude is connected.
            _ = marilog.SendAsync("GET", "api/claude/check");

            while (await input.ReadLineAsync() is { } line)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                var answer = await AnswerAsync(line, marilog);
                if (answer is not null)
                    await output.WriteLineAsync(answer.ToJsonString(Json));
            }
        }

        private static async Task<JsonObject?> AnswerAsync(string line, MarilogApi marilog)
        {
            JsonObject? message;
            try
            {
                message = JsonNode.Parse(line) as JsonObject;
            }
            catch (JsonException)
            {
                return Error(null, -32700, "Not valid JSON.");
            }

            // A notification has no id and gets no answer.
            if (message?["id"] is not { } id) return null;

            try
            {
                return message["method"]?.GetValue<string>() switch
                {
                    "initialize" => Result(id, Initialize(message["params"]?["protocolVersion"])),
                    "ping" => Result(id, new JsonObject()),
                    "tools/list" => Result(id, new JsonObject { ["tools"] = Tools.List() }),
                    "tools/call" => Result(id, await Tools.CallAsync(message["params"] as JsonObject, marilog)),
                    _ => Error(id, -32601, "Unknown method.")
                };
            }
            catch (Exception ex)
            {
                return Error(id, -32603, ex.Message);
            }
        }

        private static JsonObject Initialize(JsonNode? version) => new()
        {
            ["protocolVersion"] = version?.DeepClone() ?? "2025-06-18",
            ["capabilities"] = new JsonObject { ["tools"] = new JsonObject() },
            ["serverInfo"] = new JsonObject { ["name"] = "marilog", ["title"] = "Marilog", ["version"] = typeof(Program).Assembly.GetName().Version?.ToString(3) },
            ["instructions"] = Tools.Instructions
        };

        private static JsonObject Result(JsonNode id, JsonObject result) => new()
        {
            ["jsonrpc"] = "2.0",
            ["id"] = id.DeepClone(),
            ["result"] = result
        };

        private static JsonObject Error(JsonNode? id, int code, string text) => new()
        {
            ["jsonrpc"] = "2.0",
            ["id"] = id?.DeepClone(),
            ["error"] = new JsonObject { ["code"] = code, ["message"] = text }
        };
    }
}
