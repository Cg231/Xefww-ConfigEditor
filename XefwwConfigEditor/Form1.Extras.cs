using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;

namespace XefwwConfigEditor;

public partial class Form1
{
    private ComboBox? cmbProfileList;
    private TextBox txtProfileName = null!;

    private void BuildExtrasTools()
    {
        // 1) Saved Profiles panel
        var pProf = MakeToolPanel(
            "Saved Profiles — Named Profile Manager",
            "Profiles save all settings above plus game/config folders and launch options. Stored in %APPDATA%\\XefwwConfigEditor\\profiles.",
            118, out var profBody);

        var tProf = MakeToolGrid(5, 2, new[] { 23f, 27f, 17f, 16.5f, 16.5f });
        tProf.Controls.Add(ToolLbl("Saved profiles:"), 0, 0);
        cmbProfileList = new ComboBox
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(3, 5, 3, 3),
            DropDownStyle = ComboBoxStyle.DropDown,
            FlatStyle = FlatStyle.Flat,
            BackColor = SideInput,
            ForeColor = TextCol,
            Font = new Font("Segoe UI", 9.5f)
        };
        cmbProfileList.SelectedIndexChanged += (s, e) =>
        {
            if (!string.IsNullOrWhiteSpace(cmbProfileList.Text)) txtProfileName.Text = cmbProfileList.Text;
        };
        tProf.Controls.Add(cmbProfileList, 1, 0);
        tProf.Controls.Add(ToolBtn("Load", (s, e) => LoadNamedProfileByName(cmbProfileList.Text)), 2, 0);
        tProf.Controls.Add(ToolBtn("Delete", (s, e) => DeleteNamedProfile(cmbProfileList.Text)), 3, 0);
        tProf.Controls.Add(ToolBtn("Refresh List", (s, e) => RefreshProfileList()), 4, 0);

        tProf.Controls.Add(ToolLbl("New profile name:"), 0, 1);
        txtProfileName = new TextBox { Dock = DockStyle.Fill, Margin = new Padding(3, 4, 3, 4), BackColor = SideInput, ForeColor = TextCol, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 9.5f) };
        tProf.Controls.Add(txtProfileName, 1, 1);
        tProf.Controls.Add(ToolBtn("Save Profile", (s, e) =>
        {
            string n = string.IsNullOrWhiteSpace(txtProfileName.Text) ? cmbProfileList.Text : txtProfileName.Text;
            SaveNamedProfile(n);
        }), 2, 1);
        tProf.Controls.Add(ToolBtn("Save to File...", (s, e) => SaveProfileDialog()), 3, 1);
        tProf.Controls.Add(ToolBtn("Load from File...", (s, e) => LoadProfileDialog()), 4, 1);
        profBody.Controls.Add(tProf);
        AddFullWidthRow("extras", pProf, 118);

        // 2) Vibrance / Display colors panel
        var pVib = MakeToolPanel(
            "Vibrance & Display Color Engine (Live GPU Gamma Ramp + NVIDIA Digital Vibrance)",
            "Brightness / Contrast / Gamma / Color Temp apply live to the screen below. Digital Vibrance % is a driver setting — open NVIDIA Control Panel with one click.",
            118, out var vibBody);
        var tVib = MakeToolGrid(4, 2, new[] { 25f, 25f, 25f, 25f });
        tVib.Controls.Add(ToolBtn("Apply Display Colors Now", (s, e) => ApplyDisplayColors(false)), 0, 0);
        tVib.Controls.Add(ToolBtn("Reset Display Colors (Default)", (s, e) => ResetDisplayColors()), 1, 0);
        tVib.Controls.Add(ToolBtn("Open NVIDIA Vibrance Panel", (s, e) => OpenNvidiaControlPanel()), 2, 0);
        tVib.Controls.Add(ToolBtn("Apply Config + Colors", (s, e) => ApplyConfig()), 3, 0);

        var vibNote = new Label
        {
            Text = "Live preview: Brightness and Contrast are % around neutral (100%), Gamma 1.0 is neutral, Temp 6500K is neutral white (lower = warmer, higher = cooler). Vibrance % = Digital Vibrance in NVIDIA CP (50% = default).",
            Dock = DockStyle.Fill,
            ForeColor = Muted,
            Font = new Font("Segoe UI", 8.5f),
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(4, 0, 4, 0)
        };
        tVib.Controls.Add(vibNote, 0, 1);
        tVib.SetColumnSpan(vibNote, 4);
        vibBody.Controls.Add(tVib);
        AddFullWidthRow("extras", pVib, 118);

        // 3) True Sens panel
        var pSens = MakeToolPanel(
            "True Sens — Sensitivity & Physical cm/360 Tools",
            "Calculate exact sensitivity for a target cm per 360° turn, or enter how many centimetres your mouse physically moved for one 360° to find your true sensitivity.",
            96, out var sensBody);
        var tSens = MakeToolGrid(4, 1, new[] { 25f, 25f, 25f, 25f });
        var sensInfo = new Label
        {
            Text = "Formula: cm/360 = (360 × 2.54) ÷ (Sensitivity × 0.022 yaw × DPI).\nExamples: 800 DPI + sens 1.2 = ~43.3 cm/360; 30 cm/360 at 800 DPI = ~1.73 sens.",
            Dock = DockStyle.Fill,
            ForeColor = TextCol,
            Font = new Font("Segoe UI", 9f),
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(4)
        };
        tSens.Controls.Add(sensInfo, 0, 0);
        tSens.SetColumnSpan(sensInfo, 3);
        tSens.Controls.Add(ToolBtn("Open cm/360 Calculator...", (s, e) => ShowTrueSensTool(), true), 3, 0);
        sensBody.Controls.Add(tSens);
        AddFullWidthRow("extras", pSens, 96);

        // 4) Restore / Backup panel
        var pBak = MakeToolPanel(
            "Restore Original Config Backup System",
            "Protected .original files are created ONCE and never overwritten. Dated snapshots are also saved automatically and deduplicated when nothing changed.",
            118, out var bakBody);
        var tBak = MakeToolGrid(4, 2, new[] { 25f, 25f, 25f, 25f });
        tBak.Controls.Add(ToolBtn("Restore Original (.original)", (s, e) => RestoreOriginalBackups(), true), 0, 0);
        tBak.Controls.Add(ToolBtn("Choose Backup to Restore...", (s, e) => ShowRestorePicker()), 1, 0);
        tBak.Controls.Add(ToolBtn("Open Backups Folder", (s, e) => OpenBackupsFolder()), 2, 0);
        tBak.Controls.Add(ToolBtn("Backup Current Files Now", (s, e) =>
        {
            BackupAllConfigFiles();
            SetStatus("Backup snapshot complete. Protected .original backups were NOT overwritten.");
        }), 3, 0);

        var bakNote = new Label
        {
            Text = "Location: " + BackupsDir + "  |  Restore Original also pauses Auto-load and unlocks videoconfig.txt so your restored files stay untouched.",
            Dock = DockStyle.Fill,
            ForeColor = Muted,
            Font = new Font("Segoe UI", 8.5f),
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(4, 0, 4, 0)
        };
        tBak.Controls.Add(bakNote, 0, 1);
        tBak.SetColumnSpan(bakNote, 4);
        bakBody.Controls.Add(tBak);
        AddFullWidthRow("extras", pBak, 118);
    }

    private Panel MakeToolPanel(string title, string subtitle, int height, out Panel body)
    {
        var p = new Panel { BackColor = Panel, Margin = new Padding(8, 6, 8, 6) };
        p.Paint += (s, e) => { using var pen = new Pen(Line); e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1); };

        body = new Panel { Dock = DockStyle.Fill, BackColor = Panel, Padding = new Padding(4, 0, 4, 4) };
        var lblSub = new Label { Text = subtitle, Dock = DockStyle.Top, Height = 24, ForeColor = Muted, Font = new Font("Segoe UI", 8.5f), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 8, 0) };
        var lblTitle = new Label { Text = title, Dock = DockStyle.Top, Height = 24, ForeColor = Accent, Font = new Font("Segoe UI", 10f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 2, 8, 0) };

        p.Controls.Add(body);
        p.Controls.Add(lblSub);
        p.Controls.Add(lblTitle);
        return p;
    }

    private static TableLayoutPanel MakeToolGrid(int cols, int rows, float[] colPercents)
    {
        var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = cols, RowCount = rows, Margin = new Padding(0), Padding = new Padding(0) };
        for (int c = 0; c < cols; c++) t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, colPercents[c]));
        for (int r = 0; r < rows; r++) t.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / rows));
        return t;
    }

    private Label ToolLbl(string text) => new()
    {
        Text = text,
        Dock = DockStyle.Fill,
        ForeColor = TextCol,
        Font = new Font("Segoe UI", 9f, FontStyle.Bold),
        TextAlign = ContentAlignment.MiddleLeft,
        Margin = new Padding(4, 0, 2, 0)
    };

    private Button ToolBtn(string text, EventHandler click, bool highlight = false)
    {
        var b = new Button
        {
            Text = text,
            Dock = DockStyle.Fill,
            Margin = new Padding(3),
            FlatStyle = FlatStyle.Flat,
            BackColor = highlight ? Accent2 : Panel2,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9f, highlight ? FontStyle.Bold : FontStyle.Regular),
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        b.FlatAppearance.BorderColor = Line;
        b.FlatAppearance.BorderSize = 1;
        b.Click += click;
        return b;
    }

    private void ShowRestorePicker()
    {
        using var dlg = new Form
        {
            Text = "Choose a Config Backup to Restore — Xefww ConfigEditor",
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            Width = 820,
            Height = 560,
            BackColor = Bg,
            ForeColor = TextCol,
            Font = new Font("Segoe UI", 9.5f)
        };
        try { Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath ?? Application.ExecutablePath); } catch { }

        var entries = new List<string>();
        var ids = new List<string>();

        int origCount = BackupItems().Count(x => File.Exists(Path.Combine(BackupsDir, x.key + ".original")));
        if (origCount > 0)
        {
            ids.Add("ORIGINAL");
            entries.Add($"PROTECTED ORIGINAL (.original)   —   {origCount} pre-Xefww file(s) — never overwritten by newer backups");
        }

        int legacyCount = BackupItems().Count(x => File.Exists(Path.Combine(BackupsDir, x.key + ".backup")));
        if (legacyCount > 0)
        {
            ids.Add("LEGACY");
            entries.Add($"Legacy .backup files   —   {legacyCount} file(s) from earlier version");
        }

        foreach (string stamp in GetBackupTimestamps())
        {
            int cnt = BackupItems().Count(x => !string.IsNullOrEmpty(FindFileForKeyInGroup(x.key, stamp)));
            if (cnt == 0) continue;
            string nice = stamp;
            if (DateTime.TryParseExact(stamp, "yyyyMMdd_HHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                nice = dt.ToString("yyyy-MM-dd  HH:mm:ss");
            ids.Add(stamp);
            entries.Add($"{nice}   —   snapshot with {cnt} file(s)   (id: {stamp})");
        }

        var header = new Label
        {
            Text = "Select a backup below, then click Restore Selected.\nNewest backups are at the top. 'PROTECTED ORIGINAL' restores your untouched pre-Xefww files.",
            Dock = DockStyle.Top,
            Height = 56,
            ForeColor = TextCol,
            BackColor = Panel,
            Padding = new Padding(14, 10, 10, 0)
        };

        var list = new ListBox
        {
            Dock = DockStyle.Fill,
            BackColor = Panel,
            ForeColor = TextCol,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 10f),
            IntegralHeight = false,
            HorizontalScrollbar = true,
            Margin = new Padding(12)
        };
        list.Items.AddRange(entries.Cast<object>().ToArray());
        if (entries.Count > 0) list.SelectedIndex = 0;

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 60, BackColor = Panel };
        var btnRestore = MkBtn("Restore Selected", 14, 13, 210, 34, Accent2, (s, e) =>
        {
            if (list.SelectedIndex < 0 || list.SelectedIndex >= ids.Count) { MessageBox.Show("Select a backup from the list first."); return; }
            string id = ids[list.SelectedIndex];
            dlg.Close();
            if (id == "ORIGINAL") RestoreOriginalBackups();
            else RestoreTimestampGroup(id);
        }, 9.5f, true);
        var btnOriginal = MkBtn("Restore Original Now", 236, 13, 200, 34, GreenBtn, (s, e) => { dlg.Close(); RestoreOriginalBackups(); }, 9.5f, true);
        var btnFolder = MkBtn("Open Backups Folder", 448, 13, 190, 34, Panel2, (s, e) => OpenBackupsFolder());
        var btnCancel = MkBtn("Cancel", 654, 13, 132, 34, Panel2, (s, e) => dlg.Close());
        bottom.Controls.AddRange(new Control[] { btnRestore, btnOriginal, btnFolder, btnCancel });

        list.DoubleClick += (s, e) => { if (list.SelectedIndex >= 0) btnRestore.PerformClick(); };

        var midHost = new Panel { Dock = DockStyle.Fill, BackColor = Bg, Padding = new Padding(12, 10, 12, 10) };
        list.Dock = DockStyle.Fill;
        midHost.Controls.Add(list);
        if (entries.Count == 0)
        {
            var empty = new Label { Text = "No backups found yet in:\n" + BackupsDir + "\n\nBackups are created automatically on every Apply. Click 'Open Backups Folder' to view.", Dock = DockStyle.Top, Height = 90, ForeColor = Muted };
            midHost.Controls.Add(empty);
        }

        dlg.Controls.Add(midHost);
        dlg.Controls.Add(bottom);
        dlg.Controls.Add(header);
        DisableMnemonics(dlg);
        dlg.ShowDialog(this);
    }

    private void ShowTrueSensTool()
    {
        string cur = CleanFloatStr(Val("mouse_sensitivity", "1.2"), "1.2");
        using var f = new TrueSensForm(cur, newSens =>
        {
            SetControlText("mouse_sensitivity", newSens);
            SetStatus($"Mouse Sensitivity updated to {newSens} (click Apply or Launch to write to settings.cfg).");
        });
        f.ShowDialog(this);
    }

    // ---------- Live GPU gamma ramp (brightness / contrast / gamma / color temperature) ----------
    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern bool SetDeviceGammaRamp(IntPtr hDC, IntPtr lpRamp);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

    private void WriteGammaRamp(short[] values, out bool ok)
    {
        ok = false;
        IntPtr hdc = IntPtr.Zero;
        IntPtr buf = IntPtr.Zero;
        try
        {
            hdc = GetDC(IntPtr.Zero);
            if (hdc == IntPtr.Zero) return;
            buf = Marshal.AllocHGlobal(1536);
            for (int i = 0; i < 1536; i++) Marshal.WriteByte(buf, i, 0);
            for (int c = 0; c < 3; c++)
                for (int i = 0; i < 256; i++)
                    Marshal.WriteInt16(buf, c * 512 + i * 2, values[c * 256 + i]);
            ok = SetDeviceGammaRamp(hdc, buf);
        }
        finally
        {
            if (buf != IntPtr.Zero) Marshal.FreeHGlobal(buf);
            if (hdc != IntPtr.Zero) ReleaseDC(IntPtr.Zero, hdc);
        }
    }

    private void ApplyDisplayColors(bool silent = false)
    {
        double bright = Math.Clamp(ParseDoubleSafe(Val("vib_brightness", "102"), 102) / 100.0, 0.4, 1.5);
        double contrast = Math.Clamp(ParseDoubleSafe(Val("vib_contrast", "108"), 108) / 100.0, 0.4, 2.0);
        double gamma = Math.Clamp(ParseDoubleSafe(Val("vib_gamma", "1.0"), 1.0), 0.3, 3.0);
        double temp = Math.Clamp(ParseDoubleSafe(Val("vib_temp", "6500"), 6500), 2000, 12000);

        double rGain = 1.0, gGain = 1.0, bGain = 1.0;
        if (temp < 6500)
        {
            double k = temp / 6500.0;
            gGain = 0.55 + 0.45 * k;
            bGain = 0.15 + 0.85 * k * k;
        }
        else if (temp > 6500)
        {
            double k = temp / 6500.0 - 1.0;
            rGain = Math.Max(0.70, 1.0 - 0.35 * k);
            gGain = Math.Max(0.85, 1.0 - 0.12 * k);
            bGain = 1.0;
        }

        var vals = new short[1536];
        double[] gains = { rGain, gGain, bGain };
        for (int c = 0; c < 3; c++)
        {
            for (int i = 0; i < 256; i++)
            {
                double x = i / 255.0;
                double v = Math.Pow(x, 1.0 / gamma);
                v = (v - 0.5) * contrast + 0.5;
                v *= bright;
                v *= gains[c];
                v = Math.Clamp(v, 0.0, 1.0);
                vals[c * 256 + i] = (short)Math.Round(v * 65535.0);
            }
        }

        WriteGammaRamp(vals, out bool ok);
        if (!silent)
        {
            if (ok)
            {
                SetStatus($"Live display colors applied: Brightness {bright * 100:0}% · Contrast {contrast * 100:0}% · Gamma {gamma:0.##} · {temp:0}K.");
                MessageBox.Show($"Display colors applied live!\n\nBrightness: {bright * 100:0}%\nContrast: {contrast * 100:0}%\nGamma: {gamma:0.##}\nColor temperature: {temp:0}K\n\nFor Digital Vibrance {Val("vib_percent", "70")}%, use the 'Open NVIDIA Vibrance Panel' button (driver setting).", "Display Colors", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show("Windows / your GPU driver rejected SetDeviceGammaRamp (some HDR or laptop hybrid-GPU drivers block gamma ramps).\nUse the NVIDIA Control Panel button to adjust Brightness, Contrast, Gamma and Digital Vibrance there instead.", "Display Colors", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    private void ResetDisplayColors()
    {
        var vals = new short[1536];
        for (int c = 0; c < 3; c++)
            for (int i = 0; i < 256; i++)
                vals[c * 256 + i] = (short)(i * 257);

        WriteGammaRamp(vals, out bool ok);
        SetStatus(ok ? "Display colors reset to Windows default (linear gamma ramp)." : "Driver rejected gamma reset; use NVIDIA Control Panel to reset.");
        MessageBox.Show(ok
            ? "Display colors reset to default (linear Windows gamma ramp).\nIf you changed Digital Vibrance in NVIDIA Control Panel, set it back to 50% there."
            : "Could not reset via gamma ramp on this GPU driver — reset colors in NVIDIA Control Panel.", "Reset Display Colors", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void OpenNvidiaControlPanel()
    {
        string nvcplui = "";
        string[] candidates =
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "NVIDIA Corporation", "Control Panel Client", "nvcplui.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "NVIDIA Corporation", "Control Panel Client", "nvcplui.exe"),
            @"C:\Program Files\NVIDIA Corporation\Control Panel Client\nvcplui.exe"
        };
        nvcplui = candidates.FirstOrDefault(File.Exists) ?? "";

        bool launched = false;
        if (!string.IsNullOrEmpty(nvcplui))
        {
            try { Process.Start(new ProcessStartInfo(nvcplui) { UseShellExecute = true }); launched = true; } catch { }
        }

        if (!launched)
        {
            // Try classic Control Panel applet, then Microsoft Store (DCH) NVIDIA Control Panel
            try
            {
                Process.Start(new ProcessStartInfo("rundll32.exe", "shell32.dll,Control_RunDLL nvcpl.cpl") { UseShellExecute = true });
                launched = true;
            }
            catch { }
        }
        if (!launched)
        {
            try
            {
                Process.Start(new ProcessStartInfo("explorer.exe", "shell:AppsFolder\\NVIDIACorp.NVIDIAControlPanel_56jybvy8sckqj!NVIDIACorp.NVIDIAControlPanel") { UseShellExecute = true });
                launched = true;
            }
            catch { }
        }

        string vibTarget = CleanFloatStr(Val("vib_percent", "70"), "70");
        MessageBox.Show(
            (launched ? "NVIDIA Control Panel launch requested.\n\n" : "Could not auto-open NVIDIA Control Panel — open it from your Windows Start Menu.\n\n") +
            "To set Digital Vibrance:\n1. Go to Display → Adjust desktop color settings.\n2. Under 'Apply the following enhancements', find Digital vibrance.\n3. Drag the slider from the default 50% to " + vibTarget + "% (common competitive values are 70%–100%), then click Apply.\n\n" +
            "Note: Digital Vibrance is an NVIDIA driver setting — Brightness, Contrast, Gamma and Color Temp in this app apply directly via Windows gamma ramp.",
            "NVIDIA Digital Vibrance", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
