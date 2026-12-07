using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.FrontendServices;
using Marilog.Domain.Entities.Frontend;
using Marilog.Domain.Entities.SystemEntities;
using Marilog.Infrastructure.DataAccess.ContextDb;
using Marilog.Kernel.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Marilog.Infrastructure.Helpers.Seeding
{
    /// <summary>
    /// Reference data shipped with Marilog in Resources/SeedData/*.json.
    /// SeedAsync: fills each table from its file only while the table is still empty.
    /// ExportAsync: writes the same files from the current database (developer tool).
    /// </summary>
    public static class DataSeeder
    {
        private const string CountriesFile = "countries.json";
        private const string CurrenciesFile = "currencies.json";
        private const string PortsFile = "ports.json";
        private const string BanksFile = "banks.json";
        private const string RanksFile = "ranks.json";
        private const string DocumentTypesFile = "document-types.json";
        private const string VesselTypesFile = "vessel-types.json";
        private const string CargoTypesFile = "cargo-types.json";
        private const string ContractTypesFile = "contract-types.json";
        private const string ContractRolesFile = "contract-roles.json";
        private const string ThemesFile = "themes.json";
        private const string NavigationFile = "navigation.json";

        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
        {
            WriteIndented = true,
            AllowTrailingCommas = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            Converters = { new JsonStringEnumConverter() }
        };

        public static string Folder(string contentRootPath) =>
            Path.Combine(contentRootPath, "Resources", "SeedData");

        // ── Seed ─────────────────────────────────────────────────────────────

        public static async Task SeedAsync(IServiceProvider services, string folder, CancellationToken ct = default)
        {
            var db = services.GetRequiredService<MarilogContext>();
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DataSeeder));

            if (!Directory.Exists(folder))
            {
                logger.LogWarning("Seed folder '{Folder}' not found. No reference data was added.", folder);
                return;
            }

            // Countries first: ports and banks find their country by code.
            await FillAsync<Country, CodeNameRow>(db, logger, folder, CountriesFile,
                r => Country.Create(r.Code, r.Name), ct);

            var countryIds = await db.Set<Country>().AsNoTracking()
                .ToDictionaryAsync(c => c.CountryCode, c => c.Id, StringComparer.OrdinalIgnoreCase, ct);

            await FillAsync<Currency, CurrencyRow>(db, logger, folder, CurrenciesFile,
                r => Currency.Create(r.Code, r.Name, r.ExchangeRate, r.Symbol), ct);

            await FillAsync<Port, PortRow>(db, logger, folder, PortsFile,
                r => Port.Create(r.Code, r.Name, CountryId(countryIds, r.Country)), ct);

            await FillBanksAsync(db, logger, folder, countryIds, ct);

            await FillAsync<Rank, RankRow>(db, logger, folder, RanksFile,
                r => Rank.Create(r.Code, r.Name, r.Department), ct);

            await FillAsync<DocumentType, CodeNameRow>(db, logger, folder, DocumentTypesFile,
                r => DocumentType.Create(r.Code, r.Name, r.SortOrder ?? 0), ct);

            await FillAsync<VesselType, CodeNameRow>(db, logger, folder, VesselTypesFile,
                r => VesselType.Create(r.Code, r.Name, r.SortOrder ?? 0), ct);

            await FillAsync<CargoType, CargoTypeRow>(db, logger, folder, CargoTypesFile,
                r => CargoType.Create(r.Code, r.Name, r.Category, r.DefaultUnit, r.SortOrder), ct);

            await FillAsync<ContractType, CodeNameRow>(db, logger, folder, ContractTypesFile,
                r => ContractType.Create(r.Code, r.Name, r.SortOrder ?? 0), ct);

            await FillAsync<Domain.Entities.SystemEntities.ContractRole, CodeNameRow>(db, logger, folder, ContractRolesFile,
                r => Domain.Entities.SystemEntities.ContractRole.Create(r.Code, r.Name, r.SortOrder ?? 0), ct);

            await FillAsync<AppTheme, ThemeRow>(db, logger, folder, ThemesFile,
                r => AppTheme.Create(r.ThemeName, r.ThemeKey, r.IsDefault, r.PrimaryColor, r.SecondaryColor,
                    r.AppBarColor, r.BackgroundColor, r.SurfaceColor, r.ErrorColor, r.SuccessColor,
                    r.WarningColor, r.FontFamily, r.BaseFontSize, r.IsDarkMode), ct);

            await FillNavigationAsync(services, db, logger, folder, ct);
        }

        // One table from one file, only while the table is empty (soft-deleted rows count as data).
        // A bad file is logged and skipped so the API still starts.
        private static async Task FillAsync<TEntity, TRow>(MarilogContext db, ILogger logger, string folder,
            string file, Func<TRow, TEntity> create, CancellationToken ct) where TEntity : class
        {
            try
            {
                if (await db.Set<TEntity>().IgnoreQueryFilters().AnyAsync(ct)) return;

                var rows = await ReadAsync<TRow>(folder, file, ct);
                if (rows.Count == 0) return;

                db.Set<TEntity>().AddRange(rows.Select(create).ToList());
                await db.SaveChangesAsync(ct);
                logger.LogInformation("Seeded {Count} row(s) from {File}.", rows.Count, file);
            }
            catch (Exception ex)
            {
                db.ChangeTracker.Clear();
                logger.LogError(ex, "Seeding from {File} failed. The table was left empty.", file);
            }
        }

        // Head banks are saved before their branches, so each branch gets its parent's id.
        // One transaction: the banks table ends up either complete or empty.
        private static async Task FillBanksAsync(MarilogContext db, ILogger logger, string folder,
            Dictionary<string, int> countryIds, CancellationToken ct)
        {
            try
            {
                if (await db.Set<Bank>().IgnoreQueryFilters().AnyAsync(ct)) return;

                var rows = await ReadAsync<BankRow>(folder, BanksFile, ct);
                if (rows.Count == 0) return;

                var strategy = db.Database.CreateExecutionStrategy();
                await strategy.ExecuteAsync(async () =>
                {
                    await using var tx = await db.Database.BeginTransactionAsync(ct);

                    var idByName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                    var pending = rows.ToList();
                    var added = 0;

                    while (pending.Count > 0)
                    {
                        var ready = pending
                            .Where(r => Blank(r.ParentBank) is not { } p || idByName.ContainsKey(p))
                            .ToList();
                        if (ready.Count == 0) break;

                        var batch = new List<(string Name, Bank Bank)>();
                        foreach (var r in ready)
                        {
                            if (CountryId(countryIds, r.Country) is not int countryId)
                            {
                                logger.LogWarning("Bank '{Bank}' skipped: country '{Country}' not found.", r.Name, r.Country);
                                continue;
                            }

                            int? parentId = Blank(r.ParentBank) is { } parentName ? idByName[parentName] : null;
                            var bank = Bank.Create(r.Name.Trim(), r.ShortName, r.LegalName, parentId, r.SwiftBic,
                                r.BranchCode, r.ClearingCode, r.NationalBankCode, countryId,
                                r.City, r.Address, r.Website, r.Notes);

                            db.Set<Bank>().Add(bank);
                            batch.Add((r.Name.Trim(), bank));
                        }

                        await db.SaveChangesAsync(ct);
                        foreach (var (name, bank) in batch)
                            idByName.TryAdd(name, bank.Id);

                        added += batch.Count;
                        pending = pending.Except(ready).ToList();
                    }

                    if (pending.Count > 0)
                        logger.LogWarning("{Count} bank branch(es) skipped: parent bank not found.", pending.Count);

                    await tx.CommitAsync(ct);
                    logger.LogInformation("Seeded {Count} row(s) from {File}.", added, BanksFile);
                });
            }
            catch (Exception ex)
            {
                db.ChangeTracker.Clear();
                logger.LogError(ex, "Seeding from {File} failed. The table was left empty.", BanksFile);
            }
        }

        // Same file format as the Export button in the navigation designer.
        private static async Task FillNavigationAsync(IServiceProvider services, MarilogContext db, ILogger logger,
            string folder, CancellationToken ct)
        {
            try
            {
                if (await db.Set<NavItem>().IgnoreQueryFilters().AnyAsync(ct)) return;

                var items = await ReadAsync<NavItemExport>(folder, NavigationFile, ct);
                if (items.Count == 0) return;

                await services.GetRequiredService<INavigationService>().ImportAsync(items, ct);
                logger.LogInformation("Seeded the navigation menu from {File}.", NavigationFile);
            }
            catch (Exception ex)
            {
                db.ChangeTracker.Clear();
                logger.LogError(ex, "Seeding from {File} failed. The menu was left empty.", NavigationFile);
            }
        }

        // ── Export ───────────────────────────────────────────────────────────

        public static async Task ExportAsync(IServiceProvider services, string folder, CancellationToken ct = default)
        {
            var db = services.GetRequiredService<MarilogContext>();
            Directory.CreateDirectory(folder);

            await WriteAsync(folder, CountriesFile, await db.Set<Country>().AsNoTracking()
                .Where(x => x.IsActive).OrderBy(x => x.CountryCode)
                .Select(x => new CodeNameRow { Code = x.CountryCode, Name = x.CountryName })
                .ToListAsync(ct), ct);

            await WriteAsync(folder, CurrenciesFile, await db.Set<Currency>().AsNoTracking()
                .Where(x => x.IsActive).OrderBy(x => x.CurrencyCode)
                .Select(x => new CurrencyRow { Code = x.CurrencyCode, Name = x.CurrencyName, Symbol = x.Symbol, ExchangeRate = x.ExchangeRate })
                .ToListAsync(ct), ct);

            await WriteAsync(folder, PortsFile, await db.Set<Port>().AsNoTracking()
                .Where(x => x.IsActive).OrderBy(x => x.PortCode)
                .Select(x => new PortRow { Code = x.PortCode, Name = x.PortName, Country = x.Country != null ? x.Country.CountryCode : null })
                .ToListAsync(ct), ct);

            await WriteAsync(folder, BanksFile, await db.Set<Bank>().AsNoTracking()
                .Where(x => x.IsActive).OrderBy(x => x.Name)
                .Select(x => new BankRow
                {
                    Name = x.Name,
                    ShortName = x.ShortName,
                    LegalName = x.LegalName,
                    ParentBank = x.ParentBank != null ? x.ParentBank.Name : null,
                    SwiftBic = x.SwiftBic,
                    BranchCode = x.BranchCode,
                    ClearingCode = x.ClearingCode,
                    NationalBankCode = x.NationalBankCode,
                    Country = x.Country.CountryCode,
                    City = x.City,
                    Address = x.Address,
                    Website = x.Website,
                    Notes = x.Notes
                })
                .ToListAsync(ct), ct);

            await WriteAsync(folder, RanksFile, await db.Set<Rank>().AsNoTracking()
                .Where(x => x.IsActive).OrderBy(x => x.Department).ThenBy(x => x.RankCode)
                .Select(x => new RankRow { Code = x.RankCode, Name = x.RankName, Department = x.Department })
                .ToListAsync(ct), ct);

            await WriteAsync(folder, DocumentTypesFile, await db.Set<DocumentType>().AsNoTracking()
                .Where(x => x.IsActive).OrderBy(x => x.SortOrder).ThenBy(x => x.Code)
                .Select(x => new CodeNameRow { Code = x.Code, Name = x.Name, SortOrder = x.SortOrder })
                .ToListAsync(ct), ct);

            await WriteAsync(folder, VesselTypesFile, await db.Set<VesselType>().AsNoTracking()
                .Where(x => x.IsActive).OrderBy(x => x.SortOrder).ThenBy(x => x.Code)
                .Select(x => new CodeNameRow { Code = x.Code, Name = x.Name, SortOrder = x.SortOrder })
                .ToListAsync(ct), ct);

            await WriteAsync(folder, CargoTypesFile, await db.Set<CargoType>().AsNoTracking()
                .Where(x => x.IsActive).OrderBy(x => x.SortOrder).ThenBy(x => x.Code)
                .Select(x => new CargoTypeRow { Code = x.Code, Name = x.Name, Category = x.Category, DefaultUnit = x.DefaultUnit, SortOrder = x.SortOrder })
                .ToListAsync(ct), ct);

            await WriteAsync(folder, ContractTypesFile, await db.Set<ContractType>().AsNoTracking()
                .Where(x => x.IsActive).OrderBy(x => x.SortOrder).ThenBy(x => x.Code)
                .Select(x => new CodeNameRow { Code = x.Code, Name = x.Name, SortOrder = x.SortOrder })
                .ToListAsync(ct), ct);

            await WriteAsync(folder, ContractRolesFile, await db.Set<Domain.Entities.SystemEntities.ContractRole>().AsNoTracking()
                .Where(x => x.IsActive).OrderBy(x => x.SortOrder).ThenBy(x => x.Code)
                .Select(x => new CodeNameRow { Code = x.Code, Name = x.Name, SortOrder = x.SortOrder })
                .ToListAsync(ct), ct);

            await WriteAsync(folder, ThemesFile, await db.Set<AppTheme>().AsNoTracking()
                .Where(x => x.IsActive).OrderBy(x => x.ThemeName)
                .Select(x => new ThemeRow
                {
                    ThemeName = x.ThemeName,
                    ThemeKey = x.ThemeKey,
                    IsDefault = x.IsDefault,
                    PrimaryColor = x.PrimaryColor,
                    SecondaryColor = x.SecondaryColor,
                    AppBarColor = x.AppBarColor,
                    BackgroundColor = x.BackgroundColor,
                    SurfaceColor = x.SurfaceColor,
                    ErrorColor = x.ErrorColor,
                    SuccessColor = x.SuccessColor,
                    WarningColor = x.WarningColor,
                    FontFamily = x.FontFamily,
                    BaseFontSize = x.BaseFontSize,
                    IsDarkMode = x.IsDarkMode
                })
                .ToListAsync(ct), ct);

            await WriteAsync(folder, NavigationFile,
                await services.GetRequiredService<INavigationService>().ExportAsync(ct), ct);
        }

        // ── Helpers ──────────────────────────────────────────────────────────

        private static async Task<List<TRow>> ReadAsync<TRow>(string folder, string file, CancellationToken ct)
        {
            var path = Path.Combine(folder, file);
            if (!File.Exists(path)) return [];

            await using var stream = File.OpenRead(path);
            return await JsonSerializer.DeserializeAsync<List<TRow>>(stream, Json, ct) ?? [];
        }

        private static async Task WriteAsync<TRow>(string folder, string file, List<TRow> rows, CancellationToken ct)
        {
            await using var stream = File.Create(Path.Combine(folder, file));
            await JsonSerializer.SerializeAsync(stream, rows, Json, ct);
        }

        private static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

        private static int? CountryId(Dictionary<string, int> ids, string? code) =>
            Blank(code) is { } c && ids.TryGetValue(c, out var id) ? id : null;

        // ── File rows (natural keys instead of ids) ──────────────────────────

        private sealed class CodeNameRow
        {
            public string Code { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
            public int? SortOrder { get; set; }
        }

        private sealed class CurrencyRow
        {
            public string Code { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
            public string? Symbol { get; set; }
            public decimal ExchangeRate { get; set; }
        }

        private sealed class PortRow
        {
            public string Code { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
            public string? Country { get; set; }
        }

        private sealed class RankRow
        {
            public string Code { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
            public Department Department { get; set; }
        }

        private sealed class CargoTypeRow
        {
            public string Code { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
            public CargoCategory Category { get; set; }
            public CargoUnit DefaultUnit { get; set; }
            public int SortOrder { get; set; }
        }

        private sealed class BankRow
        {
            public string Name { get; set; } = string.Empty;
            public string? ShortName { get; set; }
            public string? LegalName { get; set; }
            public string? ParentBank { get; set; }
            public string? SwiftBic { get; set; }
            public string? BranchCode { get; set; }
            public string? ClearingCode { get; set; }
            public string? NationalBankCode { get; set; }
            public string Country { get; set; } = string.Empty;
            public string? City { get; set; }
            public string? Address { get; set; }
            public string? Website { get; set; }
            public string? Notes { get; set; }
        }

        private sealed class ThemeRow
        {
            public string ThemeName { get; set; } = string.Empty;
            public string ThemeKey { get; set; } = string.Empty;
            public bool IsDefault { get; set; }
            public string PrimaryColor { get; set; } = string.Empty;
            public string SecondaryColor { get; set; } = string.Empty;
            public string AppBarColor { get; set; } = string.Empty;
            public string BackgroundColor { get; set; } = string.Empty;
            public string SurfaceColor { get; set; } = string.Empty;
            public string ErrorColor { get; set; } = string.Empty;
            public string SuccessColor { get; set; } = string.Empty;
            public string WarningColor { get; set; } = string.Empty;
            public string FontFamily { get; set; } = string.Empty;
            public string BaseFontSize { get; set; } = string.Empty;
            public bool IsDarkMode { get; set; }
        }
    }
}