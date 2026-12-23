using Marilog.Application.Interfaces.Services.Laytime;
using Marilog.Application.Services.ApplicationServices.LaytimeServices.LaytimeHelppers;
using Marilog.Domain.Entities.LaytimeEntities;
using Marilog.Domain.ValueObjects.Laytime;
using Marilog.Kernel.Enums;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Document = QuestPDF.Fluent.Document;

namespace Marilog.Infrastructure.Services.Qpdf
{
    // ═══════════════════════════════════════════════════════════════════════
    //  LAYTIME REPORTS — Summary, Detailed, Delays.
    //  Same building blocks as every other report. Every figure comes from the
    //  saved calculation (segments and result); nothing is recalculated here.
    // ═══════════════════════════════════════════════════════════════════════
    public partial class PdfFileGeneratorService : ILaytimePdfCreator
    {
        private const string DateTimeFormat = "dd MMM yyyy HH:mm";

        public byte[] GenerateLaytimeSummaryPdf(LaytimeCalculation calculation, CharterTerms charterTerms, LaytimeReportHeader header)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            return Document.Create(container =>
                LaytimePage(container, PageSizes.A4, "Laytime Summary", col => LaytimeSummaryContent(col, calculation, charterTerms, header))
            ).GeneratePdf();
        }

        public byte[] GenerateLaytimeDetailedPdf(LaytimeCalculation calculation, CharterTerms charterTerms, LaytimeReportHeader header)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            return Document.Create(container =>
            {
                LaytimePage(container, PageSizes.A4, "Laytime Statement", col => LaytimeSummaryContent(col, calculation, charterTerms, header));

                LaytimePage(container, PageSizes.A4.Landscape(), "Laytime Statement — Detail", col =>
                {
                    TimeSheetSection(col, calculation);
                    SofEventsSection(col, calculation);
                    LaytimeExceptionsSection(col, calculation);
                });
            }).GeneratePdf();
        }

        public byte[] GenerateLaytimeDelayPdf(LaytimeCalculation calculation, CharterTerms charterTerms, LaytimeReportHeader header)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            // Periods that did not count in full, as in the Excel version.
            var delays = calculation.Segments
                .Where(s => s.ImpactType != LaytimeImpactType.FullCount)
                .OrderBy(s => s.From)
                .ToList();

            return Document.Create(container =>
                LaytimePage(container, PageSizes.A4, "Laytime Delay Report", col =>
                {
                    LaytimeHeaderBlock(col, calculation, header);

                    if (calculation.Result is null)
                    {
                        col.Item().Element(c => NoteLine(c, NotComputed));
                        return;
                    }

                    if (delays.Count == 0)
                    {
                        col.Item().Element(c => NoteLine(c, "No delays: every period counted in full."));
                        return;
                    }

                    var total = Sum(delays, s => s.Duration);
                    var counted = Sum(delays, s => s.CountedDuration);

                    col.Item().Row(row =>
                    {
                        row.Spacing(8);
                        KpiTile(row.RelativeItem(), "Periods", delays.Count.ToString(), null, Az.Primary);
                        KpiTile(row.RelativeItem(), "Total delay", Time(total), null, Az.Primary);
                        KpiTile(row.RelativeItem(), "Not counted", Time(total - counted), "excluded from laytime", Az.Success);
                        KpiTile(row.RelativeItem(), "Counted", Time(counted), "pro rata share", Az.Warning);
                    });

                    // ── By reason ─────────────────────────────────────────────
                    col.Item().Element(SectionTitle("By Reason"));
                    col.Item().Element(c => BuildTable(c,
                        headers: ["Reason", "Periods", "Duration", "Counted", "Not counted"],
                        rows: delays
                            .GroupBy(Reason)
                            .OrderByDescending(g => Sum(g, s => s.Duration))
                            .Select(g => new string?[]
                            {
                                g.Key,
                                g.Count().ToString(),
                                Time(Sum(g, s => s.Duration)),
                                Time(Sum(g, s => s.CountedDuration)),
                                Time(Sum(g, s => s.Duration - s.CountedDuration)),
                            }).ToList(),
                        rightAlignedColumns: [1, 2, 3, 4],
                        columnWidths: [4f, 1f, 1.5f, 1.5f, 1.5f]
                    ));

                    // ── Every period ──────────────────────────────────────────
                    var rows = delays.Select(s => new string?[]
                    {
                        s.From.ToString(DateTimeFormat),
                        s.To.ToString(DateTimeFormat),
                        Reason(s),
                        Treatment(s.ImpactType, s.Factor),
                        Time(s.Duration),
                        Time(s.CountedDuration),
                    }).ToList();
                    rows.Add(["TOTAL", "", "", "", Time(total), Time(counted)]);

                    col.Item().Element(SectionTitle($"Delay Periods ({delays.Count})"));
                    col.Item().Element(c => BuildTable(c,
                        headers: ["From", "To", "Reason", "Treatment", "Duration", "Counted"],
                        rows: rows,
                        rightAlignedColumns: [4, 5],
                        columnWidths: [1.7f, 1.7f, 2.8f, 1.4f, 1.3f, 1.3f]
                    ));
                })
            ).GeneratePdf();
        }

        // ── Page shell ─────────────────────────────────────────────────────
        private static void LaytimePage(IDocumentContainer container, PageSize size, string title, Action<ColumnDescriptor> content)
        {
            container.Page(page =>
            {
                page.Size(size);
                page.Margin(1.4f, Unit.Centimetre);
                page.DefaultTextStyle(x => x.FontSize(9).FontFamily(Az.Font).FontColor(Az.Text));
                page.AddPrintStamp();
                page.Header().Element(ComposeHeader(title, "USD", "CURRENCY"));
                page.Content().PaddingTop(10).Column(col =>
                {
                    col.Spacing(14);
                    content(col);
                });
                page.Footer().Element(ComposeFooter(title, "USD"));
            });
        }

        // ── Vessel, voyage, port, contract ─────────────────────────────────
        private static void LaytimeHeaderBlock(ColumnDescriptor col, LaytimeCalculation calc, LaytimeReportHeader header)
        {
            col.Item().Row(row =>
            {
                row.Spacing(16);
                row.RelativeItem().Component(new FieldBlock("Vessel", header.Vessel, bold: true));
                row.RelativeItem().Component(new FieldBlock("Voyage", header.Voyage, bold: true));
                row.RelativeItem().Component(new FieldBlock("Port", $"{header.Port} ({calc.OperationType})", bold: true));
                row.RelativeItem().Component(new FieldBlock("Contract", header.Contract, bold: true));
            });
        }

        // ── Summary: result first, then how it was reached ─────────────────
        private static void LaytimeSummaryContent(ColumnDescriptor col, LaytimeCalculation calc, CharterTerms charterTerms, LaytimeReportHeader header)
        {
            var terms = charterTerms.LaytimeTerms;
            var operation = calc.OperationType == OperationType.Loading ? terms.Loading : terms.Discharging;

            LaytimeHeaderBlock(col, calc, header);

            if (calc.Result is { } result)
            {
                var balance = Time(Math.Abs(result.BalanceDays));

                col.Item().Row(row =>
                {
                    row.Spacing(8);
                    KpiTile(row.RelativeItem(), "Time allowed", Time(result.AllowedDays), $"{result.AllowedDays:N4} days", Az.Primary);
                    KpiTile(row.RelativeItem(), "Time used", Time(result.UsedDays), $"{result.UsedDays:N4} days", Az.Primary);

                    if (result.IsDemurrage)
                    {
                        KpiTile(row.RelativeItem(), "Time on demurrage", balance, $"{-result.BalanceDays:N4} days", Az.Error);
                        KpiTile(row.RelativeItem(), "Demurrage", $"{result.DemurrageAmount:N2}", "USD", Az.Error);
                    }
                    else
                    {
                        KpiTile(row.RelativeItem(), "Laytime left", balance, $"{result.BalanceDays:N4} days", Az.Success);
                        KpiTile(row.RelativeItem(), "Despatch", $"{result.DespatchAmount:N2}", "USD", Az.Success);
                    }
                });

                col.Item().Text(ResultSentence(calc, charterTerms, balance)).FontSize(10).FontColor(Az.Text);

                // A result can be older than the terms printed under it.
                if (calc.ComputedTermsVersion is { } version && version != charterTerms.TermsVersion)
                    col.Item().Text("Note: the charter terms were changed after this result was computed. The terms below are the current ones.")
                       .FontSize(8).Bold().FontColor(Az.Error);
            }
            else
            {
                col.Item().Element(c => NoteLine(c, NotComputed));
            }

            // ── Key times ──────────────────────────────────────────────────
            col.Item().Element(SectionTitle("Key Times"));
            col.Item().Element(c => KeyValueTable(c,
            [
                ("Time started to count", Moment(calc.LaytimeCommencedAt)),
                ("Laytime expired", calc.Result is not null && calc.LaytimeExpiredAt is null ? "Not expired" : Moment(calc.LaytimeExpiredAt)),
                ("Time stopped counting", Moment(calc.LaytimeCompletedAt)),
                ("Calculation status", calc.Status.ToString()),
            ]));

            // ── Charter terms ──────────────────────────────────────────────
            var rows = new List<(string, string)> { ("Cargo quantity", $"{calc.CargoQuantityMt:N3} MT") };

            if (operation is not null)
            {
                rows.Add(operation.FixedLaytimeHours is { } hours
                    ? ("Laytime allowed", $"{hours:0.##} hours fixed")
                    : ($"{calc.OperationType} rate", $"{operation.RateMtPerDay:N0} MT per day"));
                rows.Add(("Laytime days", Words(operation.CalendarType.ToString())));
                rows.Add(("Weekend", Weekend(operation.CalendarType, terms.RuleOptions)));
                rows.Add(("Notice time", $"{operation.NoticeHours} hours{(operation.UnlessSoonerCommenced ? ", unless sooner commenced" : "")}"));
            }

            if (terms.RuleOptions.TimeReversible)
                rows.Add(("Reversible laytime", "Yes. Time allowed is what is left of the loading and discharging time together"));

            rows.Add(("Demurrage rate", $"{terms.Demurrage.RateUsdPerDay:N2} USD per day pro rata"));
            rows.Add(("Once on demurrage, always on demurrage", terms.Demurrage.OnceOnDemurrageAlwaysOnDemurrage ? "Yes" : "No"));
            rows.Add(("Despatch rate", terms.Despatch is { } despatch
                ? $"{despatch.RateUsdPerDay:N2} USD per day, {(despatch.Basis == DespatchBasis.OnAllTimeSaved ? "on all time saved" : "on working time saved")}"
                : "No despatch in the contract"));

            col.Item().Element(SectionTitle("Charter Terms"));
            col.Item().Element(c => KeyValueTable(c, rows));
        }

        // ── Time sheet: every segment with the running balance ─────────────
        private static void TimeSheetSection(ColumnDescriptor col, LaytimeCalculation calc)
        {
            col.Item().Element(SectionTitle("Time Sheet"));

            if (calc.Result is not { } result)
            {
                col.Item().Element(c => NoteLine(c, NotComputed));
                return;
            }

            var balance = result.AllowedDays;
            var rows = new List<string?[]> { new string?[] { "", "", "", "Laytime allowed", "", "", "", Balance(balance) } };
            var balances = new List<decimal> { balance };
            var expiryShown = false;

            foreach (var s in calc.Segments.OrderBy(s => s.From))
            {
                if (!expiryShown && calc.LaytimeExpiredAt is { } expiredAt && s.From >= expiredAt)
                {
                    rows.Add([expiredAt.ToString("ddd"), expiredAt.ToString(DateTimeFormat), "", "LAYTIME EXPIRED", "", "", "", Balance(balance)]);
                    balances.Add(-1);
                    expiryShown = true;
                }

                balance -= (decimal)s.CountedDuration.Ticks / TimeSpan.TicksPerDay;

                rows.Add(
                [
                    s.From.ToString("ddd"),
                    s.From.ToString(DateTimeFormat),
                    s.To.ToString(DateTimeFormat),
                    Reason(s),
                    Treatment(s.ImpactType, s.Factor),
                    Time(s.Duration),
                    Time(s.CountedDuration),
                    Balance(balance),
                ]);
                balances.Add(balance);
            }

            rows.Add(["", "", "", "TOTAL TIME USED", "", "", Time(result.UsedDays), Balance(result.BalanceDays)]);
            balances.Add(result.BalanceDays);

            col.Item().Element(c => BuildTable(c,
                headers: ["Day", "From", "To", "Reason", "Treatment", "Duration", "Counted", "Balance"],
                rows: rows,
                rightAlignedColumns: [5, 6, 7],
                coloredColumns: new Dictionary<int, (string positive, string negative)> { [7] = (Az.Text, Az.Error) },
                netColumnIndex: 7,
                netValues: balances.Select(b => Math.Round(b * 1440m)).ToList(),
                columnWidths: [0.7f, 1.8f, 1.8f, 3.4f, 1.4f, 1.3f, 1.3f, 1.4f]
            ));
            col.Item().Element(c => NoteLine(c, "Balance = laytime left. A minus sign means time on demurrage."));
        }

        private static void SofEventsSection(ColumnDescriptor col, LaytimeCalculation calc)
        {
            col.Item().Element(SectionTitle($"Statement of Facts ({calc.SofEvents.Count})"));

            if (calc.SofEvents.Count == 0)
            {
                col.Item().Element(c => NoteLine(c, "No events recorded."));
                return;
            }

            col.Item().Element(c => BuildTable(c,
                headers: ["Day", "Time", "Event", "Treatment", "Description"],
                rows: calc.SofEvents.OrderBy(e => e.EventTime).ThenBy(e => e.Id).Select(e => new string?[]
                {
                    e.EventTime.ToString("ddd"),
                    e.EventTime.ToString(DateTimeFormat),
                    Words(e.EventType.ToString()),
                    Treatment(e.ImpactType, e.Factor),
                    e.Description ?? "",
                }).ToList(),
                rightAlignedColumns: [],
                columnWidths: [0.7f, 1.8f, 2.4f, 1.4f, 6.8f]
            ));
        }

        private static void LaytimeExceptionsSection(ColumnDescriptor col, LaytimeCalculation calc)
        {
            if (calc.Exceptions.Count == 0) return;

            col.Item().Element(SectionTitle($"Exceptions ({calc.Exceptions.Count})"));
            col.Item().Element(c => BuildTable(c,
                headers: ["Day", "From", "To", "Type", "Counts at", "Duration", "Notes"],
                rows: calc.Exceptions.OrderBy(e => e.From).Select(e => new string?[]
                {
                    e.From.ToString("ddd"),
                    e.From.ToString(DateTimeFormat),
                    e.To.ToString(DateTimeFormat),
                    Words(e.ExceptionType.ToString()),
                    Percent(e.Factor),
                    Time(e.Duration),
                    e.Notes ?? "",
                }).ToList(),
                rightAlignedColumns: [4, 5],
                columnWidths: [0.7f, 1.8f, 1.8f, 2f, 1f, 1.3f, 4.5f]
            ));
        }

        // ── Two-column label/value table ───────────────────────────────────
        private static void KeyValueTable(IContainer container, List<(string Label, string Value)> rows)
        {
            container.Border(1).BorderColor(Az.Line).Table(table =>
            {
                table.ColumnsDefinition(cols =>
                {
                    cols.RelativeColumn(2);
                    cols.RelativeColumn(4);
                });

                foreach (var (label, value) in rows)
                {
                    table.Cell().BorderBottom(1).BorderColor(Az.Line).PaddingVertical(4).PaddingHorizontal(6)
                         .Text(label).FontSize(8).FontColor(Az.TextMuted);
                    table.Cell().BorderBottom(1).BorderColor(Az.Line).PaddingVertical(4).PaddingHorizontal(6)
                         .Text(value).FontSize(8.5f).FontColor(Az.Text);
                }
            });
        }

        // ── Laytime wording and formatting ─────────────────────────────────
        private const string NotComputed = "Not computed yet: there is no laytime result to show.";

        private static string ResultSentence(LaytimeCalculation calc, CharterTerms charterTerms, string balance)
        {
            var result = calc.Result!;
            var terms = charterTerms.LaytimeTerms;

            if (result.IsDemurrage)
                return $"The time used exceeds the time allowed by {balance}. Demurrage: USD {result.DemurrageAmount:N2}.";

            if (result.DespatchAmount > 0)
            {
                var sentence = $"The work was completed with {balance} of laytime left. Despatch: USD {result.DespatchAmount:N2}.";

                // On all time saved the paid time is longer than the laytime left, so show it.
                return terms.Despatch is { Basis: DespatchBasis.OnAllTimeSaved } despatch && calc.ComputedTermsVersion == charterTerms.TermsVersion
                    ? $"{sentence} It is paid on all time saved: {Time(result.DespatchAmount / despatch.RateUsdPerDay)}, excluded periods included."
                    : sentence;
            }

            if (terms.RuleOptions.TimeReversible && calc.OperationType == OperationType.Loading)
                return "No demurrage at this port. Laytime is reversible: despatch is settled at the discharging port.";

            return "The time used is within the time allowed. No demurrage and no despatch.";
        }

        // The contract's own weekend, read the same way as LaytimeEngine.GetExcludedPeriods.
        private static string Weekend(LaytimeCalendarType calendar, LaytimeRuleOptions rules)
        {
            if (calendar is not (LaytimeCalendarType.SHEX or LaytimeCalendarType.WeatherWorkingDay)
                || rules.WeekendIncluded || rules.WeekendDay1 is not { } first)
                return "Counted";

            var last = rules.WeekendDay2 ?? first;
            if (((int)first - (int)last + 7) % 7 == 1)
                (first, last) = (last, first);

            var end = (DayOfWeek)(((int)last + 1) % 7);
            return $"Excluded, {first} {rules.WeekendStartTime ?? TimeSpan.Zero:hh\\:mm} to {end} {rules.WeekendEndTime ?? TimeSpan.Zero:hh\\:mm}";
        }

        private static string Treatment(LaytimeImpactType impact, decimal factor) => impact switch
        {
            LaytimeImpactType.FullCount => "Counted",
            LaytimeImpactType.NoCount => "Not counted",
            LaytimeImpactType.ProRata => $"Pro rata {Percent(factor)}",
            _ => impact.ToString()
        };

        private static string Reason(LaytimeSegment s) =>
            string.IsNullOrWhiteSpace(s.Reason) ? "-" : Words(s.Reason);

        private static string Words(string value) => LaytimeReportCreator.FormatEnumLabel(value);

        private static string Percent(decimal factor) => $"{factor * 100:0.##}%";

        private static string Moment(DateTime? value) => value?.ToString($"ddd {DateTimeFormat}") ?? "-";

        private static TimeSpan Sum(IEnumerable<LaytimeSegment> segments, Func<LaytimeSegment, TimeSpan> time) =>
            TimeSpan.FromTicks(segments.Sum(s => time(s).Ticks));

        private static string Time(TimeSpan value) =>
            LaytimeEngine.FormatDuration(LaytimeReportCreator.ToMinutes((decimal)value.Ticks / TimeSpan.TicksPerDay));

        private static string Time(decimal days) => LaytimeEngine.FormatDuration(LaytimeReportCreator.ToMinutes(days));

        private static string Balance(decimal days) => (Math.Round(days * 1440m) < 0 ? "-" : "") + Time(Math.Abs(days));
    }
}
