using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace NetVision.Services;

public static class ArpResolver
{
    [DllImport("iphlpapi.dll", ExactSpelling = true)]
    private static extern int SendARP(uint destinationIp, uint sourceIp, byte[] macAddress, ref uint physicalAddressLength);

    public static string Resolve(IPAddress ip)
    {
        if (ip.AddressFamily != AddressFamily.InterNetwork) return "";

        // Actively ask Windows to resolve the neighbor instead of relying only on
        // an ARP entry that may not yet exist in the cache.
        try
        {
            var macBytes = new byte[8];
            uint length = (uint)macBytes.Length;
            uint destination = BitConverter.ToUInt32(ip.GetAddressBytes(), 0);
            int result = SendARP(destination, 0, macBytes, ref length);
            if (result == 0 && length >= 6)
                return string.Join(":", macBytes.Take(6).Select(b => b.ToString("X2")));
        }
        catch (DllNotFoundException) { }
        catch (EntryPointNotFoundException) { }
        catch (BadImageFormatException) { }
        catch { }

        // Fallback: read the Windows neighbor cache (works when SendARP is unavailable).
        try
        {
            var psi = new ProcessStartInfo("arp", "-a")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var process = Process.Start(psi);
            if (process == null) return "";
            string output = process.StandardOutput.ReadToEnd();
            if (!process.WaitForExit(2000))
            {
                try { process.Kill(true); } catch { }
                return "";
            }

            string pattern = @"(?m)^\s*" + Regex.Escape(ip.ToString()) + @"\s+([0-9a-fA-F-]{17})\b";
            var match = Regex.Match(output, pattern, RegexOptions.IgnoreCase);
            return match.Success ? match.Groups[1].Value.Replace('-', ':').ToUpperInvariant() : "";
        }
        catch { return ""; }
    }
}