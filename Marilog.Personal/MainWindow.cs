using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Marilog.Personal
{
    /// <summary>The whole window: the web pages (WebView2) and a status text while starting or closing.</summary>
    public sealed class MainWindow : Window
    {
        private readonly PersonalHost _host = new();

        // Hidden until the page loads: WebView2 draws over anything behind it.
        private readonly WebView2 _webView = new() { Visibility = Visibility.Hidden };

        private readonly TextBlock _status = new()
        {
            Text = "Starting Marilog…",
            Foreground = Brushes.White,
            FontSize = 16,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(40)
        };

        private bool _stopped;

        public MainWindow()
        {
            Title = "Marilog";
            Width = 1400;
            Height = 850;
            MinWidth = 1024;
            MinHeight = 640;
            WindowState = WindowState.Maximized;
            Background = new SolidColorBrush(Color.FromRgb(0x09, 0x2C, 0x4D));

            var root = new Grid();
            root.Children.Add(_webView);
            root.Children.Add(_status);
            Content = root;

            Loaded += OnLoaded;
            Closing += OnClosing;
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            try
            {
                // Migrations and seeding run here: off the UI thread, so the window stays responsive.
                var url = await Task.Run(_host.StartAsync);

                // WebView2 keeps its data (cache, sign-in cookie) in our data folder, not next to the exe.
                var environment = await CoreWebView2Environment.CreateAsync(null, PersonalPaths.WebView2);
                await _webView.EnsureCoreWebView2Async(environment);
                _webView.Source = new Uri(url);

                _status.Visibility = Visibility.Collapsed;
                _webView.Visibility = Visibility.Visible;
            }
            catch (Exception ex)
            {
                _status.Text = "Marilog could not start.\n\n" + ex.Message;
            }
        }

        // Stop the API before the window closes, so the background jobs end cleanly.
        private async void OnClosing(object? sender, CancelEventArgs e)
        {
            if (_stopped) return;
            e.Cancel = true;

            _webView.Visibility = Visibility.Hidden;
            _status.Text = "Closing Marilog…";
            _status.Visibility = Visibility.Visible;

            await _host.StopAsync();
            _stopped = true;
            Close();
        }
    }
}