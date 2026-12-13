using Marilog.Kernel.Enums;
using MudBlazor;

namespace Marilog.Shared.UI.Pages.Calendar
{
    // How each kind of calendar entry looks: label (also the filter), icon and theme colour.
    public static class CalendarDisplay
    {
        public static IReadOnlyList<CalendarItemKind> Kinds { get; } = Enum.GetValues<CalendarItemKind>();

        public static string Label(CalendarItemKind kind) => kind switch
        {
            CalendarItemKind.DocumentDue => "Due documents",
            CalendarItemKind.VesselCertificate => "Vessel certificates",
            CalendarItemKind.PersonCertificate => "Crew certificates",
            CalendarItemKind.Passport => "Passports",
            CalendarItemKind.Contract => "Contracts",
            CalendarItemKind.CrewContract => "Crew sign-offs",
            CalendarItemKind.Voyage => "Voyages",
            CalendarItemKind.Reminder => "My reminders",
            _ => kind.ToString()
        };

        public static string Icon(CalendarItemKind kind) => kind switch
        {
            CalendarItemKind.DocumentDue => Icons.Material.Filled.RequestQuote,
            CalendarItemKind.VesselCertificate => Icons.Material.Filled.DirectionsBoat,
            CalendarItemKind.PersonCertificate => Icons.Material.Filled.WorkspacePremium,
            CalendarItemKind.Passport => Icons.Material.Filled.Badge,
            CalendarItemKind.Contract => Icons.Material.Filled.HistoryEdu,
            CalendarItemKind.CrewContract => Icons.Material.Filled.Person,
            CalendarItemKind.Voyage => Icons.Material.Filled.Sailing,
            CalendarItemKind.Reminder => Icons.Material.Filled.Alarm,
            _ => Icons.Material.Filled.Event
        };

        public static Color Color(CalendarItemKind kind) => kind switch
        {
            CalendarItemKind.DocumentDue => MudBlazor.Color.Warning,
            CalendarItemKind.VesselCertificate => MudBlazor.Color.Info,
            CalendarItemKind.PersonCertificate => MudBlazor.Color.Secondary,
            CalendarItemKind.Passport => MudBlazor.Color.Tertiary,
            CalendarItemKind.Contract => MudBlazor.Color.Dark,
            CalendarItemKind.CrewContract => MudBlazor.Color.Default,
            CalendarItemKind.Voyage => MudBlazor.Color.Success,
            CalendarItemKind.Reminder => MudBlazor.Color.Primary,
            _ => MudBlazor.Color.Default
        };

        // The same colour as a CSS value, from the theme (never a hard-coded colour).
        public static string CssColor(CalendarItemKind kind) => Color(kind) switch
        {
            MudBlazor.Color.Default => "var(--mud-palette-text-secondary)",
            var c => $"var(--mud-palette-{c.ToString().ToLowerInvariant()})"
        };

        // The month grid starts on the Monday on or before the 1st and always shows 6 weeks (42 days).
        public const int GridDays = 42;

        public static DateOnly GridStart(DateOnly month)
        {
            var first = new DateOnly(month.Year, month.Month, 1);
            var offset = ((int)first.DayOfWeek + 6) % 7;   // Monday = 0
            return first.AddDays(-offset);
        }

        public static string RepeatText(ReminderRepeat repeat, int every) => repeat switch
        {
            ReminderRepeat.None => "Does not repeat",
            ReminderRepeat.Days => every == 1 ? "Every day" : $"Every {every} days",
            ReminderRepeat.Weeks => every == 1 ? "Every week" : $"Every {every} weeks",
            ReminderRepeat.Months => every == 1 ? "Every month" : $"Every {every} months",
            ReminderRepeat.Years => every == 1 ? "Every year" : $"Every {every} years",
            _ => repeat.ToString()
        };
    }
}