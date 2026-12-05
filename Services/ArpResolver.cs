using System.Diagnostics;
using System.Net;
using System.Text.RegularExpressions;

namespace NetVision.Services;

public static class ArpResolver
{
    public static string Resolve(IPAddress ip)
    {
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
            process.WaitForExit(2000);

            // Do not depend on the localized Windows word for dynamic/static.
            string pattern = @"(?m)^\s*" + Regex.Escape(ip.ToString()) + @"\s+([0-9a-fA-F-]{17})\b";
            var match = Regex.Match(output, pattern, RegexOptions.IgnoreCase);
            return match.Success ? match.Groups[1].Value.Replace('-', ':').ToUpperInvariant() : "";
        }
        catch { return ""; }
    }
}