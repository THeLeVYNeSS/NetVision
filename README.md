# NetVision

Modern Windows Forms IPv4 network scanner built with **.NET 10**. Includes dark/light themes, host discovery, optional common-port probing, hostname/MAC/vendor hints, device grouping, RDP/web shortcuts, JSON scan history and native `.xlsx` export.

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

## Usage
- The target accepts a single IPv4 address, CIDR (for example `192.168.1.0/24`) or explicit range (`192.168.1.1-192.168.1.100`).
- Scans are limited to 4,096 addresses per run.
- Enable **Scan common ports** to probe a curated list of common TCP ports.
- Sort results by IP, hostname, MAC, vendor, device type, status, ping, last seen or open-port count; switch ascending/descending.
- The last scanned target is remembered between application launches.
- Right-click a result for web interface, RDP, or copy actions. Double-click opens `http://<ip>`.
- Export creates a standards-compliant `.xlsx` file without third-party packages.
- Last scan snapshot is stored in `%LOCALAPPDATA%\\NetVision\\history.json`.

## Notes and limitations
- Use only on networks and devices you own or are authorized to administer.
- Host discovery uses ICMP ping. Hosts that block ICMP may not appear even if they are reachable.
- MAC addresses are read from the local Windows ARP cache. They may be blank if the host is not on the local L2 segment or the cache has not been populated.
- Vendor recognition uses an offline starter OUI map and is therefore partial. A vendor is only identifiable when a MAC address is available and its OUI exists in the local map. Locally randomized MAC addresses cannot reliably identify the hardware vendor.
- Device type is a best-effort heuristic, not authoritative asset inventory.
- Port scan checks common TCP ports only; it is not a full vulnerability scanner.
