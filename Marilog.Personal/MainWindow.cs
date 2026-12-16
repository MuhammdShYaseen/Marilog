using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;

namespace Marilog.Personal
{
    /// <summary>
    /// The whole window: the web pages (WebView2) and a start screen while starting or closing.
    /// No Windows frame: the page's app bar is the title bar (WindowFrame, js/marilog.js in Marilog.Web.UI).
    /// </summary>
    public sealed class MainWindow : Window
    {
        private static string Asset(string name) => Path.Combine(AppContext.BaseDirectory, "Assets", name);

        private readonly PersonalHost _host = new();

        // Hidden until the page loads: WebView2 draws over anything behind it.
        // White behind the page, as in a browser (the loading screen's logo is dark).
        private readonly WebView2 _webView = new()
        {
            Visibility = Visibility.Hidden,
            DefaultBackgroundColor = System.Drawing.Color.White
        };

        // The same logo as the page's loading screen (index.html), so starting looks like one screen.
        private readonly StackPanel _splash = new()
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(40)
        };

        private readonly TextBlock _status = new()
        {
            Text = "Starting Marilog…",
            Foreground = new SolidColorBrush(Color.FromRgb(0x5F, 0x6B, 0x7A)),
            FontSize = 14,
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 520,
            Margin = new Thickness(0, 32, 0, 0)
        };

        // A 1px edge when the window is not maximized, so it stands out from the desktop.
        private readonly Border _frame = new() { BorderBrush = new SolidColorBrush(Color.FromArgb(0x40, 0, 0, 0)) };

        private bool _stopped;

        public MainWindow()
        {
            Title = "Marilog";
            Icon = BitmapFrame.Create(new Uri(Asset("marilog-personal.ico")));
            Width = 1400;
            Height = 850;
            MinWidth = 1024;
            MinHeight = 640;
            WindowState = WindowState.Maximized;
            Background = Brushes.White;

            // No Windows frame or caption (as in Marilog.Ship).
            WindowChrome.SetWindowChrome(this, new WindowChrome
            {
                CaptionHeight = 0,
                ResizeBorderThickness = new Thickness(0),
                GlassFrameThickness = new Thickness(0),
                CornerRadius = new CornerRadius(0),
                UseAeroCaptionButtons = false
            });

            _splash.Children.Add(new Image
            {
                Source = new BitmapImage(new Uri(Asset("marilog-logo.png"))),
                Width = 360
            });
            _splash.Children.Add(_status);

            var root = new Grid();
            root.Children.Add(_webView);
            root.Children.Add(_splash);
            _frame.Child = root;
            Content = _frame;

            SourceInitialized += (_, _) =>
            {
                // Frameless window: maximized must fit the work area (see WindowFrame.WndProc).
                HwndSource.FromHwnd(new WindowInteropHelper(this).Handle)?.AddHook(WindowFrame.WndProc);
                WindowFrame.RoundCorners(this);
            };
            StateChanged += (_, _) => UpdateFrame();
            UpdateFrame();

            Loaded += OnLoaded;
            Closing += OnClosing;
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            try
            {

                // First run on this computer: Personal's database engine (Windows asks for admin rights once).
                if (!LocalDb.IsInstalled())
                {
                    _status.Text = "Installing SQL Server Express LocalDB (one time)…";
                    if (!await LocalDb.InstallAsync())
                    {
                        _status.Text = "Marilog needs SQL Server Express LocalDB.\n\n" +
                                       "Open Marilog again and choose Yes when Windows asks.\n\nAlt+F4 closes this window.";
                        return;
                    }
                }
                // Migrations and seeding run here: off the UI thread, so the window stays responsive.
                // Progress is made here (UI thread), so its reports update the text on the UI thread.
                var progress = new Progress<string>(text => _status.Text = text);
                var url = await Task.Run(() => _host.StartAsync(progress));
                _status.Text = "Opening Marilog…";

                // WebView2 keeps its data (cache, sign-in cookie) in our data folder, not next to the exe.
                var environment = await CoreWebView2Environment.CreateAsync(null, PersonalPaths.WebView2);
                await _webView.EnsureCoreWebView2Async(environment);

                _webView.CoreWebView2.WebMessageReceived += OnWebMessage;
                // The page needs to know when the window is maximized (no resize edges, restore icon).
                _webView.CoreWebView2.NavigationCompleted += (_, _) => UpdateFrame();
                _webView.Source = new Uri(url);

                _splash.Visibility = Visibility.Collapsed;
                _webView.Visibility = Visibility.Visible;

                PersonalUpdater.Start();
            }
            catch (Exception ex)
            {
                _status.Text = "Marilog could not start.\n\n" + ex.Message + "\n\nAlt+F4 closes this window.";
            }
        }

        // From js/marilog.js: the app bar, the window buttons and the edges.
        // InvokeAsync: the page's message returns at once; Windows' move / resize loop runs after it.
        private void OnWebMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            var message = e.TryGetWebMessageAsString();

            Dispatcher.InvokeAsync(() =>
            {
                switch (message)
                {
                    case "drag": WindowFrame.BeginDrag(this); break;
                    case "minimize": WindowState = WindowState.Minimized; break;
                    case "maximize":
                        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
                        break;
                    case "close": Close(); break;
                    default:
                        if (message.StartsWith("resize:")) WindowFrame.BeginResize(this, message["resize:".Length..]);
                        break;
                }
            });
        }

        private void UpdateFrame()
        {
            var maximized = WindowState == WindowState.Maximized;
            _frame.BorderThickness = new Thickness(maximized ? 0 : 1);

            _ = _webView.CoreWebView2?.ExecuteScriptAsync(
                $"document.documentElement.classList.toggle('marilog-maximized', {(maximized ? "true" : "false")});");
        }

        // Stop the API before the window closes, so the background jobs end cleanly.
        private async void OnClosing(object? sender, CancelEventArgs e)
        {
            if (_stopped) return;
            e.Cancel = true;

            _webView.Visibility = Visibility.Hidden;
            _status.Text = "Closing Marilog…";
            _splash.Visibility = Visibility.Visible;

            await _host.StopAsync();
            _stopped = true;
            Close();
        }
    }
}