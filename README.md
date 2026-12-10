# NetVision

Modern Windows Forms IPv4 network scanner and Core Network Diagnostics toolkit built with **.NET 10**. Includes dark/light themes, ICMP and TCP-based host discovery, service fingerprinting, MAC/vendor identification, editable device labels, per-device activity history, grouping, sorting, RDP/web shortcuts and native `.xlsx` export.

## Requirements
- Windows 10/11
- .NET 10 SDK (Windows Desktop workload is included in the SDK)

## Run
1. Open `NetVision.sln` in Visual Studio 2026 (or a compatible .NET 10 IDE).
2. Restore/build the solution.
3. Press F5, or run:

```powershell
dotnet restore
dotnet build -c Release
dotnet run
```

## Network Diagnostics\n\nOpen **⌁ Diagnostics** from the main dashboard for the Core toolkit:\n\n- **Internet Speedtest:** uses a configurable LibreSpeed-compatible HTTPS backend (default `https://librespeed.org/backend/`) to measure latency, jitter, download and upload. The test transfers data and depends on the public server and route. If that backend is unavailable, choose another compatible backend URL.\n- **LAN Speedtest:** start the receiver on one NETVISION instance, then run the sender from another instance using the receiver IP and same TCP port. Permit the port in Windows Firewall. The LAN test is a point-to-point TCP throughput measurement.\n- **Live Ping:** continuous ICMP measurements with rolling latency and packet-loss summary; Stop cancels it.\n- **Traceroute:** TTL-based hop discovery; routers may suppress replies, so timeouts do not prove a broken route.\n- **DNS:** A/AAAA via the system resolver; MX/CNAME/TXT/PTR through Windows `nslookup`.\n- **TCP Port Test:** test up to 128 explicitly entered TCP ports per run. Use only on authorized systems.\n- **Network Adapters:** inspect interface state, MAC, IP addresses, gateways, DNS servers and link speed.\n\nDiagnostics results are local to the PC. Internet speed tests send test traffic to the selected third-party server; LAN tests send traffic only to the selected LAN peer.\n\n## Usage
- The target accepts a single IPv4 address, CIDR (for example `192.168.1.0/24`) or explicit range (`192.168.1.1-192.168.1.100`).
- Scans are limited to 4,096 addresses per run.
- Basic TCP service fingerprinting runs on every scan; enable **Extended port scan** to probe additional common TCP ports.
- Select a device and choose **Details** to edit its display name, location, category/tags and notes, and review its activity history.
- Device metadata is saved locally and reapplied on later scans. History records first discovery, sightings, IP changes and when a device is absent from a completed scan.
- Sort results by IP, hostname, MAC, vendor, device type, status, ping, last seen or open-port count; switch ascending/descending.
- The last scanned target is remembered between application launches.
- Right-click a result for web interface, RDP, or copy actions. Double-click opens `http://<ip>`.
- Export creates a standards-compliant `.xlsx` file without third-party packages.
- Last scan snapshot is stored in `%LOCALAPPDATA%\\NetVision\\history.json`.

## Notes and limitations
- Use only on networks and devices you own or are authorized to administer.
- Host discovery uses ICMP plus TCP service probes, so devices that block ping can still be found when a probed TCP service is open.
- MAC addresses are read from the local Windows ARP cache. They may be blank if the host is not on the local L2 segment or the cache has not been populated.
- Vendor recognition downloads a public IEEE-derived OUI CSV on first lookup when internet access is available, caches it locally, and refreshes it after 30 days. A small built-in fallback list is used if the download is unavailable. A vendor can only be identified when a MAC address is available; locally randomized MAC addresses do not reveal the hardware vendor. Database source: https://www.macaddressvendor.com/en/data.
- Device type is a best-effort heuristic, not authoritative asset inventory.
- Port scan checks common TCP ports only; it is not a full vulnerability scanner.
