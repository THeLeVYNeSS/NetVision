# NETVISION Core Network Toolkit — Development Plan

## Goal
Extend the existing .NET 10 Windows Forms application with a focused diagnostics workspace while preserving the current IP scanner and device-history workflow.

## Navigation and UX
- Keep the existing scanner as the default screen.
- Add a Network Diagnostics action that opens a dedicated, resizable diagnostics window.
- Use tabs for Speedtest, Ping Monitor, Traceroute, DNS, Port Test, and Network Adapters.
- Keep operations asynchronous, cancellable, and visibly report progress/errors. No diagnostic task should freeze the UI.

## Core modules

### 1. Internet Speedtest
- Configurable LibreSpeed-compatible server base URL (default: https://librespeed.org/backend/).
- Measure idle latency and jitter with repeated small requests.
- Measure download and upload throughput with bounded payloads and elapsed-time calculations.
- Show Mbps, latency, jitter, test server and timestamp.
- Clearly disclose that results depend on the selected public test server and current internet route; tests consume data.
- Save recent results locally under %LOCALAPPDATA%/NetVision/diagnostics.json.
- Do not silently run tests or upload data.

### 2. LAN Speedtest
- Built-in TCP receiver mode with configurable listening port.
- A second NETVISION instance connects to the receiver and sends a bounded data stream for a configurable duration.
- Report sender throughput and receiver byte count. Both endpoints must be on the same reachable LAN and the receiver firewall must permit the chosen TCP port.
- No internet server is involved; this is a point-to-point throughput test, not a Wi-Fi signal test.

### 3. Live Ping Monitor
- Repeated ICMP probes to a user-entered hostname/IP.
- Configurable interval, rolling latency display, min/avg/max, packet loss and stop control.
- Log timestamps and failed probes.

### 4. Traceroute
- TTL-incrementing ICMP probes with per-hop address and round-trip time.
- Stop at destination, max hop count or cancellation.
- A timeout is shown as a hop timeout, not misreported as a definite break.

### 5. DNS Diagnostics
- Query A, AAAA, MX, CNAME, TXT and PTR through the system resolver.
- Show results and elapsed time. PTR uses reverse lookup.
- Explain that the system resolver is used; this is not a full authoritative DNS debugger.

### 6. TCP Port Test
- Test a user-specified host and comma/range list of TCP ports.
- Report open/closed/timeout and elapsed time.
- Limit the number of ports per run and require authorized targets.

### 7. Network Adapter Inspector
- Enumerate active and inactive network interfaces.
- Show status, adapter type, MAC, IPv4/IPv6, subnet, gateway, DNS and link speed.

## Engineering
- Keep diagnostics logic in Services/NetworkDiagnostics.cs, separate from the form.
- Use CancellationToken and bounded payload/timeout settings.
- No package dependency is required for these modules.
- Persist only local test history; do not collect or transmit scan inventories.
- Document requirements, operation, network/firewall notes and limitations in README.

## Acceptance checks
- Windows .NET 10 Release build succeeds.
- Existing scanner remains the startup screen and existing features remain available.
- Every long-running action can be cancelled or stopped.
- Internet and LAN speedtest are labelled separately and do not claim interchangeable results.
- Failure to reach an external speedtest endpoint is displayed as an actionable error, not a fake zero-speed result.