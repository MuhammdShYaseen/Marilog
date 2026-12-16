using Velopack;

namespace Marilog.Personal
{
    /// <summary>
    /// Looks for a new version in the background and downloads it quietly; Velopack installs it the next
    /// time Marilog starts (VelopackApp in App.Main). Nothing happens when the program was not installed
    /// by its Setup.exe (e.g. run from Visual Studio). Same feed as Marilog.Ship, product OfficePersonal.
    /// </summary>
    public static class PersonalUpdater
    {
        // The license server's address + /updates/OfficePersonal. Change it before publishing the first release.
        public const string FeedUrl = "https://localhost:7024/updates/OfficePersonal";

        private static readonly TimeSpan FirstCheck = TimeSpan.FromMinutes(1);   // not while the program is opening
        private static readonly TimeSpan Interval = TimeSpan.FromHours(6);

        private static bool _started;

        public static void Start()
        {
            if (_started) return;
            _started = true;

            UpdateManager manager;
            try
            {
                manager = new UpdateManager(FeedUrl);
                if (!manager.IsInstalled) return;
            }
            catch
            {
                return;   // updates must never stop the program
            }

            _ = Task.Run(() => LoopAsync(manager));
        }

        private static async Task LoopAsync(UpdateManager manager)
        {
            await Task.Delay(FirstCheck);

            while (true)
            {
                try
                {
                    var update = await manager.CheckForUpdatesAsync();
                    if (update is not null)
                    {
                        await manager.DownloadUpdatesAsync(update);
                        return;   // installed at the next start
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