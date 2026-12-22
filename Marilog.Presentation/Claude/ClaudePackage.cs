using System.Diagnostics;
using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Marilog.Presentation.Claude
{
    /// <summary>
    /// "Marilog for Claude" as one file that Claude installs: a zip (.mcpb) with manifest.json, the icon and the program.
    /// Made on each download, so it already holds this Marilog's address and the user adds only the key.
    /// The program comes from &lt;output&gt;\claude (Marilog.Claude.targets).
    /// </summary>
    public static class ClaudePackage
    {
        public const string FileName = "Marilog-for-Claude.mcpb";
        private const string Exe = "Marilog.Claude.exe";

        private static string Folder => Path.Combine(AppContext.BaseDirectory, "claude");
        private static string ExePath => Path.Combine(Folder, Exe);

        public static bool Exists => File.Exists(ExePath);

        public static async Task<byte[]> CreateAsync(string address, CancellationToken ct = default)
        {
            using var stream = new MemoryStream();
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
            {
                await using (var manifest = zip.CreateEntry("manifest.json").Open())
                    await JsonSerializer.SerializeAsync(manifest, Manifest(address), cancellationToken: ct);

                await AddAsync(zip, Path.Combine(Folder, "icon.png"), "icon.png", ct);
                await AddAsync(zip, ExePath, $"server/{Exe}", ct);
            }
            return stream.ToArray();
        }

        private static async Task AddAsync(ZipArchive zip, string path, string name, CancellationToken ct)
        {
            // Both files are compressed already.
            await using var entry = zip.CreateEntry(name, CompressionLevel.NoCompression).Open();
            await using var file = File.OpenRead(path);
            await file.CopyToAsync(entry, ct);
        }

        // "1.0.0+commit" → "1.0.0"
        private static string Version =>
            FileVersionInfo.GetVersionInfo(ExePath).ProductVersion?.Split('+')[0] is { Length: > 0 } version ? version : "1.0.0";

        // The format: https://github.com/modelcontextprotocol/mcpb/blob/main/MANIFEST.md
        private static JsonObject Manifest(string address) => new()
        {
            ["manifest_version"] = "0.3",
            ["name"] = "marilog",
            ["display_name"] = "Marilog",
            ["version"] = Version,
            ["description"] = "Lets Claude work in Marilog with your account and your permissions.",
            ["author"] = new JsonObject { ["name"] = "Marilog" },
            ["icon"] = "icon.png",
            ["server"] = new JsonObject
            {
                ["type"] = "binary",
                ["entry_point"] = $"server/{Exe}",
                ["mcp_config"] = new JsonObject
                {
                    ["command"] = "${__dirname}/server/" + Exe,
                    ["args"] = new JsonArray(),
                    ["env"] = new JsonObject
                    {
                        ["MARILOG_ADDRESS"] = "${user_config.address}",
                        ["MARILOG_KEY"] = "${user_config.key}"
                    }
                }
            },
            ["tools"] = new JsonArray(
                new JsonObject { ["name"] = "api_docs", ["description"] = "Read how Marilog works" },
                new JsonObject { ["name"] = "api_call", ["description"] = "Work in Marilog" }),
            ["compatibility"] = new JsonObject { ["platforms"] = new JsonArray("win32") },
            ["user_config"] = new JsonObject
            {
                ["key"] = new JsonObject
                {
                    ["type"] = "string",
                    ["title"] = "Key",
                    ["description"] = "Your key from the Connect Claude page in Marilog.",
                    ["sensitive"] = true,
                    ["required"] = true
                },
                ["address"] = new JsonObject
                {
                    ["type"] = "string",
                    ["title"] = "Marilog address",
                    ["description"] = "Filled in already. Change it only if Marilog moves to another address.",
                    ["required"] = true,
                    ["default"] = address
                }
            }
        };
    }
}
