using System.Diagnostics;
using System.Net;
using NetVision.Services;

namespace NetVision;

public sealed class NetworkDiagnosticsForm : Form
{
    private readonly TabControl tabs = new() { Dock = DockStyle.Fill };
    private CancellationTokenSource? active;
    private readonly TextBox output = new() { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill };
    private readonly TextBox pingTarget = new() { Text = "1.1.1.1", Width = 180 };
    private readonly NumericUpDown pingInterval = new() { Minimum = 250, Maximum = 10000, Value = 1000, Width = 85 };
    private readonly TextBox traceTarget = new() { Text = "1.1.1.1", Width = 180 };
    private readonly NumericUpDown traceHops = new() { Minimum = 1, Maximum = 40, Value = 20, Width = 75 };
    private readonly TextBox dnsTarget = new() { Text = "example.com", Width = 180 };
    private readonly ComboBox dnsType = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 90 };
    private readonly TextBox portTarget = new() { Text = "192.168.1.1", Width = 180 };
    private readonly TextBox portList = new() { Text = "22,53,80,443,445,3389,8080", Width = 250 };
    private readonly TextBox speedServer = new() { Text = "https://librespeed.org/backend/", Width = 300 };
    private readonly TextBox lanHost = new() { Text = "192.168.1.10", Width = 180 };
    private readonly NumericUpDown lanPort = new() { Minimum = 1024, Maximum = 65535, Value = 5055, Width = 85 };
    private readonly NumericUpDown lanSeconds = new() { Minimum = 3, Maximum = 60, Value = 10, Width = 75 };
    private readonly Button stop = new() { Text = "■ Stop", Enabled = false, Width = 95 };
    private readonly Label status = new() { Text = "Ready", AutoSize = true };

    public NetworkDiagnosticsForm(bool dark)
    {
        Text = "NETVISION — Network Diagnostics";
        Size = new Size(1080, 760); MinimumSize = new Size(850, 600);
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9.5f);
        BackColor = dark ? Color.FromArgb(15,19,28) : Color.FromArgb(245,247,251);
        ForeColor = dark ? Color.FromArgb(231,237,247) : Color.FromArgb(32,42,58);
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1, Padding = new Padding(18) };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        Controls.Add(root);
        root.Controls.Add(new Label { Text = "NETWORK DIAGNOSTICS", Dock = DockStyle.Fill, Font = new Font("Segoe UI Semibold", 18), ForeColor = ForeColor }, 0, 0);
        root.Controls.Add(tabs, 0, 1);
        var footer = new FlowLayoutPanel { Dock = DockStyle.Fill };
        footer.Controls.Add(stop); footer.Controls.Add(status);
        root.Controls.Add(footer, 0, 2);
        stop.Click += (_, _) => active?.Cancel();
        AddSpeedTab(); AddPingTab(); AddTraceTab(); AddDnsTab(); AddPortTab(); AddAdaptersTab();
        tabs.SelectedIndex = 0;
    }

    private TabPage Page(string title)
    {
        var p = new TabPage(title) { BackColor = BackColor, ForeColor = ForeColor, Padding = new Padding(14) };
        tabs.TabPages.Add(p); return p;
    }

    private static FlowLayoutPanel Bar() => new() { Dock = DockStyle.Top, Height = 48, WrapContents = true, Padding = new Padding(2) };
    private Button ActionButton(string label, Action click)
    {
        var b = new Button { Text = label, AutoSize = true, Height = 34, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(24,132,112), ForeColor = Color.White, Margin = new Padding(4) };
        b.Click += (_, _) => click(); return b;
    }
    private void AddOutput(TabPage page)
    {
        var box = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, Font = new Font("Consolas", 10), BackColor = Color.FromArgb(24,30,42), ForeColor = Color.FromArgb(225,235,245), BorderStyle = BorderStyle.FixedSingle };
        page.Controls.Add(box); page.Controls.SetChildIndex(box, 0);
        output.Text = "";
    }
    private void Write(TabPage page, string text)
    {
        if (page.Controls.OfType<TextBox>().FirstOrDefault(x => x.Multiline) is { } box)
            box.AppendText($"[{DateTime.Now:HH:mm:ss}] {text}{Environment.NewLine}");
    }
    private async Task Run(string label, Func<CancellationToken,Task> action)
    {
        if (active != null) return;
        active = new CancellationTokenSource(); stop.Enabled = true; status.Text = label;
        try { await action(active.Token); status.Text = "Completed"; }
        catch (OperationCanceledException) { status.Text = "Stopped"; }
        catch (Exception ex) { status.Text = "Error"; MessageBox.Show(this, ex.Message, "Network Diagnostics", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        finally { active.Dispose(); active = null; stop.Enabled = false; }
    }

    private void AddSpeedTab()
    {
        var p = Page("Speedtest"); var bar = Bar();
        bar.Controls.Add(new Label { Text = "Internet backend", AutoSize = true, Margin = new Padding(4,10,2,0) }); bar.Controls.Add(speedServer);
        bar.Controls.Add(ActionButton("▶ Internet speedtest", () => _ = Run("Internet speedtest", async token =>
        {
            Write(p, "Starting public-server speedtest. This transfers data.");
            var result = await NetworkDiagnostics.RunInternetSpeedTestAsync(speedServer.Text, new Progress<string>(s => status.Text = s), token);
            Write(p, $"Server: {result.Server}");
            Write(p, $"Download: {result.DownloadMbps:N2} Mbps | Upload: {result.UploadMbps:N2} Mbps");
            Write(p, $"Latency: {result.LatencyMs:N1} ms | Jitter: {result.JitterMs:N1} ms");
        })));
        bar.Controls.Add(new Label { Text = "LAN receiver host", AutoSize = true, Margin = new Padding(8,10,2,0) }); bar.Controls.Add(lanHost);
        bar.Controls.Add(new Label { Text = "Port", AutoSize = true, Margin = new Padding(4,10,2,0) }); bar.Controls.Add(lanPort);
        bar.Controls.Add(new Label { Text = "Seconds", AutoSize = true, Margin = new Padding(4,10,2,0) }); bar.Controls.Add(lanSeconds);
        bar.Controls.Add(ActionButton("Start LAN receiver", () => _ = Run("Waiting for LAN sender", async token =>
        {
            Write(p, $"Listening on TCP { (int)lanPort.Value }. Allow this port through Windows Firewall.");
            await NetworkDiagnostics.RunLanReceiverAsync((int)lanPort.Value, bytes => Write(p, $"Received {bytes:N0} bytes ({bytes / 1024d / 1024d:N1} MiB)."), token);
        })));
        bar.Controls.Add(ActionButton("▶ LAN send test", () => _ = Run("LAN throughput test", async token =>
        {
            var sw = Stopwatch.StartNew();
            long bytes = await NetworkDiagnostics.RunLanSenderAsync(lanHost.Text, (int)lanPort.Value, (int)lanSeconds.Value, null, token);
            Write(p, $"Sent {bytes:N0} bytes in {sw.Elapsed.TotalSeconds:N1}s — {NetworkDiagnostics.FormatMbps(bytes, sw.Elapsed)}");
        })));
        p.Controls.Add(bar); AddOutput(p);
        Write(p, "Internet and LAN measurements are separate. LAN test requires a second NETVISION instance in receiver mode.");
        Write(p, "Internet test uses a LibreSpeed-compatible HTTPS backend. The test transfers up to approximately 16 MiB.");
    }

    private void AddPingTab()
    {
        var p=Page("Live Ping"); var bar=Bar();
        bar.Controls.Add(new Label { Text="Target",AutoSize=true,Margin=new Padding(4,10,2,0)}); bar.Controls.Add(pingTarget);
        bar.Controls.Add(new Label { Text="Interval ms",AutoSize=true,Margin=new Padding(4,10,2,0)}); bar.Controls.Add(pingInterval);
        bar.Controls.Add(ActionButton("▶ Start monitor",()=>_ = Run("Live ping",async token =>
        {
            long sent=0, received=0; var values=new List<long>();
            while(!token.IsCancellationRequested)
            {
                var sample=await NetworkDiagnostics.PingAsync(pingTarget.Text,token); sent++;
                if(sample.Milliseconds is long ms){received++;values.Add(ms);if(values.Count>100)values.RemoveAt(0);}
                double loss=(sent-received)*100d/sent;
                Write(p,$"{sample.Target}: {sample.Status}; {(sample.Milliseconds?.ToString()+" ms" ?? "—")} | loss {loss:N1}%");
                if(values.Count>0) Write(p,$"Rolling min/avg/max: {values.Min()} / {values.Average():N1} / {values.Max()} ms");
                await Task.Delay((int)pingInterval.Value,token);
            }
        })));
        p.Controls.Add(bar);AddOutput(p);
    }

    private void AddTraceTab()
    {
        var p=Page("Traceroute");var bar=Bar();
        bar.Controls.Add(new Label{Text="Target",AutoSize=true,Margin=new Padding(4,10,2,0)});bar.Controls.Add(traceTarget);
        bar.Controls.Add(new Label{Text="Max hops",AutoSize=true,Margin=new Padding(4,10,2,0)});bar.Controls.Add(traceHops);
        bar.Controls.Add(ActionButton("▶ Trace route",()=>_ = Run("Traceroute",async token=>
        {
            await NetworkDiagnostics.TraceRouteAsync(traceTarget.Text,(int)traceHops.Value,new Progress<(int Hop,string Address,string Status,long? Ms)>(x=>Write(p,$"{x.Hop,2}  {x.Address,-20} {x.Status,-18} {(x.Ms?.ToString()+" ms" ?? "*")}")),token);
        })));
        p.Controls.Add(bar);AddOutput(p);
    }

    private void AddDnsTab()
    {
        var p=Page("DNS");var bar=Bar();
        dnsType.Items.AddRange(["A","AAAA","PTR","MX","CNAME","TXT"]);dnsType.SelectedIndex=0;
        bar.Controls.Add(new Label{Text="Name / IP",AutoSize=true,Margin=new Padding(4,10,2,0)});bar.Controls.Add(dnsTarget);bar.Controls.Add(dnsType);
        bar.Controls.Add(ActionButton("▶ Lookup",()=>_ = Run("DNS lookup",async token=>
        {
            var sw=Stopwatch.StartNew();var result=await NetworkDiagnostics.DnsLookupAsync(dnsTarget.Text,dnsType.Text,token);
            foreach(var item in result)Write(p,item);
            Write(p,$"Completed in {sw.ElapsedMilliseconds} ms");
        })));
        p.Controls.Add(bar);AddOutput(p);
        Write(p,"A / AAAA / PTR use the system resolver. MX, CNAME and TXT require a raw DNS query module and are not yet implemented.");
    }

    private void AddPortTab()
    {
        var p=Page("TCP Port Test");var bar=Bar();
        bar.Controls.Add(new Label{Text="Host",AutoSize=true,Margin=new Padding(4,10,2,0)});bar.Controls.Add(portTarget);
        bar.Controls.Add(new Label{Text="Ports",AutoSize=true,Margin=new Padding(4,10,2,0)});bar.Controls.Add(portList);
        bar.Controls.Add(ActionButton("▶ Test ports",()=>_ = Run("TCP port test",async token=>
        {
            var ports=ParsePorts(portList.Text);
            await NetworkDiagnostics.TestPortsAsync(portTarget.Text,ports,new Progress<PortTestResult>(x=>Write(p,$"TCP {x.Port,-5} {x.State,-22} {(x.Milliseconds?.ToString()+" ms" ?? "")}")),token);
        })));
        p.Controls.Add(bar);AddOutput(p);
        Write(p,"Only test systems and ports you are authorized to administer.");
    }

    private static List<int> ParsePorts(string text)
    {
        var ports=new HashSet<int>();
        foreach(var part in text.Split(',',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries))
        {
            if(part.Contains('-'))
            {
                var ends=part.Split('-',2);if(!int.TryParse(ends[0],out int a)||!int.TryParse(ends[1],out int b)||b<a||b-a>127)throw new ArgumentException("Invalid port range.");
                for(int n=a;n<=b;n++)ports.Add(n);
            }
            else if(int.TryParse(part,out int port))ports.Add(port);else throw new ArgumentException("Invalid port list.");
        }
        if(ports.Any(x=>x is <1 or >65535)||ports.Count>128)throw new ArgumentException("Ports must be 1–65535 and at most 128 per test.");
        return ports.Order().ToList();
    }

    private void AddAdaptersTab()
    {
        var p=Page("Adapters");var bar=Bar();
        bar.Controls.Add(ActionButton("↻ Refresh adapters",()=>
        {
            var pageBox=p.Controls.OfType<TextBox>().FirstOrDefault(x=>x.Multiline);if(pageBox==null)return;
            pageBox.Clear();
            foreach(var a in NetworkDiagnostics.GetAdapters())
            {
                pageBox.AppendText($"{a.Name} — {a.Status} — {a.Type}{Environment.NewLine}{a.Description}{Environment.NewLine}MAC: {a.Mac}{Environment.NewLine}Speed: {a.Speed}{Environment.NewLine}IP: {a.Addresses}{Environment.NewLine}Gateway: {a.Gateways}{Environment.NewLine}DNS: {a.Dns}{Environment.NewLine}{new string('—',70)}{Environment.NewLine}");
            }
        }));
        p.Controls.Add(bar);AddOutput(p);
        foreach(var a in NetworkDiagnostics.GetAdapters())Write(p,$"{a.Name} — {a.Status} — {a.Type} | MAC {a.Mac} | {a.Speed}{Environment.NewLine}IP: {a.Addresses}{Environment.NewLine}Gateway: {a.Gateways}{Environment.NewLine}DNS: {a.Dns}");
    }
}