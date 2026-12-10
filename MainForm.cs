using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using NetVision.Models;
using NetVision.Services;

namespace NetVision;

public sealed class MainForm : Form
{
    private readonly NetworkScanner _scanner = new();
    private readonly HistoryStore _history = new();
    private readonly BindingSource _binding = new();
    private readonly List<NetworkDevice> _devices = [];
    private readonly DataGridView _grid = new();
    private readonly TextBox _range = new() { Width = 230 };
    private readonly TextBox _filter = new() { Width = 180, PlaceholderText = "Filter devices..." };
    private readonly CheckBox _ports = new() { Text = "Extended port scan", AutoSize = true };
    private readonly ProgressBar _progress = new() { Width = 180, Height = 8, Style = ProgressBarStyle.Continuous };
    private readonly Label _status = new() { AutoSize = true, Text = "Ready" };
    private readonly Label _online = new() { Text = "0", AutoSize = true };
    private readonly Label _total = new() { Text = "0", AutoSize = true };
    private readonly Label _newCount = new() { Text = "0", AutoSize = true };
    private readonly ComboBox _group = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 145 };
    private readonly ComboBox _sort = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 135 };
    private readonly Button _sortDirection = new() { Text = "↑ Asc", Width = 72, Height = 32 };
    private readonly Button _scan = new() { Text = "▶  Scan network", Width = 145, Height = 38 };
    private readonly Button _theme = new() { Text = "☼  Theme", Width = 100, Height = 38 };
    private readonly Button _export = new() { Text = "↓  Export Excel", Width = 125, Height = 38 };
    private readonly Button _historyButton = new() { Text = "◷  History", Width = 100, Height = 38 };
    private readonly Button _detailsButton = new() { Text = "☷  Details", Width = 105, Height = 38 };
    private readonly Button _diagnosticsButton = new() { Text = "⌁  Diagnostics", Width = 125, Height = 38 };
    private readonly ToolStripStatusLabel _footer = new("NETVISION • Ready");
    private CancellationTokenSource? _scanCts;
    private bool _dark = true;
    private int _newDevices;
    private bool _sortDescending;

    public MainForm()
    {
        Text = "NetVision — Network Discovery";
        MinimumSize = new Size(1080, 680);
        Size = new Size(1420, 850);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5f);
        BuildUi();
        ApplyTheme();
        LoadLocalRange();
        _filter.TextChanged += (_, _) => RefreshGrid();
        _group.SelectedIndexChanged += (_, _) => RefreshGrid();
        _sort.SelectedIndexChanged += (_, _) => RefreshGrid();
        _sortDirection.Click += (_, _) => { _sortDescending = !_sortDescending; _sortDirection.Text = _sortDescending ? "↓ Desc" : "↑ Asc"; RefreshGrid(); };
        _scan.Click += async (_, _) => await ToggleScan();
        _theme.Click += (_, _) => { _dark = !_dark; ApplyTheme(); };
        _export.Click += (_, _) => Export();
        _historyButton.Click += (_, _) => ShowHistory();
        _detailsButton.Click += (_, _) => ShowDeviceDetails();
        _diagnosticsButton.Click += (_, _) => { using var diagnostics = new NetworkDiagnosticsForm(_dark); diagnostics.ShowDialog(this); };
        _grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) OpenSelectedWeb(); };
        _grid.SelectionChanged += (_, _) => UpdateActions();
        _grid.CellFormatting += GridCellFormatting;
    }

    private void BuildUi()
    {
        var shell = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(22) };
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 108));
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 96));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(shell);

        var header = new Panel { Dock = DockStyle.Fill };
        var logo = new Label { Text = "◈  NETVISION", Font = new Font("Segoe UI Semibold", 21), AutoSize = true, Location = new Point(0, 5) };
        var sub = new Label { Text = "NETWORK DISCOVERY  /  DEVICE INTELLIGENCE", Font = new Font("Segoe UI", 8.5f), AutoSize = true, Location = new Point(3, 43) };
        header.Controls.Add(logo); header.Controls.Add(sub);
        _theme.Anchor = AnchorStyles.Top | AnchorStyles.Right; _theme.Location = new Point(Width - 210, 8);
        _diagnosticsButton.Anchor = AnchorStyles.Top | AnchorStyles.Right; _diagnosticsButton.Location = new Point(Width - 345, 8);
        header.Resize += (_, _) => { _theme.Location = new Point(header.ClientSize.Width - _theme.Width, 8); _diagnosticsButton.Location = new Point(header.ClientSize.Width - _theme.Width - _diagnosticsButton.Width - 12, 8); };
        header.Controls.Add(_theme); header.Controls.Add(_diagnosticsButton);
        shell.Controls.Add(header, 0, 0);

        var stats = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Padding = new Padding(0, 8, 0, 8) };
        for (int i=0;i<3;i++) stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        stats.Controls.Add(StatCard("ONLINE DEVICES", _online, "●  Responding hosts"), 0, 0);
        stats.Controls.Add(StatCard("SCANNED / FOUND", _total, "▦  Current scan results"), 1, 0);
        stats.Controls.Add(StatCard("NEW THIS SCAN", _newCount, "✦  Not in previous snapshot"), 2, 0);
        shell.Controls.Add(stats, 0, 1);

        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 5, 0, 0) };
        toolbar.Controls.Add(new Label { Text = "TARGET", AutoSize = true, Margin = new Padding(0, 12, 8, 0) });
        _range.Text = "192.168.1.0/24"; _range.Margin = new Padding(0, 4, 12, 0); toolbar.Controls.Add(_range);
        _scan.Margin = new Padding(0, 0, 12, 0); toolbar.Controls.Add(_scan);
        _ports.Margin = new Padding(0, 11, 18, 0); toolbar.Controls.Add(_ports);
        toolbar.Controls.Add(new Label { Text = "GROUP BY", AutoSize = true, Margin = new Padding(0, 12, 8, 0) });
        _group.Items.AddRange(["All devices", "Device type", "Vendor", "Online status"]); _group.SelectedIndex = 0; _group.Margin = new Padding(0, 4, 12, 0); toolbar.Controls.Add(_group);
        toolbar.Controls.Add(new Label { Text = "SORT", AutoSize = true, Margin = new Padding(0, 12, 7, 0) });
        _sort.Items.AddRange(["IP address", "Hostname", "MAC address", "Vendor", "Device type", "Status", "Ping", "Last seen", "Open ports"]); _sort.SelectedIndex = 0; _sort.Margin = new Padding(0, 4, 6, 0); toolbar.Controls.Add(_sort);
        _sortDirection.Margin = new Padding(0, 4, 10, 0); toolbar.Controls.Add(_sortDirection);
        _filter.Margin = new Padding(0, 4, 12, 0); toolbar.Controls.Add(_filter);
        _export.Margin = new Padding(0, 0, 8, 0); toolbar.Controls.Add(_export);
        _historyButton.Margin = new Padding(0, 0, 8, 0); toolbar.Controls.Add(_historyButton);
        _detailsButton.Margin = new Padding(0, 0, 0, 0); toolbar.Controls.Add(_detailsButton);
        shell.Controls.Add(toolbar, 0, 2);

        var content = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));
        ConfigureGrid();
        content.Controls.Add(_grid, 0, 0);
        var bottom = new Panel { Dock = DockStyle.Fill };
        _progress.Location = new Point(0, 13);
        _status.Location = new Point(195, 8);
        bottom.Controls.Add(_progress); bottom.Controls.Add(_status);
        content.Controls.Add(bottom, 0, 1);
        shell.Controls.Add(content, 0, 3);

        var menu = new ContextMenuStrip();
        menu.Items.Add("Open web interface", null, (_, _) => OpenSelectedWeb());
        menu.Items.Add("Remote Desktop (RDP)", null, (_, _) => OpenRdp());
        menu.Items.Add("Copy IP address", null, (_, _) => CopySelectedIp());
        menu.Items.Add("Copy MAC address", null, (_, _) => CopySelectedMac());
        _grid.ContextMenuStrip = menu;
        var status = new StatusStrip(); status.Items.Add(_footer); Controls.Add(status);
    }

    private Control StatCard(string title, Label value, string detail)
    {
        var p = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0,0,12,0), Padding = new Padding(15,10,10,8) };
        var t = new Label { Text = title, AutoSize = true, Font = new Font("Segoe UI Semibold", 8.5f), Location = new Point(14, 8) };
        value.Font = new Font("Segoe UI Semibold", 23); value.Location = new Point(13, 28);
        var d = new Label { Text = detail, AutoSize = true, Location = new Point(75, 44), Font = new Font("Segoe UI", 8.5f) };
        p.Controls.Add(t); p.Controls.Add(value); p.Controls.Add(d); return p;
    }

    private void ConfigureGrid()
    {
        _grid.Dock = DockStyle.Fill; _grid.ReadOnly = true; _grid.AllowUserToAddRows = false; _grid.AllowUserToDeleteRows = false;
        _grid.AutoGenerateColumns = false; _grid.RowHeadersVisible = false; _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false; _grid.BorderStyle = BorderStyle.None; _grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill; _grid.RowTemplate.Height = 44; _grid.ColumnHeadersHeight = 42; _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        AddColumn("DEVICE NAME", "DisplayName", 1.25f);
        AddColumn("IP ADDRESS", "IpAddress", 1.0f);
        AddColumn("HOSTNAME", "Hostname", 1.6f);
        AddColumn("MAC ADDRESS", "MacAddress", 1.35f);
        AddColumn("VENDOR", "Vendor", 1.1f);
        AddColumn("TYPE", "DeviceType", .9f);
        AddColumn("STATUS", "Status", .8f);
        AddColumn("PING", "PingMs", .65f);
        AddColumn("OPEN PORTS", "PortsText", 1.2f);
        AddColumn("LAST SEEN", "LastSeen", 1.15f);
        _grid.DataSource = _binding;
    }

    private void AddColumn(string header, string prop, float weight)
    {
        var c = new DataGridViewTextBoxColumn { HeaderText = header, DataPropertyName = prop, FillWeight = weight, SortMode = DataGridViewColumnSortMode.Automatic };
        if (prop == "PingMs") c.DefaultCellStyle.Format = "N0";
        if (prop == "LastSeen") c.DefaultCellStyle.Format = "yyyy-MM-dd HH:mm";
        _grid.Columns.Add(c);
    }

    private void ApplyTheme()
    {
        Color bg = _dark ? Color.FromArgb(15, 19, 28) : Color.FromArgb(245, 247, 251);
        Color panel = _dark ? Color.FromArgb(24, 30, 42) : Color.White;
        Color fg = _dark ? Color.FromArgb(231, 237, 247) : Color.FromArgb(32, 42, 58);
        Color muted = _dark ? Color.FromArgb(145, 158, 180) : Color.FromArgb(105, 118, 138);
        BackColor = bg; ForeColor = fg;
        foreach (Control c in Controls) ThemeControl(c, bg, panel, fg, muted);
        _grid.BackgroundColor = panel; _grid.GridColor = _dark ? Color.FromArgb(43, 52, 69) : Color.FromArgb(229, 234, 242);
        _grid.DefaultCellStyle.BackColor = panel; _grid.DefaultCellStyle.ForeColor = fg; _grid.DefaultCellStyle.Padding = new Padding(8, 0, 6, 0); _grid.DefaultCellStyle.SelectionBackColor = _dark ? Color.FromArgb(34, 66, 83) : Color.FromArgb(215, 237, 248); _grid.AlternatingRowsDefaultCellStyle.BackColor = _dark ? Color.FromArgb(20, 26, 37) : Color.FromArgb(249, 251, 254);
        _grid.DefaultCellStyle.SelectionBackColor = _dark ? Color.FromArgb(34, 66, 83) : Color.FromArgb(215, 237, 248);
        _grid.DefaultCellStyle.SelectionForeColor = fg;
        _grid.ColumnHeadersDefaultCellStyle.BackColor = _dark ? Color.FromArgb(31, 39, 54) : Color.FromArgb(235, 240, 247);
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = muted; _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 8.5f); _grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 6, 0);
        _grid.EnableHeadersVisualStyles = false;
        foreach (Control c in Controls) c.Invalidate(true);
    }

    private void ThemeControl(Control c, Color bg, Color panel, Color fg, Color muted)
    {
        if (c is StatusStrip) { c.BackColor = panel; c.ForeColor = muted; }
        else if (c is Panel p) { p.BackColor = panel; p.ForeColor = fg; }
        else if (c is TableLayoutPanel or FlowLayoutPanel) { c.BackColor = bg; c.ForeColor = fg; }
        else if (c is TextBox or ComboBox) { c.BackColor = panel; c.ForeColor = fg; }
        else if (c is Button b) { b.BackColor = _dark ? Color.FromArgb(38, 51, 69) : Color.FromArgb(229, 237, 247); b.ForeColor = fg; b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = 0; }
        else { c.BackColor = c.Parent?.BackColor ?? bg; c.ForeColor = c.Font.Bold ? fg : muted; }
        foreach (Control child in c.Controls) ThemeControl(child, bg, panel, fg, muted);
    }

    private void LoadLocalRange()
    {
        var rememberedTarget = _history.LoadLastTarget();
        if (!string.IsNullOrWhiteSpace(rememberedTarget)) { _range.Text = rememberedTarget; return; }
        try
        {
            var nic = NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                n.GetIPProperties().UnicastAddresses.Any(a => a.Address.AddressFamily == AddressFamily.InterNetwork));
            var ip = nic?.GetIPProperties().UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetwork);
            if (ip != null) _range.Text = $"{ip.Address.ToString().Substring(0, ip.Address.ToString().LastIndexOf('.'))}.0/24";
        }
        catch { }
    }

    private async Task ToggleScan()
    {
        if (_scanCts != null) { _scanCts.Cancel(); return; }
        List<IPAddress> targets;
        try { targets = NetworkScanner.ParseRange(_range.Text); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Invalid target", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
        _history.SaveLastTarget(_range.Text.Trim());
        var previous = _history.Load().Select(d => d.IpAddress).ToHashSet();
        _scanCts = new CancellationTokenSource();
        _scan.Text = "■  Stop scan"; _progress.Maximum = targets.Count; _progress.Value = 0;
        _status.Text = $"Scanning {targets.Count:N0} addresses...";
        try
        {
            var progress = new Progress<(int done, int total, string ip)>(p =>
            {
                _progress.Value = Math.Min(p.done, _progress.Maximum);
                _status.Text = $"Scanned {p.done:N0} / {p.total:N0}  •  {p.ip}";
            });
            var found = _history.ApplyMetadata(await _scanner.ScanAsync(_range.Text, _ports.Checked, progress, _scanCts.Token));
            _history.RecordScan(found);
            _newDevices = found.Count(d => !previous.Contains(d.IpAddress));
            _devices.Clear(); _devices.AddRange(found);
            _history.Save(found);
            _footer.Text = $"NETVISION • Last scan {DateTime.Now:HH:mm:ss} • {found.Count} online";
            _status.Text = $"Completed — {found.Count} online devices";
            RefreshGrid();
        }
        catch (OperationCanceledException) { _status.Text = "Scan cancelled"; }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Scan error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        finally { _scanCts.Dispose(); _scanCts = null; _scan.Text = "▶  Scan network"; }
    }

    private void RefreshGrid()
    {
        IEnumerable<NetworkDevice> data = _devices;
        string q = _filter.Text.Trim();
        if (q.Length > 0)
            data = data.Where(d => $"{d.IpAddress} {d.Hostname} {d.MacAddress} {d.Vendor} {d.DeviceType}".Contains(q, StringComparison.OrdinalIgnoreCase));

        // Grouping is applied first; the selected sort order is then used within the result.
        if (_group.SelectedItem?.ToString() == "Device type") data = data.OrderBy(d => d.DeviceType);
        else if (_group.SelectedItem?.ToString() == "Vendor") data = data.OrderBy(d => d.Vendor);
        else if (_group.SelectedItem?.ToString() == "Online status") data = data.OrderByDescending(d => d.IsOnline);

        IOrderedEnumerable<NetworkDevice> sorted = (_sort.SelectedItem?.ToString(), _sortDescending) switch
        {
            ("Hostname", false) => data.OrderBy(d => d.Hostname, StringComparer.OrdinalIgnoreCase),
            ("Hostname", true) => data.OrderByDescending(d => d.Hostname, StringComparer.OrdinalIgnoreCase),
            ("MAC address", false) => data.OrderBy(d => d.MacAddress, StringComparer.OrdinalIgnoreCase),
            ("MAC address", true) => data.OrderByDescending(d => d.MacAddress, StringComparer.OrdinalIgnoreCase),
            ("Vendor", false) => data.OrderBy(d => d.Vendor, StringComparer.OrdinalIgnoreCase),
            ("Vendor", true) => data.OrderByDescending(d => d.Vendor, StringComparer.OrdinalIgnoreCase),
            ("Device type", false) => data.OrderBy(d => d.DeviceType, StringComparer.OrdinalIgnoreCase),
            ("Device type", true) => data.OrderByDescending(d => d.DeviceType, StringComparer.OrdinalIgnoreCase),
            ("Status", false) => data.OrderBy(d => d.IsOnline),
            ("Status", true) => data.OrderByDescending(d => d.IsOnline),
            ("Ping", false) => data.OrderBy(d => d.PingMs ?? long.MaxValue),
            ("Ping", true) => data.OrderByDescending(d => d.PingMs ?? long.MinValue),
            ("Last seen", false) => data.OrderBy(d => d.LastSeen),
            ("Last seen", true) => data.OrderByDescending(d => d.LastSeen),
            ("Open ports", false) => data.OrderBy(d => d.OpenPorts.Count),
            ("Open ports", true) => data.OrderByDescending(d => d.OpenPorts.Count),
            (_, false) => data.OrderBy(d => IpSortKey(d.IpAddress)),
            _ => data.OrderByDescending(d => IpSortKey(d.IpAddress))
        };
        _binding.DataSource = sorted.ThenBy(d => IpSortKey(d.IpAddress)).ToList();
        _online.Text = _devices.Count.ToString();
        _total.Text = _devices.Count.ToString();
        _newCount.Text = _newDevices.ToString();
        UpdateActions();
    }

    private static uint IpSortKey(string ip)
    {
        if (!IPAddress.TryParse(ip, out var address)) return uint.MaxValue;
        var bytes = address.GetAddressBytes();
        if (bytes.Length != 4) return uint.MaxValue;
        return ((uint)bytes[0] << 24) | ((uint)bytes[1] << 16) | ((uint)bytes[2] << 8) | bytes[3];
    }

    private NetworkDevice? Selected => _grid.CurrentRow?.DataBoundItem as NetworkDevice;
    private void UpdateActions() { _export.Enabled = _devices.Count > 0; _detailsButton.Enabled = Selected != null; }
    private void GridCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (_grid.Columns[e.ColumnIndex].DataPropertyName == "Status" && e.Value?.ToString() == "Online")
            e.CellStyle.ForeColor = Color.FromArgb(34, 190, 130);
        if (_grid.Columns[e.ColumnIndex].DataPropertyName == "Status" && e.Value?.ToString() == "Offline")
            e.CellStyle.ForeColor = Color.FromArgb(225, 95, 95);
        if (_grid.Columns[e.ColumnIndex].DataPropertyName == "Vendor" && e.Value?.ToString() is "Unknown OUI" or "Unknown (no MAC)" or "Private / randomized MAC")
            e.CellStyle.ForeColor = Color.FromArgb(220, 160, 75);
    }

    private void OpenSelectedWeb()
    {
        if (Selected == null) return;
        try { Process.Start(new ProcessStartInfo($"http://{Selected.IpAddress}") { UseShellExecute = true }); }
        catch (Exception ex) { MessageBox.Show(ex.Message); }
    }
    private void OpenRdp()
    {
        if (Selected == null) return;
        try { Process.Start(new ProcessStartInfo("mstsc.exe", $"/v:{Selected.IpAddress}") { UseShellExecute = true }); }
        catch (Exception ex) { MessageBox.Show(ex.Message); }
    }
    private void CopySelectedIp() { if (Selected != null) Clipboard.SetText(Selected.IpAddress); }
    private void CopySelectedMac() { if (Selected != null && Selected.MacAddress.Length > 0) Clipboard.SetText(Selected.MacAddress); }

    private void Export()
    {
        if (_devices.Count == 0) return;
        using var dialog = new SaveFileDialog { Filter = "Excel workbook (*.xlsx)|*.xlsx", FileName = $"NetVision_{DateTime.Now:yyyyMMdd_HHmm}.xlsx" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try { ExcelExporter.Export(dialog.FileName, _devices); MessageBox.Show("Excel export completed.", "NetVision", MessageBoxButtons.OK, MessageBoxIcon.Information); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Export error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private void ShowDeviceDetails()
    {
        var device = Selected;
        if (device == null) return;
        using var dialog = new DeviceDetailsForm(device, _history.LoadDeviceHistory(device), _history.SaveDeviceMetadata, _dark);
        if (dialog.ShowDialog(this) == DialogResult.OK) RefreshGrid();
    }

    private void ShowHistory()
    {
        var history = _history.Load();
        var message = history.Count == 0 ? "No previous scan is stored yet." :
            string.Join(Environment.NewLine, history.OrderBy(d => d.IpAddress).Select(d => $"{d.IpAddress,-16} {d.Hostname,-28} {d.Vendor}"));
        MessageBox.Show(message, $"Previous snapshot — {history.Count} devices", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}