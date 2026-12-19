using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace Marilog.Presentation
{
    /// <summary>
    /// This computer's encryption key, worked out from its motherboard every time and never stored:
    /// the SMBIOS system UUID and the system and board serial numbers (Windows reads them from the firmware).
    /// The same after a Windows reinstall; different on another computer. Secrets saved with it
    /// (e-mail password, AI keys) must be entered again after a move to other hardware.
    /// </summary>
    internal static class MachineKey
    {
        private const string AppSalt = "Marilog|encryption|v1";
        private const uint Rsmb = 0x52534D42; // 'RSMB': the raw SMBIOS table

        [DllImport("kernel32.dll")]
        private static extern uint GetSystemFirmwareTable(uint providerSignature, uint tableId, byte[]? buffer, uint bufferSize);

        public static string Compute()
        {
            var id = HardwareId() ?? MachineGuid()
                ?? throw new InvalidOperationException("This computer's hardware id could not be read.");
            return Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes($"{AppSalt}|{id}")));
        }

        // SMBIOS type 1 (system): serial number string at 0x07, UUID at 0x08. Type 2 (board): serial number at 0x07.
        private static string? HardwareId()
        {
            if (!OperatingSystem.IsWindows()) return null;

            var size = GetSystemFirmwareTable(Rsmb, 0, null, 0);
            if (size <= 8) return null;
            var data = new byte[size];
            if (GetSystemFirmwareTable(Rsmb, 0, data, size) != size) return null;

            // 8-byte header (versions + table length), then the structures.
            var tableLength = (int)Math.Min(BitConverter.ToUInt32(data, 4), (uint)(data.Length - 8));
            ReadOnlySpan<byte> table = data.AsSpan(8, tableLength);

            string? uuid = null, systemSerial = null, boardSerial = null;
            var i = 0;
            while (i + 4 <= table.Length)
            {
                var type = table[i];
                var length = table[i + 1];
                if (length < 4 || i + length > table.Length) break;

                var strings = ReadStrings(table, i + length, out var next);

                if (type == 1 && length >= 0x18)
                {
                    uuid = Convert.ToHexString(table.Slice(i + 8, 16));
                    systemSerial = StringAt(strings, table[i + 7]);
                }
                else if (type == 2 && length >= 0x08)
                {
                    boardSerial = StringAt(strings, table[i + 7]);
                }
                else if (type == 127)
                {
                    break; // end of table
                }

                i = next;
            }

            var id = $"{uuid}|{systemSerial}|{boardSerial}";
            return id == "||" ? null : id;
        }

        // The strings after a structure: each ends with 0, and the set ends with one more 0.
        private static List<string> ReadStrings(ReadOnlySpan<byte> table, int start, out int next)
        {
            var strings = new List<string>();
            var p = start;

            if (p + 1 < table.Length && table[p] == 0 && table[p + 1] == 0)
            {
                next = p + 2;
                return strings;
            }

            while (p < table.Length && table[p] != 0)
            {
                var end = table[p..].IndexOf((byte)0);
                if (end < 0)
                {
                    next = table.Length;
                    return strings;
                }
                strings.Add(Encoding.ASCII.GetString(table.Slice(p, end)).Trim());
                p += end + 1;
            }

            next = p + 1;
            return strings;
        }

        private static string? StringAt(List<string> strings, byte index) =>
            index >= 1 && index <= strings.Count ? strings[index - 1] : null;

        // Last resort when the firmware gives nothing: Windows' own id for this installation.
        private static string? MachineGuid() =>
            OperatingSystem.IsWindows()
                ? Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Cryptography", "MachineGuid", null) as string
                : null;
    }
}