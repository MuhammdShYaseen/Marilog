using Microsoft.Win32;
using System.ComponentModel;
using System.Diagnostics;

namespace Marilog.Personal
{
    /// <summary>
    /// SQL Server Express LocalDB, Personal's database engine. Installed once, from the msi shipped with
    /// Personal (Prerequisites\SqlLocalDB.msi). It needs admin rights, so Windows asks once;
    /// Velopack installs Personal itself without them.
    /// </summary>
    public static class LocalDb
    {
        private static string Msi => Path.Combine(AppContext.BaseDirectory, "Prerequisites", "SqlLocalDB.msi");

        public static bool IsInstalled()
        {
            using var key = Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Microsoft\Microsoft SQL Server Local DB\Installed Versions");
            return key is not null && key.GetSubKeyNames().Length > 0;
        }

        /// <summary>False when the user answered No to Windows' admin prompt.</summary>
        public static async Task<bool> InstallAsync()
        {
            if (!File.Exists(Msi))
                throw new FileNotFoundException("The LocalDB installer is missing from this copy of Marilog.", Msi);

            try
            {
                using var process = Process.Start(new ProcessStartInfo
                {
                    FileName = "msiexec.exe",
                    Arguments = $"/i \"{Msi}\" /qb IACCEPTSQLLOCALDBLICENSETERMS=YES",
                    UseShellExecute = true,
                    Verb = "runas"   // the admin prompt
                })!;

                await process.WaitForExitAsync();

                // 3010: installed, restart recommended (LocalDB works without it).
                if (process.ExitCode is not (0 or 3010))
                    throw new InvalidOperationException($"LocalDB could not be installed (msiexec code {process.ExitCode}).");

                return true;
            }
            catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)   // ERROR_CANCELLED: the user said No
            {
                return false;
            }
        }
    }
}