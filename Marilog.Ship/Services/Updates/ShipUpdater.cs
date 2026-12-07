using Velopack;

namespace Marilog.Ship.Services.Updates
{
    /// <summary>
    /// Looks for a new version when the ship has internet, downloads it quietly, and tells the page.
    /// The new version is installed by "Restart now", or by itself the next time the program starts.
    /// Nothing happens when the program was not installed by its Setup.exe (e.g. run from Visual Studio).
    /// </summary>
    public static class ShipUpdater
    {
        // The license server's address + /updates/Ship. Change it before publishing the first release.
        public const string FeedUrl = "https://localhost:7024/updates/Ship";

        private static readonly TimeSpan FirstCheck = TimeSpan.FromMinutes(1);   // not while the program is opening
        private static readonly TimeSpan Interval = TimeSpan.FromHours(6);

        private static UpdateManager? _manager;
        private static VelopackAsset? _ready;

        /// <summary>A new version was downloaded and is ready.</summary>
        public static event Action? Changed;

        public static string? ReadyVersion => _ready?.Version.ToString();

        public static void Start()
        {
            if (_manager is not null) return;

            try
            {
                var manager = new UpdateManager(FeedUrl);
                if (!manager.IsInstalled) return;
                _manager = manager;
            }
            catch
            {
                return;   // updates must never stop the program
            }

            _ = Task.Run(LoopAsync);
        }

        /// <summary>Closes the program, installs the new version and opens it again.</summary>
        public static void RestartNow()
        {
            if (_manager is not null && _ready is not null)
                _manager.ApplyUpdatesAndRestart(_ready);
        }

        private static async Task LoopAsync()
        {
            await Task.Delay(FirstCheck);

            while (_ready is null)
            {
                try
                {
                    var update = await _manager!.CheckForUpdatesAsync();
                    if (update is not null)
                    {
                        await _manager.DownloadUpdatesAsync(update);
                        _ready = update.TargetFullRelease;
                        Changed?.Invoke();
                        return;
                    }
                }
                catch
                {
                    // No internet, server down, download cut: try again later.
                }

                await Task.Delay(Interval);
            }
        }
    }
}