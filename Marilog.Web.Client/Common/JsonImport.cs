using System.Text.Json;
using System.Text.Json.Serialization;
using MudBlazor;

namespace Marilog.Web.Client.Common
{
    /// <summary>
    /// Shared helpers for the "Import JSON" dialogs: reading the pasted JSON and
    /// matching names/codes to database ids. Each page owns its entity's rules.
    /// </summary>
    public static class JsonImport
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            NumberHandling = JsonNumberHandling.AllowReadingFromString
        };

        public static DialogOptions DialogOptions => new()
        {
            MaxWidth = MaxWidth.Large,
            FullWidth = true,
            CloseButton = true,
            BackdropClick = false
        };

        /// <summary>
        /// Reads a JSON array. AI replies often wrap it in a ```json block or return a
        /// single object — both are accepted. Invalid JSON throws <see cref="JsonException"/>.
        /// </summary>
        public static List<T> Parse<T>(string json) where T : class
        {
            var text = json.Trim();

            if (text.StartsWith("```", StringComparison.Ordinal))
            {
                var firstLineEnd = text.IndexOf('\n');
                text = firstLineEnd < 0 ? string.Empty : text[(firstLineEnd + 1)..];
                var fence = text.LastIndexOf("```", StringComparison.Ordinal);
                if (fence >= 0) text = text[..fence];
                text = text.Trim();
            }

            if (text.StartsWith('{')) text = $"[{text}]";

            var rows = JsonSerializer.Deserialize<List<T?>>(text, Options) ?? [];
            return rows.Where(r => r is not null).Select(r => r!).ToList();
        }

        /// <summary>Trimmed value, or null when blank.</summary>
        public static string? Clean(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        /// <summary>
        /// Id of the single item whose name/code equals <paramref name="text"/> (case-insensitive).
        /// Blank text returns null without an error — the caller decides whether the field is required.
        /// </summary>
        public static int? Match<T>(IEnumerable<T> items, string? text, string field, List<string> errors,
            Func<T, int> id, params Func<T, string?>[] keys)
        {
            var value = Clean(text);
            if (value is null) return null;

            var ids = items
                .Where(item => keys.Any(key => string.Equals(Clean(key(item)), value, StringComparison.OrdinalIgnoreCase)))
                .Select(id)
                .Distinct()
                .ToList();

            if (ids.Count == 1) return ids[0];

            errors.Add(ids.Count == 0
                ? $"{field} '{value}' not found"
                : $"{field} '{value}' matches more than one record");
            return null;
        }

        /// <summary>
        /// Enum value whose name equals <paramref name="text"/> (case-insensitive).
        /// Blank text returns null without an error.
        /// </summary>
        public static TEnum? MatchEnum<TEnum>(string? text, string field, List<string> errors) where TEnum : struct, Enum
        {
            var value = Clean(text);
            if (value is null) return null;

            if (Enum.TryParse<TEnum>(value, ignoreCase: true, out var result) && Enum.IsDefined(result))
                return result;

            errors.Add($"{field} '{value}' not recognised");
            return null;
        }
        /// <summary>Error when the same key appears more than once in the pasted list.</summary>
        public static void CheckRepeated<T>(IReadOnlyList<T> rows, int index, Func<T, string?> key,
            string field, List<string> errors)
        {
            var value = Clean(key(rows[index]));
            if (value is null) return;

            if (rows.Count(r => string.Equals(Clean(key(r)), value, StringComparison.OrdinalIgnoreCase)) > 1)
                errors.Add($"{field} '{value}' is repeated in this list");
        }

        /// <summary>Error when the key already exists in the database.</summary>
        public static void CheckExisting(IEnumerable<string?> existing, string? value, string field, List<string> errors)
        {
            var v = Clean(value);
            if (v is not null && existing.Any(e => string.Equals(Clean(e), v, StringComparison.OrdinalIgnoreCase)))
                errors.Add($"{field} '{v}' already exists");
        }
    }
}