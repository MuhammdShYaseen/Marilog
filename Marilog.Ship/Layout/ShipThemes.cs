using Marilog.Ship.Data;
using MudBlazor;

namespace Marilog.Ship.Layout
{
    /// <summary>
    /// The ship's themes, in code (the office keeps its themes in the database; the ship has no admin).
    /// Colours from the Marilog logo: navy #092C4D and teal #0E9999.
    /// The choice is kept in the data folder (theme.txt), so it survives updates and is in the backup.
    /// </summary>
    public static class ShipThemes
    {
        public sealed record ShipTheme(string Key, string Name, bool IsDark, string WindowColor, MudTheme Theme);

        private const string SettingFile = "theme.txt";

        private static readonly Typography Text = new()
        {
            Default = new DefaultTypography { FontFamily = ["Segoe UI Variable Text", "Segoe UI", "Arial", "sans-serif"] }
        };

        private static readonly LayoutProperties Sizes = new()
        {
            DefaultBorderRadius = "8px",
            AppbarHeight = "56px",
            DrawerWidthLeft = "250px",
            DrawerMiniWidthLeft = "60px"
        };

        public static readonly IReadOnlyList<ShipTheme> All =
        [
            new("marilog", "Marilog Light", false, "#092C4D", new MudTheme
            {
                Typography = Text, LayoutProperties = Sizes,
                PaletteLight = new PaletteLight
                {
                    Primary = "#0B4F80", Secondary = "#0E9999", Tertiary = "#092C4D", Info = "#0B6FA4",
                    Success = "#1E8E3E", Warning = "#B7791F", Error = "#C62828",
                    AppbarBackground = "#092C4D", AppbarText = "#FFFFFF",
                    Background = "#F3F5F8", Surface = "#FFFFFF",
                    DrawerBackground = "#FFFFFF", DrawerText = "#1F2A37", DrawerIcon = "#0B4F80",
                    TextPrimary = "#1F2A37", TextSecondary = "#5B6675",
                    LinesDefault = "#E3E7ED", TableLines = "#E3E7ED", Divider = "#E3E7ED"
                }
            }),
            new("ocean", "Ocean Light", false, "#0E7C7B", new MudTheme
            {
                Typography = Text, LayoutProperties = Sizes,
                PaletteLight = new PaletteLight
                {
                    Primary = "#0E8080", Secondary = "#0B4F80", Tertiary = "#092C4D", Info = "#0B6FA4",
                    Success = "#1E8E3E", Warning = "#B7791F", Error = "#C62828",
                    AppbarBackground = "#0E7C7B", AppbarText = "#FFFFFF",
                    Background = "#F2F7F7", Surface = "#FFFFFF",
                    DrawerBackground = "#FFFFFF", DrawerText = "#17323A", DrawerIcon = "#0E8080",
                    TextPrimary = "#17323A", TextSecondary = "#56707A",
                    LinesDefault = "#DDE8E8", TableLines = "#DDE8E8", Divider = "#DDE8E8"
                }
            }),
            new("dark", "Marilog Dark", true, "#0B1622", new MudTheme
            {
                Typography = Text, LayoutProperties = Sizes,
                PaletteDark = new PaletteDark
                {
                    Primary = "#3FB6C9", Secondary = "#6EA8FE", Tertiary = "#0E9999", Info = "#6EA8FE",
                    Success = "#3FB950", Warning = "#D29922", Error = "#F85149",
                    AppbarBackground = "#0B1622", AppbarText = "#E6EDF3",
                    Background = "#0F1923", Surface = "#16222E",
                    DrawerBackground = "#121D28", DrawerText = "#C9D4DE", DrawerIcon = "#3FB6C9",
                    TextPrimary = "#E6EDF3", TextSecondary = "#93A4B5", ActionDefault = "#93A4B5",
                    LinesDefault = "#26323F", TableLines = "#26323F", Divider = "#26323F"
                }
            }),
            // Dim red for the night watch: easy on the eyes on a dark bridge.
            new("night", "Night Watch", true, "#120808", new MudTheme
            {
                Typography = Text, LayoutProperties = Sizes,
                PaletteDark = new PaletteDark
                {
                    Primary = "#E5484D", Secondary = "#B23A3A", Tertiary = "#8F2D2D", Info = "#D97B6C",
                    Success = "#9BBF6A", Warning = "#D9A441", Error = "#FF6B6B",
                    AppbarBackground = "#120808", AppbarText = "#F2B8B5",
                    Background = "#0B0606", Surface = "#170C0C",
                    DrawerBackground = "#110909", DrawerText = "#E0A9A6", DrawerIcon = "#E5484D",
                    TextPrimary = "#F2C6C3", TextSecondary = "#B07A77", ActionDefault = "#B07A77",
                    LinesDefault = "#2A1616", TableLines = "#2A1616", Divider = "#2A1616"
                }
            }),
        ];

        public static ShipTheme Load()
        {
            try
            {
                var path = Path.Combine(ShipDatabase.DataFolder, SettingFile);
                var key = File.Exists(path) ? File.ReadAllText(path).Trim() : null;
                return All.FirstOrDefault(x => x.Key == key) ?? All[0];
            }
            catch
            {
                return All[0];   // a missing or locked file must never stop the program
            }
        }

        public static void Save(string key)
        {
            try { File.WriteAllText(Path.Combine(ShipDatabase.DataFolder, SettingFile), key); }
            catch { /* the theme is only a preference */ }
        }
    }
}