using NetVision.Models;

namespace NetVision;

public sealed class DeviceDetailsForm : Form
{
    private readonly NetworkDevice _device;
    private readonly Action<NetworkDevice> _save;
    private readonly TextBox _alias = new() { Dock = DockStyle.Fill };
    private readonly TextBox _location = new() { Dock = DockStyle.Fill };
    private readonly TextBox _category = new() { Dock = DockStyle.Fill };
    private readonly TextBox _notes = new() { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical };
    private readonly DataGridView _history = new();

    public DeviceDetailsForm(NetworkDevice device, IReadOnlyList<DeviceHistoryEntry> history, Action<NetworkDevice> save, bool dark)
    {
        _device = device;
        _save = save;
        Text = "Device details — " + (string.IsNullOrWhiteSpace(device.Alias) ? device.IpAddress : device.Alias);
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(920, 720);
        MinimumSize = new Size(780, 620);
        Font = new Font("Segoe UI", 9.5f);
        BackColor = dark ? Color.FromArgb(15, 19, 28) : Color.FromArgb(245, 247, 251);
        ForeColor = dark ? Color.FromArgb(231, 237, 247) : Color.FromArgb(32, 42, 58);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(22), ColumnCount = 1, RowCount = 4, BackColor = BackColor };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 90));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 190));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        Controls.Add(root);

        var heading = new Panel { Dock = DockStyle.Fill, BackColor = dark ? Color.FromArgb(24, 30, 42) : Color.White, Padding = new Padding(16) };
        heading.Controls.Add(new Label { Text = string.IsNullOrWhiteSpace(device.Alias) ? device.Hostname : device.Alias, Font = new Font("Segoe UI Semibold", 18), AutoSize = true, Location = new Point(14, 8), ForeColor = ForeColor });
        heading.Controls.Add(new Label { Text = $"{device.IpAddress}    •    {device.Vendor}    •    {device.DeviceType}    •    First seen: {(device.FirstSeen == DateTime.MinValue ? "Unknown" : device.FirstSeen.ToString("yyyy-MM-dd HH:mm"))}    •    Last seen: {device.LastSeen:yyyy-MM-dd HH:mm}", AutoSize = true, Location = new Point(16, 48), ForeColor = dark ? Color.FromArgb(145, 158, 180) : Color.FromArgb(105, 118, 138) });
        root.Controls.Add(heading, 0, 0);

        var editor = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, Padding = new Padding(0, 12, 0, 8) };
        editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 4; i++) editor.RowStyles.Add(new RowStyle(i == 3 ? SizeType.Percent : SizeType.Absolute, i == 3 ? 100 : 38));
        AddEditorRow(editor, 0, "Display name", _alias, device.Alias, dark);
        AddEditorRow(editor, 1, "Location", _location, device.Location, dark);
        AddEditorRow(editor, 2, "Category / tags", _category, device.Category, dark);
        AddEditorRow(editor, 3, "Notes", _notes, device.Notes, dark);
        root.Controls.Add(editor, 0, 1);

        var historyPanel = new Panel { Dock = DockStyle.Fill, BackColor = dark ? Color.FromArgb(24, 30, 42) : Color.White, Padding = new Padding(12) };
        historyPanel.Controls.Add(new Label { Text = "DEVICE ACTIVITY", AutoSize = true, Font = new Font("Segoe UI Semibold", 9), ForeColor = ForeColor, Dock = DockStyle.Top, Height = 28 });
        ConfigureHistoryGrid(dark);
        _history.DataSource = history.Select(x => new HistoryRow { Time = x.Timestamp, Event = x.Event, IP = x.IpAddress, Details = x.Details }).ToList();
        historyPanel.Controls.Add(_history);
        root.Controls.Add(historyPanel, 0, 2);

        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 10, 0, 0) };
        var saveButton = new Button { Text = "Save details", Width = 130, Height = 36, DialogResult = DialogResult.OK };
        var cancelButton = new Button { Text = "Close", Width = 100, Height = 36, DialogResult = DialogResult.Cancel };
        saveButton.Click += (_, _) =>
        {
            _device.Alias = _alias.Text.Trim();
            _device.Location = _location.Text.Trim();
            _device.Category = _category.Text.Trim();
            _device.Notes = _notes.Text.Trim();
            _save(_device);
        };
        StyleButton(saveButton, dark, true);
        StyleButton(cancelButton, dark, false);
        actions.Controls.Add(saveButton);
        actions.Controls.Add(cancelButton);
        root.Controls.Add(actions, 0, 3);
        AcceptButton = saveButton;
        CancelButton = cancelButton;
    }

    private void AddEditorRow(TableLayoutPanel panel, int row, string label, Control control, string value, bool dark)
    {
        if (control is TextBox text) text.Text = value;
        panel.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, ForeColor = ForeColor, Margin = new Padding(0, 8, 8, 4) }, 0, row);
        control.Margin = new Padding(0, 2, 0, 5);
        if (control is TextBox box)
        {
            box.BorderStyle = BorderStyle.FixedSingle;
            box.BackColor = dark ? Color.FromArgb(31, 39, 54) : Color.White;
            box.ForeColor = dark ? Color.FromArgb(231, 237, 247) : Color.FromArgb(32, 42, 58);
        }
        panel.Controls.Add(control, 1, row);
    }

    private void ConfigureHistoryGrid(bool dark)
    {
        _history.Dock = DockStyle.Fill;
        _history.ReadOnly = true;
        _history.AllowUserToAddRows = false;
        _history.AllowUserToDeleteRows = false;
        _history.AutoGenerateColumns = false;
        _history.RowHeadersVisible = false;
        _history.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _history.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _history.BackgroundColor = dark ? Color.FromArgb(24, 30, 42) : Color.White;
        _history.GridColor = dark ? Color.FromArgb(43, 52, 69) : Color.FromArgb(229, 234, 242);
        _history.EnableHeadersVisualStyles = false;
        _history.ColumnHeadersDefaultCellStyle.BackColor = dark ? Color.FromArgb(31, 39, 54) : Color.FromArgb(235, 240, 247);
        _history.ColumnHeadersDefaultCellStyle.ForeColor = dark ? Color.FromArgb(145, 158, 180) : Color.FromArgb(70, 82, 102);
        _history.DefaultCellStyle.BackColor = dark ? Color.FromArgb(24, 30, 42) : Color.White;
        _history.DefaultCellStyle.ForeColor = dark ? Color.FromArgb(231, 237, 247) : Color.FromArgb(32, 42, 58);
        _history.DefaultCellStyle.SelectionBackColor = dark ? Color.FromArgb(34, 66, 83) : Color.FromArgb(215, 237, 248);
        _history.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "TIME", DataPropertyName = "Time", FillWeight = 1.2f, DefaultCellStyle = new DataGridViewCellStyle { Format = "yyyy-MM-dd HH:mm:ss" } });
        _history.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "EVENT", DataPropertyName = "Event", FillWeight = .8f });
        _history.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "IP ADDRESS", DataPropertyName = "IP", FillWeight = .8f });
        _history.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "DETAILS", DataPropertyName = "Details", FillWeight = 1.8f });
    }

    private static void StyleButton(Button button, bool dark, bool primary)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.BackColor = primary
            ? Color.FromArgb(24, 132, 112)
            : dark ? Color.FromArgb(38, 51, 69) : Color.FromArgb(229, 237, 247);
        button.ForeColor = primary || dark ? Color.White : Color.FromArgb(32, 42, 58);
        button.Cursor = Cursors.Hand;
    }

    private sealed class HistoryRow
    {
        public DateTime Time { get; set; }
        public string Event { get; set; } = "";
        public string IP { get; set; } = "";
        public string Details { get; set; } = "";
    }
}