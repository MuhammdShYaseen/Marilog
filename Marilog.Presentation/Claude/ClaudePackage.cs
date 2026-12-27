using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Marilog.Presentation.Claude
{
    /// <summary>
    /// "Marilog for Claude" as one file that Claude installs: a zip (.mcpb) with manifest.json, the icon and the program.
    /// The same file works on Windows, macOS and Linux: the program is JavaScript, and Claude brings Node with it.
    /// Made on each download, so it already holds this Marilog's address and the user adds only the key.
    /// The program and the icon are in this assembly (Marilog.Claude\index.js and icon.png, see the csproj).
    /// </summary>
    public static class ClaudePackage
    {
        public const string FileName = "Marilog-for-Claude.mcpb";

        /// <summary>Raise it with every change to index.js or the manifest, so Claude sees the file as an update.</summary>
        private const string Version = "1.2.0";

        private const string Program = "server/index.js";

        public static async Task<byte[]> CreateAsync(string address, CancellationToken ct = default)
        {
            using var stream = new MemoryStream();
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
            {
                await using (var manifest = zip.CreateEntry("manifest.json").Open())
                    await JsonSerializer.SerializeAsync(manifest, Manifest(address), cancellationToken: ct);

                await AddAsync(zip, "icon.png", "icon.png", ct);
                await AddAsync(zip, "index.js", Program, ct);
            }
            return stream.ToArray();
        }

        private static async Task AddAsync(ZipArchive zip, string resource, string name, CancellationToken ct)
        {
            await using var entry = zip.CreateEntry(name).Open();
            await using var file = typeof(ClaudePackage).Assembly.GetManifestResourceStream($"claude/{resource}")
                ?? throw new InvalidOperationException($"claude/{resource} is not in this build.");
            await file.CopyToAsync(entry, ct);
        }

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
                ["type"] = "node",
                ["entry_point"] = Program,
                ["mcp_config"] = new JsonObject
                {
                    ["command"] = "node",
                    ["args"] = new JsonArray("${__dirname}/" + Program),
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
            ["compatibility"] = new JsonObject
            {
                ["platforms"] = new JsonArray("win32", "darwin", "linux"),
                ["runtimes"] = new JsonObject { ["node"] = ">=18.0.0" }
            },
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
