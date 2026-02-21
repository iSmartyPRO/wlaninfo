using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WlanInfo;

public partial class MainForm : Form
{
    // Dark blue theme
    private static readonly Color BackDark = Color.FromArgb(13, 27, 42);
    private static readonly Color PanelDark = Color.FromArgb(27, 38, 59);
    private static readonly Color PanelBorder = Color.FromArgb(65, 90, 119);
    private static readonly Color TextPrimary = Color.FromArgb(224, 225, 221);
    private static readonly Color TextSecondary = Color.FromArgb(147, 168, 199);
    private static readonly Color AccentCyan = Color.FromArgb(0, 180, 216);
    private static readonly Color SignalGood = Color.FromArgb(0, 212, 170);
    private static readonly Color SignalMid = Color.FromArgb(255, 183, 77);
    private static readonly Color SignalWeak = Color.FromArgb(239, 83, 80);

    private WlanService? _wlan;
    private readonly BssidLookupService _bssidLookup = new();
    private readonly System.Windows.Forms.Timer _refreshTimer = new() { Interval = 5000 };
    private readonly List<WlanInterfaceInfo> _interfaces = new();
    private readonly Panel _signalPanel;
    private readonly Label _signalLabel;
    private readonly TableLayoutPanel _grid;
    private ComboBox? _combo;
    private NumericUpDown? _refreshIntervalNud;
    private int _selectedIndex = 0;

    public MainForm()
    {
        Font = new Font("Segoe UI", 10f);
        Text = "WiFi — connection information";
        Size = new Size(960, 760);
        MinimumSize = new Size(760, 520);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = BackDark;
        ForeColor = TextPrimary;

        try
        {
            Icon = CreateWifiIcon();
        }
        catch { /* use default icon */ }

        var main = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(20, 16, 20, 20),
            RowCount = 4,
            ColumnCount = 1,
            BackColor = Color.Transparent
        };
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        main.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));

        var lblInterfaces = new Label
        {
            Text = "Interfaces",
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Font = new Font(Font.FontFamily, 10.5f, FontStyle.Bold),
            ForeColor = TextPrimary,
            BackColor = Color.Transparent
        };
        main.Controls.Add(lblInterfaces, 0, 0);

        _combo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Height = 34,
            Anchor = AnchorStyles.Left | AnchorStyles.Right,
            BackColor = PanelDark,
            ForeColor = TextPrimary,
            Font = new Font(Font.FontFamily, 10f)
        };
        _combo.FlatStyle = FlatStyle.Flat;
        _combo.SelectedIndexChanged += (_, _) =>
        {
            _selectedIndex = _combo.SelectedIndex;
            RefreshDetail();
        };
        main.Controls.Add(_combo, 0, 1);

        var scroll = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 4, 8, 0)
        };
        _grid = new TableLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            Padding = new Padding(0, 12, 0, 0),
            BackColor = Color.Transparent
        };
        _grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 320));
        _grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _grid.MinimumSize = new Size(860, 0);

        _signalPanel = new Panel
        {
            Height = 72,
            BackColor = PanelDark,
            Padding = new Padding(16, 12, 16, 12),
            Margin = new Padding(0, 0, 0, 12)
        };
        _signalLabel = new Label
        {
            AutoSize = true,
            Text = "Signal: —",
            Font = new Font(Font.FontFamily, 11f, FontStyle.Bold),
            ForeColor = TextPrimary,
            BackColor = Color.Transparent,
            Location = new Point(16, 12)
        };
        _signalPanel.Paint += PaintSignalBar;
        _signalPanel.Controls.Add(_signalLabel);

        var detailPanel = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, BackColor = Color.Transparent };
        detailPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 84));
        detailPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        detailPanel.Controls.Add(_signalPanel, 0, 0);
        detailPanel.Controls.Add(scroll, 0, 1);
        scroll.Controls.Add(_grid);
        main.Controls.Add(detailPanel, 0, 2);

        var bottomPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 16, 0, 0)
        };
        bottomPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        bottomPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        var rowRefresh = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 6, 0, 0)
        };
        var lblRefresh = new Label
        {
            Text = "Refresh interval (sec):",
            AutoSize = true,
            ForeColor = TextSecondary,
            BackColor = Color.Transparent,
            Font = new Font(Font.FontFamily, 10f),
            Margin = new Padding(0, 8, 12, 0)
        };
        _refreshIntervalNud = new NumericUpDown
        {
            Minimum = 1,
            Maximum = 60,
            Value = 5,
            Width = 56,
            Height = 28,
            BackColor = PanelDark,
            ForeColor = TextPrimary,
            Font = new Font(Font.FontFamily, 10f),
            BorderStyle = BorderStyle.FixedSingle
        };
        _refreshIntervalNud.ValueChanged += (_, _) =>
        {
            _refreshTimer.Interval = (int)_refreshIntervalNud!.Value * 1000;
        };
        rowRefresh.Controls.Add(lblRefresh);
        rowRefresh.Controls.Add(_refreshIntervalNud);
        bottomPanel.Controls.Add(rowRefresh, 0, 0);
        var btnSaveHtml = new Button
        {
            Text = "Save to HTML",
            Height = 36,
            MinimumSize = new Size(180, 0),
            AutoSize = true,
            Padding = new Padding(20, 0, 20, 0),
            BackColor = PanelBorder,
            ForeColor = TextPrimary,
            FlatStyle = FlatStyle.Flat,
            Font = new Font(Font.FontFamily, 10f),
            Anchor = AnchorStyles.Left
        };
        btnSaveHtml.FlatAppearance.BorderColor = AccentCyan;
        btnSaveHtml.FlatAppearance.MouseOverBackColor = Color.FromArgb(55, 100, 140);
        btnSaveHtml.Click += (_, _) => SaveStateToHtml();
        bottomPanel.Controls.Add(btnSaveHtml, 0, 1);
        main.Controls.Add(bottomPanel, 0, 3);

        _refreshTimer.Tick += (_, _) =>
        {
            RefreshInterfaces();
            RefreshDetail();
        };

        Controls.Add(main);
        Load += OnLoad;
        FormClosing += (_, _) =>
        {
            _refreshTimer.Stop();
            _wlan?.Dispose();
        };
    }

    private void OnLoad(object? sender, EventArgs e)
    {
        if (_wlan == null)
        {
            try
            {
                _wlan = new WlanService();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to initialize WLAN API.\n\n{ex.Message}\n\nEnsure the WLAN AutoConfig service is running and a wireless adapter is present.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        RefreshInterfaces();
        if (_combo != null && _combo.Items.Count > 0)
        {
            _combo.SelectedIndex = 0;
            _selectedIndex = 0;
        }
        RefreshDetail();
        _refreshTimer.Start();
    }

    private static Icon CreateWifiIcon()
    {
        const int size = 32;
        using var bmp = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using var brush = new SolidBrush(AccentCyan);
            float cx = size / 2f;
            float cy = size / 2f;
            float r = 3f;
            g.FillEllipse(brush, cx - r, cy - r, r * 2, r * 2);
            for (int i = 0; i < 3; i++)
            {
                float radius = 6f + i * 6f;
                float thickness = 2.5f;
                using var pen = new Pen(AccentCyan, thickness);
                g.DrawArc(pen, cx - radius, cy - radius - 4f, radius * 2, radius * 2, 225, 90);
            }
        }
        var hIcon = bmp.GetHicon();
        try
        {
            return (Icon)Icon.FromHandle(hIcon).Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto)]
    private static extern bool DestroyIcon(IntPtr handle);

    private void RefreshInterfaces()
    {
        if (_wlan == null) return;
        try
        {
            _interfaces.Clear();
            _interfaces.AddRange(_wlan.GetInterfaces());
        }
        catch (Exception ex)
        {
            _interfaces.Clear();
            MessageBox.Show($"Error getting interfaces: {ex.Message}", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        if (_combo != null)
        {
            _combo.BeginUpdate();
            _combo.Items.Clear();
            foreach (var iface in _interfaces)
                _combo.Items.Add($"{iface.Name} — {iface.State}");
            _combo.EndUpdate();
            if (_selectedIndex >= 0 && _selectedIndex < _combo.Items.Count)
                _combo.SelectedIndex = _selectedIndex;
            else if (_combo.Items.Count > 0)
                _combo.SelectedIndex = 0;
        }
    }

    private void RefreshDetail()
    {
        _grid.SuspendLayout();
        _grid.Controls.Clear();
        _grid.RowCount = 0;
        _grid.RowStyles.Clear();

        if (_selectedIndex < 0 || _selectedIndex >= _interfaces.Count)
        {
            AddRow("No data", "Select an interface.");
            _signalPanel.Visible = false;
            return;
        }

        var iface = _interfaces[_selectedIndex];

        AddRow("Name", iface.Name);
        AddRow("Description", iface.Description);
        AddRow("GUID", iface.Guid.ToString());
        AddRow("Physical address", iface.PhysicalAddress);
        AddRow("Interface type", "Primary");
        AddRow("State", iface.State);

        if (iface.Connection != null)
        {
            var conn = iface.Connection;
            AddRow("SSID", conn.Ssid);
            AddRow("AP BSSID", conn.Bssid);

            var bssidInfo = _bssidLookup?.GetByBssid(conn.Bssid);
            if (bssidInfo != null && !string.IsNullOrWhiteSpace(bssidInfo.Name))
            {
                AddRow("Access point (by BSSID)", bssidInfo.Name);
                if (!string.IsNullOrWhiteSpace(bssidInfo.Description))
                    AddRow("Access point description", bssidInfo.Description);
            }

            AddRow("Band", iface.Band);
            AddRow("Channel", iface.Channel > 0 ? iface.Channel.ToString() : "—");
            AddRow("Network type", conn.BssType);
            AddRow("Radio type", conn.PhyType);
            AddRow("Authentication", conn.Auth);
            AddRow("Cipher", conn.Cipher);
            AddRow("Connection mode", conn.ConnectionMode);
            AddRow("Receive rate (Mbps)", conn.RxRateMbps.ToString());
            AddRow("Transmit rate (Mbps)", conn.TxRateMbps.ToString());
            AddRow("Signal", $"{conn.SignalQuality}%");
            AddRow("RSSI", iface.Rssi != 0 ? iface.Rssi.ToString() : WlanHelpers.SignalQualityToRssi(conn.SignalQuality).ToString());
            AddRow("Profile", conn.Profile);
        }

        _signalPanel.Visible = iface.Connection != null;
        if (iface.Connection != null)
        {
            _signalLabel.Text = $"Signal: {iface.Connection.SignalQuality}%";
            _signalPanel.Invalidate();
        }

        _grid.ResumeLayout(true);
    }

    private static string HtmlEscape(string? s)
    {
        if (string.IsNullOrEmpty(s)) return "—";
        return s
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\"", "&quot;");
    }

    private List<(string Label, string Value)> GetStateRows(WlanInterfaceInfo iface)
    {
        var rows = new List<(string, string)>
        {
            ("Name", iface.Name),
            ("Description", iface.Description),
            ("GUID", iface.Guid.ToString()),
            ("Physical address", iface.PhysicalAddress),
            ("Interface type", "Primary"),
            ("State", iface.State)
        };
        if (iface.Connection != null)
        {
            var conn = iface.Connection;
            rows.Add(("SSID", conn.Ssid));
            rows.Add(("AP BSSID", conn.Bssid));
            var bssidInfo = _bssidLookup?.GetByBssid(conn.Bssid);
            if (bssidInfo != null && !string.IsNullOrWhiteSpace(bssidInfo.Name))
            {
                rows.Add(("Access point (by BSSID)", bssidInfo.Name));
                if (!string.IsNullOrWhiteSpace(bssidInfo.Description))
                    rows.Add(("Access point description", bssidInfo.Description));
            }
            rows.Add(("Band", iface.Band));
            rows.Add(("Channel", iface.Channel > 0 ? iface.Channel.ToString() : "—"));
            rows.Add(("Network type", conn.BssType));
            rows.Add(("Radio type", conn.PhyType));
            rows.Add(("Authentication", conn.Auth));
            rows.Add(("Cipher", conn.Cipher));
            rows.Add(("Connection mode", conn.ConnectionMode));
            rows.Add(("Receive rate (Mbps)", conn.RxRateMbps.ToString()));
            rows.Add(("Transmit rate (Mbps)", conn.TxRateMbps.ToString()));
            rows.Add(("Signal", $"{conn.SignalQuality}%"));
            rows.Add(("RSSI", iface.Rssi != 0 ? iface.Rssi.ToString() : WlanHelpers.SignalQualityToRssi(conn.SignalQuality).ToString()));
            rows.Add(("Profile", conn.Profile));
        }
        return rows;
    }

    private void SaveStateToHtml()
    {
        if (_selectedIndex < 0 || _selectedIndex >= _interfaces.Count)
        {
            MessageBox.Show("Select an interface to save.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var iface = _interfaces[_selectedIndex];
        var rows = GetStateRows(iface);
        uint signalQuality = iface.Connection?.SignalQuality ?? 0;
        if (signalQuality > 100) signalQuality = 100;

        using var sfd = new SaveFileDialog
        {
            Filter = "HTML (*.html)|*.html|All files (*.*)|*.*",
            DefaultExt = "html",
            FileName = $"WlanInfo_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.html",
            Title = "Save state to HTML"
        };
        if (sfd.ShowDialog() != DialogResult.OK) return;

        var sb = new System.Text.StringBuilder();
        sb.Append("<!DOCTYPE html><html lang=\"en\"><head><meta charset=\"utf-8\"><title>WiFi — connection information</title>");
        sb.Append("<style>");
        sb.Append("body{font-family:'Segoe UI',sans-serif;background:#0d1b2a;color:#e0e1dd;margin:24px;}");
        sb.Append("h1{font-size:1.25rem;margin-bottom:8px;}");
        sb.Append(".meta{color:#93a8c7;margin-bottom:20px;}");
        sb.Append("table{border-collapse:collapse;width:100%;max-width:720px;}");
        sb.Append("th,td{border:1px solid #415a77;padding:12px 16px;text-align:left;vertical-align:top;}");
        sb.Append("th{background:#1b263b;color:#93a8c7;font-weight:600;}");
        sb.Append("td:first-child{width:280px;}");
        sb.Append(".bar{height:20px;background:#2d3748;border-radius:10px;overflow:hidden;margin-top:8px;max-width:320px;}");
        sb.Append(".bar-fill{height:100%;border-radius:10px;}");
        sb.Append("</style></head><body>");
        sb.Append("<h1>WiFi — connection information</h1>");
        sb.Append($"<p class=\"meta\">Saved: {DateTime.Now:yyyy-MM-dd HH:mm:ss} · Interface: {HtmlEscape(iface.Name)}</p>");
        sb.Append("<table><thead><tr><th>Parameter</th><th>Value</th></tr></thead><tbody>");
        foreach (var (label, value) in rows)
        {
            sb.Append($"<tr><td>{HtmlEscape(label)}</td><td>{HtmlEscape(value)}</td></tr>");
        }
        sb.Append("</tbody></table>");
        if (iface.Connection != null)
        {
            string barColor = signalQuality >= 70 ? "#00d4aa" : signalQuality >= 40 ? "#ffb74d" : "#ef5350";
            sb.Append($"<p style=\"margin-top:20px;\"><strong>Signal:</strong> {signalQuality}%</p>");
            sb.Append($"<div class=\"bar\"><div class=\"bar-fill\" style=\"width:{signalQuality}%;background:{barColor};\"></div></div>");
        }
        sb.Append("</body></html>");

        try
        {
            File.WriteAllText(sfd.FileName, sb.ToString(), System.Text.Encoding.UTF8);
            MessageBox.Show($"File saved:\n{sfd.FileName}", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to save file.\n\n{ex.Message}", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void AddRow(string label, string value)
    {
        int r = _grid.RowCount;
        _grid.RowCount = r + 1;
        const int rowHeight = 56;
        _grid.RowStyles.Add(new RowStyle(SizeType.Absolute, rowHeight));
        var lbl = new Label
        {
            Text = label + ":",
            Dock = DockStyle.Fill,
            ForeColor = TextSecondary,
            BackColor = Color.Transparent,
            Font = new Font(Font.FontFamily, 9.5f),
            Padding = new Padding(0, 14, 20, 14),
            AutoEllipsis = true,
            TextAlign = ContentAlignment.TopLeft,
            MinimumSize = new Size(0, 28)
        };
        var val = new Label
        {
            Text = value ?? "—",
            Dock = DockStyle.Fill,
            ForeColor = TextPrimary,
            BackColor = Color.Transparent,
            Font = new Font(Font.FontFamily, 10f),
            Padding = new Padding(0, 14, 0, 14),
            AutoEllipsis = true,
            TextAlign = ContentAlignment.TopLeft,
            MinimumSize = new Size(0, 28)
        };
        _grid.Controls.Add(lbl, 0, r);
        _grid.Controls.Add(val, 1, r);
    }

    private void PaintSignalBar(object? sender, PaintEventArgs e)
    {
        var panel = (Panel)sender!;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;

        if (_selectedIndex < 0 || _selectedIndex >= _interfaces.Count) return;
        var iface = _interfaces[_selectedIndex];
        uint q = iface.Connection?.SignalQuality ?? 0;
        if (q > 100) q = 100;

        int left = 16;
        int barTop = 38;
        int barHeight = 20;
        int barWidth = Math.Max(120, panel.Width - left - 24);
        int radius = 10;

        // Фон полосы (скруглённый)
        using (var path = CreateRoundedRect(left, barTop, barWidth, barHeight, radius))
        using (var backBrush = new SolidBrush(Color.FromArgb(45, 55, 72)))
        {
            g.FillPath(backBrush, path);
        }

        // Цвет по качеству
        Color barColor = q >= 70 ? SignalGood : q >= 40 ? SignalMid : SignalWeak;
        int fillW = (int)(barWidth * q / 100.0);
        if (fillW > 0)
        {
            int fillRadius = fillW >= barHeight ? radius : Math.Min(radius, fillW / 2);
            using (var path = CreateRoundedRect(left, barTop, fillW, barHeight, fillRadius))
            using (var barBrush = new SolidBrush(barColor))
            {
                g.FillPath(barBrush, path);
            }
        }

        // Сегменты «как у WiFi» — 5 вертикальных полосок справа от полосы
        int segX = left + barWidth + 14;
        int segW = 4;
        int segGap = 3;
        int segH0 = 8;
        int segHStep = 6;
        int segBaseY = barTop + barHeight - segH0;
        int activeSegments = q >= 95 ? 5 : q >= 75 ? 4 : q >= 50 ? 3 : q >= 25 ? 2 : 1;
        for (int i = 0; i < 5; i++)
        {
            int h = segH0 + i * segHStep;
            int y = barTop + barHeight - h;
            int x = segX + i * (segW + segGap);
            bool on = (5 - i) <= activeSegments;
            using var segBrush = new SolidBrush(on ? barColor : Color.FromArgb(50, 60, 78));
            g.FillRectangle(segBrush, x, y, segW, h);
        }
    }

    private static GraphicsPath CreateRoundedRect(int x, int y, int w, int h, int r)
    {
        var path = new GraphicsPath();
        if (r <= 0 || w < 2 * r || h < 2 * r)
        {
            path.AddRectangle(new Rectangle(x, y, w, h));
            return path;
        }
        path.AddArc(x, y, r * 2, r * 2, 180, 90);
        path.AddArc(x + w - r * 2, y, r * 2, r * 2, 270, 90);
        path.AddArc(x + w - r * 2, y + h - r * 2, r * 2, r * 2, 0, 90);
        path.AddArc(x, y + h - r * 2, r * 2, r * 2, 90, 90);
        path.CloseFigure();
        return path;
    }
}
