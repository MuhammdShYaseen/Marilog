using System.Collections;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Marilog.Contracts.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Options;

namespace Marilog.Presentation.Claude
{
    /// <summary>
    /// The API described in short text for Claude. Read from the controllers themselves,
    /// so a new endpoint or field appears here without writing anything.
    ///   no search            → the areas (documents, vessels...) and how many endpoints each has
    ///   "documents"          → its endpoints, with their fields when they are few
    ///   "POST api/documents" → that endpoint with every field
    /// </summary>
    public sealed class ApiDocs(IApiDescriptionGroupCollectionProvider api, IOptions<JsonOptions> json)
    {
        private const int MaxDetailed = 6;
        private const int MaxDepth = 6;

        public string Describe(string? search)
        {
            var endpoints = api.ApiDescriptionGroups.Items
                .SelectMany(g => g.Items)
                .Where(d => d.RelativePath is not null && d.HttpMethod is not null)
                .OrderBy(d => d.RelativePath, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var words = (search ?? "").Split([' ', ','], StringSplitOptions.RemoveEmptyEntries).ToList();
            if (words.Count == 0) return Areas(endpoints);

            if (words.Count > 1 && endpoints.Any(e => Same(e.HttpMethod!, words[0])))
            {
                endpoints = endpoints.Where(e => Same(e.HttpMethod!, words[0])).ToList();
                words.RemoveAt(0);
            }

            var exact = words.Count == 1
                ? endpoints.Where(e => Same(e.RelativePath!, words[0].Trim('/'))).ToList()
                : [];
            var found = exact.Count > 0
                ? exact
                : endpoints.Where(e => words.All(w => Plain(e.RelativePath!).Contains(Plain(w)))).ToList();

            if (found.Count == 0)
                return $"No endpoint matches '{search}'.\n\n{Areas(api.ApiDescriptionGroups.Items.SelectMany(g => g.Items).ToList())}";

            // Only laytime found: the entry rules with the area, a pointer to them with one endpoint.
            var rules = !found.All(e => LaytimeEntryRules.AppliesTo(e.RelativePath!)) ? ""
                : "\n\n" + (exact.Count > 0 ? LaytimeEntryRules.Pointer : LaytimeEntryRules.Text);

            if (found.Count > MaxDetailed)
                return string.Join('\n', found.Select(Line))
                       + "\n\nFor the fields, search one endpoint, e.g. \"POST api/documents\"."
                       + rules;

            var writer = new TypeWriter(json.Value.JsonSerializerOptions);
            return string.Join("\n\n", found.Select(e => Details(e, writer))) + rules;
        }

        // ── Text of one endpoint ──────────────────────────────────────────────────────

        private static string Areas(IEnumerable<ApiDescription> endpoints)
            => "Areas (number of endpoints):\n" + string.Join('\n', endpoints
                .Where(e => e.RelativePath is not null)
                .GroupBy(e => string.Join('/', e.RelativePath!.Split('/').Take(2)), StringComparer.OrdinalIgnoreCase)
                .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
                .Select(g => $"{g.Key} ({g.Count()})"));

        private static string Line(ApiDescription e)
        {
            var query = e.ParameterDescriptions.Where(p => p.Source == BindingSource.Query).Select(p => p.Name).ToList();
            return $"{e.HttpMethod} {e.RelativePath}" + (query.Count > 0 ? $" ?{string.Join('&', query)}" : "");
        }

        private static string Details(ApiDescription e, TypeWriter writer)
        {
            var text = new StringBuilder($"{e.HttpMethod} {e.RelativePath}");

            foreach (var (source, title) in new[]
                     {
                         (BindingSource.Path, "path"), (BindingSource.Query, "query"),
                         (BindingSource.Form, "form"), (BindingSource.FormFile, "form")
                     })
            {
                foreach (var p in e.ParameterDescriptions.Where(p => p.Source == source))
                    text.Append($"\n  {title} {p.Name}: {writer.Write(p.Type)}{(p.IsRequired ? " (required)" : "")}");
            }

            var body = e.ParameterDescriptions.FirstOrDefault(p => p.Source == BindingSource.Body);
            if (body is not null)
                text.Append($"\n  body: {writer.Write(body.Type)}");

            var result = e.SupportedResponseTypes.FirstOrDefault(r => r.StatusCode is >= 200 and < 300)?.Type;
            if (result is not null && result != typeof(void))
                text.Append($"\n  returns: {writer.Write(Unwrap(result))}");

            return text.ToString();
        }

        // Answers come as { success, data, message }: only "data" is worth describing.
        private static Type Unwrap(Type type)
            => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ApiResponse<>)
                ? type.GetGenericArguments()[0]
                : type;

        // "swift-transfers" also finds "SwiftTransfers".
        private static string Plain(string path) => path.Trim('/').Replace("-", "").ToLowerInvariant();

        private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        // ── Fields, with the names and rules of the JSON itself ─────────────────────────

        // Each class and enum is written in full once per answer, then by name.
        private sealed class TypeWriter(JsonSerializerOptions options)
        {
            private readonly HashSet<Type> _written = [];

            public string Write(Type? type, int depth = 0)
            {
                if (type is null) return "any";

                if (Nullable.GetUnderlyingType(type) is { } inner) return Write(inner, depth) + "?";
                if (type.IsEnum) return Enum(type);
                if (Simple(type) is { } simple) return simple;

                if (typeof(IFormFile).IsAssignableFrom(type)) return "file";
                if (Dictionary(type) is { } value) return $"{{ key: {Write(value, depth + 1)} }}";
                if (Element(type) is { } element) return $"[{Write(element, depth)}]";

                return Object(type, depth);
            }

            private string Object(Type type, int depth)
            {
                if (depth >= MaxDepth || !_written.Add(type)) return Name(type);

                JsonTypeInfo info;
                try
                {
                    info = options.GetTypeInfo(type);
                }
                catch (Exception ex) when (ex is NotSupportedException or InvalidOperationException)
                {
                    return Name(type);
                }

                if (info.Kind != JsonTypeInfoKind.Object || info.Properties.Count == 0) return Name(type);

                var fields = info.Properties.Select(p =>
                {
                    var optional = !p.PropertyType.IsValueType && (p.IsGetNullable || p.IsSetNullable);
                    return $"{p.Name}: {Write(p.PropertyType, depth + 1)}{(optional ? "?" : "")}{(p.IsRequired ? " (required)" : "")}";
                });
                return $"{Name(type)} {{ {string.Join(", ", fields)} }}";
            }

            private string Enum(Type type)
                => _written.Add(type)
                    ? $"{type.Name}({string.Join(", ", System.Enum.GetValues(type).Cast<object>()
                        .Select(v => $"{Convert.ToInt64(v)}={v}"))})"
                    : type.Name;

            private static string? Simple(Type type)
                => type == typeof(string) ? "string"
                 : type == typeof(bool) ? "bool"
                 : type == typeof(int) || type == typeof(long) || type == typeof(short) || type == typeof(byte) ? "int"
                 : type == typeof(decimal) || type == typeof(double) || type == typeof(float) ? "number"
                 : type == typeof(DateTime) || type == typeof(DateTimeOffset) ? "datetime"
                 : type == typeof(DateOnly) ? "date"
                 : type == typeof(TimeOnly) || type == typeof(TimeSpan) ? "time"
                 : type == typeof(Guid) ? "guid"
                 : type == typeof(byte[]) ? "base64"
                 : type == typeof(object) ? "any"
                 : null;

            private static Type? Dictionary(Type type) => Interface(type, typeof(IDictionary<,>), 1)
                                                          ?? Interface(type, typeof(IReadOnlyDictionary<,>), 1);

            private static Type? Element(Type type)
                => type.IsArray ? type.GetElementType()
                 : typeof(IEnumerable).IsAssignableFrom(type) ? Interface(type, typeof(IEnumerable<>), 0)
                 : null;

            private static Type? Interface(Type type, Type open, int argument)
                => type.GetInterfaces().Prepend(type)
                    .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == open)
                    ?.GetGenericArguments()[argument];

            // PagedResponse<DocumentResponse>, not PagedResponse`1.
            private static string Name(Type type)
                => type.IsGenericType
                    ? $"{type.Name.Split('`')[0]}<{string.Join(", ", type.GetGenericArguments().Select(Name))}>"
                    : type.Name;
        }
    }
}
