using Marilog.Shared.UI.Extensions;
using Marilog.Ship.Data;
using Marilog.Ship.Services.Files;
using Marilog.Ship.Services.Updates;
using Microsoft.AspNetCore.Components.WebView.Wpf;
using Microsoft.Extensions.DependencyInjection;
using System.Globalization;
using System.Windows;
using System.Windows.Interop;

namespace Marilog.Ship
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            // Same reason as InvariantGlobalization in Marilog.Web.Client: MudNumericField and the
            // date pickers must not follow the Windows regional settings of the ship PC.
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            var services = new ServiceCollection();
            services.AddWpfBlazorWebView();
#if DEBUG
            services.AddBlazorWebViewDeveloperTools();
#endif
            services.AddMarilogUI();   // MudBlazor + AppStateService (Shared.UI)
            services.AddShip();

            var provider = services.BuildServiceProvider();
            ShipDatabase.Initialize(provider);

            blazorWebView.Services = provider;

            ShipUpdater.Start();
            blazorWebView.BlazorWebViewInitialized += (_, e) =>
            {
                // Attached files are served by the WebView itself (no web server on board).
                ShipFileHost.Attach(e.WebView.CoreWebView2, provider.GetRequiredService<IServiceScopeFactory>());

                // The page needs to know when the window is maximized (no resize edges then).
                e.WebView.CoreWebView2.NavigationCompleted += (_, _) => UpdateFrame();
            };

            // Added in code, not XAML: the XAML compiler can't always see Razor-generated components.
            blazorWebView.RootComponents.Add(new RootComponent
            {
                Selector = "#app",
                ComponentType = typeof(Routes)
            });

            // Frameless window: maximized must fit the work area (see ShipWindow.WndProc).
            SourceInitialized += (_, _) =>
                HwndSource.FromHwnd(new WindowInteropHelper(this).Handle)?.AddHook(ShipWindow.WndProc);
            StateChanged += (_, _) => UpdateFrame();
            UpdateFrame();
        }

        private void UpdateFrame()
        {
            var maximized = WindowState == WindowState.Maximized;
            frame.BorderThickness = new Thickness(maximized ? 0 : 1);

            _ = blazorWebView.WebView?.CoreWebView2?.ExecuteScriptAsync(
                $"document.documentElement.classList.toggle('ship-maximized', {(maximized ? "true" : "false")});");

            ShipWindow.RaiseStateChanged();
        }
    }
}