using MudBlazor;
namespace Marilog.Shared.UI.Pages.NavMenuDesigner
{
    public static class NavIcons
    {
        private static readonly Dictionary<string, string> Map = new(StringComparer.OrdinalIgnoreCase)
        {
            // ── Existing keys (already stored in the DB) ─────────────────────────
            ["Dashboard"] = Icons.Material.Filled.Dashboard,
            ["DirectionsBoat"] = Icons.Material.Filled.DirectionsBoat,
            ["Route"] = Icons.Material.Filled.Route,
            ["People"] = Icons.Material.Filled.People,
            ["AccountBalance"] = Icons.Material.Filled.AccountBalance,
            ["Assessment"] = Icons.Material.Filled.Assessment,
            ["Storage"] = Icons.Material.Filled.Storage,
            ["Description"] = Icons.Material.Filled.Description,
            ["Payments"] = Icons.Material.Filled.Payments,
            ["Email"] = Icons.Material.Filled.Email,
            ["Settings"] = Icons.Material.Filled.Settings,
            ["Apartment"] = Icons.Material.Filled.Apartment,
            ["LocationOn"] = Icons.Material.Filled.LocationOn,
            ["Business"] = Icons.Material.Filled.Business,
            ["Person"] = Icons.Material.Filled.Person,
            ["Map"] = Icons.Material.Filled.Map,
            ["Badge"] = Icons.Material.Filled.Badge,
            ["Folder"] = Icons.Material.Filled.Folder,
            ["SwapHoriz"] = Icons.Material.Filled.SwapHoriz,
            ["Security"] = Icons.Material.Filled.Security,
            ["Public"] = Icons.Material.Filled.Public,
            ["AttachMoney"] = Icons.Material.Filled.AttachMoney,
            ["log"] = Icons.Material.Filled.ReceiptLong,
            ["calculator"] = Icons.Material.Filled.Calculate,
            ["bank"] = Icons.Material.Filled.Business,
            ["pdf"] = Icons.Material.Filled.PictureAsPdf,
            ["backup"] = Icons.Material.Filled.Backup,
            ["inbox"] = Icons.Material.Filled.Inbox,
            ["outbox"] = Icons.Material.Filled.Outbox,
            ["draft"] = Icons.Material.Filled.Drafts,
            ["account"] = Icons.Material.Filled.ManageAccounts,
            ["notification"] = Icons.Material.Filled.Notifications,
            ["Credit"] = Icons.Material.Filled.CreditCard,
            ["theme"] = Icons.Material.Filled.Palette,
            ["rank"] = Icons.Material.Filled.LocalPolice,

            // ── New choices for the designer ─────────────────────────────────────
            ["Home"] = Icons.Material.Filled.Home,
            ["LocalShipping"] = Icons.Material.Filled.LocalShipping,
            ["Receipt"] = Icons.Material.Filled.Receipt,
            ["Article"] = Icons.Material.Filled.Article,
            ["AccountBalanceWallet"] = Icons.Material.Filled.AccountBalanceWallet,
            ["Groups"] = Icons.Material.Filled.Groups,
            ["AttachFile"] = Icons.Material.Filled.AttachFile,
            ["Inventory"] = Icons.Material.Filled.Inventory,
            ["Event"] = Icons.Material.Filled.Event,
            ["Schedule"] = Icons.Material.Filled.Schedule,
            ["Timeline"] = Icons.Material.Filled.Timeline,
            ["Tune"] = Icons.Material.Filled.Tune,
            ["AdminPanelSettings"] = Icons.Material.Filled.AdminPanelSettings,
            ["Category"] = Icons.Material.Filled.Category,

            // ── Menu restructure (Nov 2026) ──────────────────────────────────────
            ["Paid"] = Icons.Material.Filled.Paid,
            ["Invoice"] = Icons.Material.Filled.RequestQuote,
            ["BusinessCenter"] = Icons.Material.Filled.BusinessCenter,
            ["DesignServices"] = Icons.Material.Filled.DesignServices,
            ["Handshake"] = Icons.Material.Filled.Handshake,
            ["Contract"] = Icons.Material.Filled.HistoryEdu,
            ["Sailing"] = Icons.Material.Filled.Sailing,
            ["Hourglass"] = Icons.Material.Filled.HourglassBottom,
            ["Anchor"] = Icons.Material.Filled.Anchor,
            ["Certificate"] = Icons.Material.Filled.WorkspacePremium,
            ["CurrencyExchange"] = Icons.Material.Filled.CurrencyExchange,
            ["MilitaryTech"] = Icons.Material.Filled.MilitaryTech,
            ["ListAlt"] = Icons.Material.Filled.ListAlt,
            ["History"] = Icons.Material.Filled.History,

            // ── Dec 2026 ─────────────────────────────────────────────────────────
            ["FolderCopy"] = Icons.Material.Filled.FolderCopy,
            ["CardMembership"] = Icons.Material.Filled.CardMembership,
            ["Key"] = Icons.Material.Filled.VpnKey,
            ["LockOpen"] = Icons.Material.Filled.LockOpen,
            ["Calendar"] = Icons.Material.Filled.CalendarMonth,

            // ── Profit, shares and reports ───────────────────────────────────────
            ["PieChart"] = Icons.Material.Filled.PieChart,
            ["DonutLarge"] = Icons.Material.Filled.DonutLarge,
            ["BarChart"] = Icons.Material.Filled.BarChart,
            ["ShowChart"] = Icons.Material.Filled.ShowChart,
            ["TrendingUp"] = Icons.Material.Filled.TrendingUp,
            ["Insights"] = Icons.Material.Filled.Insights,
            ["QueryStats"] = Icons.Material.Filled.QueryStats,
            ["Leaderboard"] = Icons.Material.Filled.Leaderboard,
            ["Savings"] = Icons.Material.Filled.Savings,
            ["Percent"] = Icons.Material.Filled.Percent,
            ["PriceCheck"] = Icons.Material.Filled.PriceCheck,
            ["LocalAtm"] = Icons.Material.Filled.LocalAtm,
            ["PointOfSale"] = Icons.Material.Filled.PointOfSale,
            ["Balance"] = Icons.Material.Filled.Balance,
            ["Summarize"] = Icons.Material.Filled.Summarize,

            // ── Work and organization ────────────────────────────────────────────
            ["Speed"] = Icons.Material.Filled.Speed,
            ["Explore"] = Icons.Material.Filled.Explore,
            ["Engineering"] = Icons.Material.Filled.Engineering,
            ["Build"] = Icons.Material.Filled.Build,
            ["LocalGasStation"] = Icons.Material.Filled.LocalGasStation,
            ["Warehouse"] = Icons.Material.Filled.Warehouse,
            ["FactCheck"] = Icons.Material.Filled.FactCheck,
            ["TaskAlt"] = Icons.Material.Filled.TaskAlt,
            ["Gavel"] = Icons.Material.Filled.Gavel,
            ["Policy"] = Icons.Material.Filled.Policy,
            ["AccountTree"] = Icons.Material.Filled.AccountTree,
            ["Hub"] = Icons.Material.Filled.Hub,
            ["CorporateFare"] = Icons.Material.Filled.CorporateFare,
            ["Forum"] = Icons.Material.Filled.Forum,
            ["Campaign"] = Icons.Material.Filled.Campaign,
            ["Flag"] = Icons.Material.Filled.Flag,
            ["Star"] = Icons.Material.Filled.Star,
            ["Bookmark"] = Icons.Material.Filled.Bookmark,
            ["Print"] = Icons.Material.Filled.Print
        };

        public static IReadOnlyList<string> Names { get; } =
            Map.Keys.OrderBy(k => k, StringComparer.OrdinalIgnoreCase).ToArray();

        public static string? Resolve(string? name)
            => name is not null && Map.TryGetValue(name, out var svg) ? svg : null;
    }
}
