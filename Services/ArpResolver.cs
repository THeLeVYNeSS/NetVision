using System.Diagnostics;
using System.Net;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace NetVision.Services;

public static class ArpResolver
{
    public static string Resolve(IPAddress ip)
    {
        try
        {
            var psi = new ProcessStartInfo("arp", $"-a {ip}")
            {
                RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true
            };
            using var p = Process.Start(psi);
            if (p == null) return "";
            string output = p.StandardOutput.ReadToEnd();
            p.WaitForExit(1200);
            var match = Regex.Match(output, Regex.Escape(ip.ToString()) + @"\s+([0-9a-fA-F-]{17})");
            return match.Success ? match.Groups[1].Value.Replace('-', ':').ToUpperInvariant() : "";
        }
        catch { return ""; }
    }
}