using System.Text.RegularExpressions;

namespace XefwwConfigEditor;

public partial class Form1 : Form
{
    // Theme (blue/white to match app icon)
    private readonly Color Bg = Color.FromArgb(12, 16, 22);
    private readonly Color Panel = Color.FromArgb(20, 27, 37);
    private readonly Color Panel2 = Color.FromArgb(28, 38, 52);
    private readonly Color Line = Color.FromArgb(45, 62, 84);
    private readonly Color TextCol = Color.FromArgb(236, 242, 248);
    private readonly Color Muted = Color.FromArgb(156, 173, 191);
    private readonly Color Accent = Color.FromArgb(66, 150, 255);
    private readonly Color Accent2 = Color.FromArgb(24, 92, 196);
    private readonly Color GreenBtn = Color.FromArgb(22, 118, 82);
    private readonly Color SideInput = Color.FromArgb(32, 44, 62);

    private readonly Dictionary<string, string> S = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Control> Inputs = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, TableLayoutPanel> TabGrids = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, TabPage> TabPages = new(StringComparer.OrdinalIgnoreCase);
    private string activePreset = "competitive";

    private TextBox txtGamePath = null!;
    private TextBox txtConfigDir = null!;
    private TextBox txtLaunchArgs = null!;
    private CheckBox chkAutoApply = null!;
    private CheckBox chkLockConfig = null!;
    private ComboBox cmbPreset = null!;
    private Label lblPresetNote = null!;
    private Label lblStatus = null!;
    private Label lblWatcher = null!;
    private TabControl tabs = null!;
    private System.Windows.Forms.Timer watchTimer = null!;
    private bool wasGameRunning;

    private bool isSyncingInputs;
    private bool launchArgsEdited;
    private bool isApplyingStartup;
    private bool isApplyingConfig;

    private string AppDataDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XefwwConfigEditor");
    private string BackupsDir => Path.Combine(AppDataDir, "backups");
    private string ProfilesDir => Path.Combine(AppDataDir, "profiles");
    private string AppSettingsFile => Path.Combine(AppDataDir, "appsettings.json");

    public Form1()
    {
        BuildUi();
        BuildAllSections();
        LoadDefaults("competitive");
        LoadAppSettings();
        RefreshAllInputs();
        UpdateGeneratedPreview();
    }

    private void BuildUi()
    {
        Text = "Xefww ConfigEditor";
        Width = 1460;
        Height = 920;
        MinimumSize = new Size(1200, 760);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Bg;
        ForeColor = TextCol;
        Font = new Font("Segoe UI", 9.5f);
        try { Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath ?? Application.ExecutablePath); } catch { }

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Bg, Margin = new Padding(0), Padding = new Padding(0) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 380f));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        Controls.Add(root);

        BuildSidebar(root);

        tabs = new TabControl
        {
            Dock = DockStyle.Fill,
            DrawMode = TabDrawMode.OwnerDrawFixed,
            SizeMode = TabSizeMode.Fixed,
            ItemSize = new Size(116, 34),
            BackColor = Panel,
            ForeColor = TextCol,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Padding = new Point(12, 6)
        };
        tabs.DrawItem += Tabs_DrawItem;
        tabs.Paint += (s, e) => PaintTabStripGaps(e.Graphics);
        tabs.Resize += (s, e) => tabs.Invalidate();
        root.Controls.Add(tabs, 1, 0);

        AddTab("display", "1. Display");
        AddTab("fov", "2. FOV & View");
        AddTab("textures", "3. Textures");
        AddTab("shadows", "4. Shadows");
        AddTab("effects", "5. Effects");
        AddTab("performance", "6. Performance");
        AddTab("hud", "7. HUD & QoL");
        AddTab("input", "8. Input & Launch");
        AddTab("extras", "9. Extras");

        FormClosing += (s, e) =>
        {
            try { SaveAppSettings(); } catch { }
            try { watchTimer.Stop(); } catch { }
        };

        watchTimer = new System.Windows.Forms.Timer { Interval = 3000 };
        watchTimer.Tick += WatchGame;
        watchTimer.Start();
        DisableMnemonics(this);
    }

    // Strip rectangles outside individual tabs (left/top/right/bottom gaps). Disjoint from GetTabRect(i),
    // so Paint and DrawItem can run in ANY order without erasing each other.
    private void PaintTabStripGaps(Graphics g)
    {
        int count = tabs.TabCount;
        if (count <= 0 || tabs.Width <= 0) return;

        int stripBottom = Math.Max(tabs.ItemSize.Height + 4, tabs.DisplayRectangle.Top);
        int left = tabs.GetTabRect(0).Left;
        int right = tabs.GetTabRect(count - 1).Right;
        int top = tabs.GetTabRect(0).Top;
        int bottom = tabs.GetTabRect(count - 1).Bottom;

        using var bg = new SolidBrush(Bg);
        // Left margin, right margin, top sliver, bottom sliver — none overlap any GetTabRect(i).
        g.FillRectangle(bg, 0, 0, left, stripBottom);
        g.FillRectangle(bg, right, 0, Math.Max(0, tabs.Width - right), stripBottom);
        g.FillRectangle(bg, left, 0, Math.Max(0, right - left), Math.Max(0, top));
        if (stripBottom > bottom)
            g.FillRectangle(bg, left, bottom, Math.Max(0, right - left), stripBottom - bottom);

        using var pen = new Pen(Line);
        g.DrawLine(pen, 0, stripBottom - 1, tabs.Width, stripBottom - 1);
    }

    private void Tabs_DrawItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= tabs.TabCount) return;

        // Draw ONLY this tab's own rectangle (never fill (0,0,tabs.Width,...) here: Windows paints
        // tabs in arbitrary order, so filling the whole strip erases tabs drawn earlier).
        var r = tabs.GetTabRect(e.Index);
        using (var cellBg = new SolidBrush(Bg))
            e.Graphics.FillRectangle(cellBg, r);

        bool sel = e.Index == tabs.SelectedIndex;
        var card = new Rectangle(r.X + 2, r.Y + 1, r.Width - 4, r.Height - 3);
        using (var b = new SolidBrush(sel ? Accent2 : Panel2))
            e.Graphics.FillRectangle(b, card);
        using (var pen = new Pen(sel ? Accent : Color.FromArgb(72, 100, 136)))
            e.Graphics.DrawRectangle(pen, card.X, card.Y, card.Width - 1, card.Height - 1);

        string text = tabs.TabPages[e.Index].Text;
        Font font = new Font("Segoe UI", 9f, FontStyle.Bold);
        while (font.Size > 7.5f && TextRenderer.MeasureText(text, font, new Size(10000, 1000), TextFormatFlags.NoPrefix).Width > card.Width - 10)
        {
            float next = font.Size - 0.5f;
            font.Dispose();
            font = new Font("Segoe UI", next, FontStyle.Bold);
        }
        using (font)
        {
            TextRenderer.DrawText(e.Graphics, text, font, card, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    private void BuildSidebar(TableLayoutPanel root)
    {
        var side = new Panel { Dock = DockStyle.Fill, BackColor = Panel, AutoScroll = true, Margin = new Padding(0), Padding = new Padding(0) };
        root.Controls.Add(side, 0, 0);

        var canvas = new Panel { Width = 378, Height = 940, BackColor = Panel, Location = new Point(0, 0) };
        side.Controls.Add(canvas);
        side.Resize += (s, e) => { canvas.Width = Math.Max(360, side.ClientSize.Width); };

        var logo = new Panel { Size = new Size(46, 46), Location = new Point(16, 14), BackColor = Accent2 };
        logo.Paint += (s, e) =>
        {
            using var f = new Font("Segoe UI", 22, FontStyle.Bold);
            TextRenderer.DrawText(e.Graphics, "X", f, new Rectangle(0, 0, 46, 46), Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        };
        canvas.Controls.Add(logo);
        canvas.Controls.Add(MkLabel("Xefww ConfigEditor", 72, 14, 290, 26, 14f, TextCol, true));
        canvas.Controls.Add(MkLabel("Apex Legends Config & Auto-Load", 72, 42, 290, 20, 8.5f, Muted, false));

        canvas.Controls.Add(MkLabel("Active Preset", 16, 74, 340, 20, 9f, Muted, true));
        cmbPreset = new ComboBox
        {
            Location = new Point(16, 96), Width = 340, Height = 28,
            DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat,
            BackColor = SideInput, ForeColor = TextCol
        };
        cmbPreset.Items.AddRange(new object[] { "Competitive / Potato (Max FPS & Visibility)", "Balanced (Visibility + Quality)", "Ultra (Max Visual Quality)" });
        cmbPreset.SelectedIndexChanged += (s, e) =>
        {
            if (isSyncingInputs) return;
            string p = cmbPreset.SelectedIndex == 1 ? "balanced" : cmbPreset.SelectedIndex == 2 ? "ultra" : "competitive";
            LoadDefaults(p);
            RefreshAllInputs();
            UpdateGeneratedPreview();
            SetStatus($"Preset loaded: {p} (click Apply or Auto-load to write).");
        };
        canvas.Controls.Add(cmbPreset);
        lblPresetNote = MkLabel("", 16, 128, 340, 52, 8.5f, Accent, false);
        lblPresetNote.MaximumSize = new Size(340, 56);
        canvas.Controls.Add(lblPresetNote);

        canvas.Controls.Add(MkLabel("Apex Game Folder or EXE", 16, 188, 340, 20, 9f, Muted, true));
        txtGamePath = MkSideBox(16, 210, 338);
        canvas.Controls.Add(txtGamePath);
        canvas.Controls.Add(MkBtn("Browse Folder", 16, 240, 112, 28, Panel2, (s, e) => BrowseGameFolder()));
        canvas.Controls.Add(MkBtn("Browse EXE", 134, 240, 104, 28, Panel2, (s, e) => BrowseGameExe()));
        canvas.Controls.Add(MkBtn("Auto-Find", 244, 240, 112, 28, Accent2, (s, e) => { AutoDetect(); RefreshAllInputs(); SaveAppSettings(); }));

        canvas.Controls.Add(MkLabel("Config Folder (Saved Games\\Respawn\\Apex\\local)", 16, 278, 344, 20, 9f, Muted, true));
        txtConfigDir = MkSideBox(16, 300, 338);
        canvas.Controls.Add(txtConfigDir);
        canvas.Controls.Add(MkBtn("Browse Config Folder", 16, 330, 200, 26, Panel2, (s, e) => BrowseConfigDir()));
        canvas.Controls.Add(MkBtn("Open Folder", 224, 330, 132, 26, Panel2, (s, e) => OpenConfigFolder()));

        canvas.Controls.Add(MkLabel("Launch Options (Steam / EA App)", 16, 366, 340, 20, 9f, Muted, true));
        txtLaunchArgs = MkSideBox(16, 388, 338);
        txtLaunchArgs.TextChanged += (s, e) =>
        {
            if (isSyncingInputs) return;
            launchArgsEdited = true;
            UpdateGeneratedPreview();
        };
        canvas.Controls.Add(txtLaunchArgs);
        canvas.Controls.Add(MkBtn("Reset Launch Args", 16, 418, 165, 25, Panel2, (s, e) => { launchArgsEdited = false; txtLaunchArgs.Text = BuildDefaultLaunchArgs(); UpdateGeneratedPreview(); }));

        chkAutoApply = new CheckBox { Text = "Auto-load & apply before Apex starts", Location = new Point(16, 450), Width = 340, Checked = true, ForeColor = TextCol, BackColor = Panel };
        chkLockConfig = new CheckBox { Text = "Lock videoconfig.txt (read-only after apply)", Location = new Point(16, 476), Width = 340, Checked = true, ForeColor = TextCol, BackColor = Panel };
        chkLockConfig.CheckedChanged += (s, e) =>
        {
            if (isSyncingInputs) return;
            SetControlText("config_lock_mode", chkLockConfig.Checked ? "ON (after apply)" : "OFF (unlocked)");
        };
        canvas.Controls.Add(chkAutoApply);
        canvas.Controls.Add(chkLockConfig);

        canvas.Controls.Add(MkBtn("APPLY CONFIG TO GAME", 16, 512, 340, 44, GreenBtn, (s, e) => ApplyConfig(), 11f, true));
        canvas.Controls.Add(MkBtn("LAUNCH APEX LEGENDS", 16, 564, 340, 44, Accent2, (s, e) => LaunchGame(), 11f, true));

        canvas.Controls.Add(MkBtn("Save Profile File", 16, 618, 166, 32, Panel2, (s, e) => SaveProfileDialog()));
        canvas.Controls.Add(MkBtn("Load Profile File", 190, 618, 166, 32, Panel2, (s, e) => LoadProfileDialog()));
        canvas.Controls.Add(MkBtn("Restore Backup", 16, 658, 166, 32, Panel2, (s, e) => ShowRestorePicker()));
        canvas.Controls.Add(MkBtn("Unlock Config", 190, 658, 166, 32, Panel2, (s, e) => UnlockConfigNow()));
        canvas.Controls.Add(MkBtn("Read Game Config", 16, 698, 166, 32, Panel2, (s, e) => ReadCurrentGameConfig()));
        canvas.Controls.Add(MkBtn("Refresh Backups", 190, 698, 166, 32, Panel2, (s, e) => { BackupAllConfigFiles(); SetStatus("Backed up current config files (originals preserved)."); }));
        canvas.Controls.Add(MkBtn("Sync Steam Launch Args (Steam closed)", 16, 738, 340, 32, Panel2, (s, e) => SyncSteamLaunchOptionsInteractive()));

        lblWatcher = MkLabel("Watcher: monitoring for Apex...", 16, 780, 340, 22, 8.5f, Muted, false);
        canvas.Controls.Add(lblWatcher);
        lblStatus = MkLabel("Ready. Config auto-loads before Apex starts when Auto-load is ON.", 16, 804, 340, 96, 8.5f, Accent, false);
        lblStatus.MaximumSize = new Size(340, 120);
        canvas.Controls.Add(lblStatus);
    }

    private Label MkLabel(string text, int x, int y, int w, int h, float size, Color color, bool bold)
    {
        return new Label
        {
            Text = text, Location = new Point(x, y), Size = new Size(w, h),
            Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
            ForeColor = color, BackColor = Color.Transparent
        };
    }

    private TextBox MkSideBox(int x, int y, int w)
    {
        return new TextBox { Location = new Point(x, y), Width = w, BackColor = SideInput, ForeColor = TextCol, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 9f) };
    }

    private Button MkBtn(string text, int x, int y, int w, int h, Color back, EventHandler onClick, float fontSize = 9f, bool bold = false)
    {
        var b = new Button
        {
            Text = text, Location = new Point(x, y), Size = new Size(w, h),
            FlatStyle = FlatStyle.Flat, BackColor = back, ForeColor = Color.White,
            Cursor = Cursors.Hand, Font = new Font("Segoe UI", fontSize, bold ? FontStyle.Bold : FontStyle.Regular),
            UseVisualStyleBackColor = false
        };
        b.FlatAppearance.BorderColor = Line;
        b.FlatAppearance.BorderSize = 1;
        b.Click += onClick;
        return b;
    }

    private void BuildAllSections()
    {
        SetTabHeader("display", "1) Display & Resolution", "Native, stretched (no black bars), window modes, adaptive resolution, FPS cap, Reflex.");

        AddSection("display", "1) Display & Resolution", "Native, stretched (no black bars), window modes, adaptive resolution, FPS cap, Reflex.", new[]
        {
            Setting("resolution_mode", "Resolution mode", new[] { "Native", "Stretched", "Custom" }),
            Setting("stretched_res", "Stretched resolution support (4:3, 5:4, 16:10)", new[] { "Off (Native)", "4:3 (1280x960)", "4:3 (1440x1080)", "4:3 (1024x768)", "5:4 (1280x1024)", "5:4 (1024x820)", "16:10 (1680x1050)", "16:10 (1728x1080)", "16:10 (1440x900)", "Custom stretched" }),
            Setting("display_mode", "Display Mode", new[] { "Fullscreen", "Borderless", "Windowed" }),
            Setting("resolution", "Resolution (Custom WxH / synced)", null),
            Setting("adaptive_resolution", "Adaptive Resolution / Dynamic Resolution", new[] { "Off", "On" }),
            Setting("adaptive_fps_target", "Target FPS / Adaptive Resolution FPS Target", null),
            Setting("fps_cap", "FPS Cap (including Unlimited / +fps_max 0)", new[] { "Unlimited (+fps_max 0)", "+fps_max 0", "300", "240", "190", "165", "144", "120", "60" }),
            Setting("vsync", "V-Sync", new[] { "Disabled", "Enabled" }),
            Setting("backbuffer", "Backbuffer Count", new[] { "1", "2", "3" }),
            Setting("gamma", "Gamma", new[] { "1.0", "1.2", "1.4", "1.6", "2.0" }),
            Setting("reflex", "NVIDIA Reflex", new[] { "Off", "On", "On + Boost" })
        });

        SetTabHeader("fov", "2) Field of View & View", "FOV up to 120°+ (beyond in-game 110 limit) via cl_fovScale in profile.cfg and autoexec.");
        AddSection("fov", "2) Field of View & View", "", new[]
        {
            Setting("fov", "Field of View (FOV) up to 120°+", new[] { "104", "110", "115", "118", "120" }),
            Setting("sprint_shake", "Sprint View Shake", new[] { "Minimal", "Low", "Default", "High" })
        });

        SetTabHeader("textures", "3) Textures", "Streaming budget (VRAM), detail (mat_picmip), anisotropic (mat_forceaniso), trilinear, streaming.");
        AddSection("textures", "3) Textures", "", new[]
        {
            Setting("texture_streaming_budget", "Texture Streaming Budget", new[] { "None", "2GB", "3GB", "4GB", "6GB", "8GB" }),
            Setting("texture_detail", "Texture Detail", new[] { "Low", "Medium", "High", "4", "2", "0" }),
            Setting("anisotropic", "Anisotropic Filtering", new[] { "Bilinear / 1x (Off)", "Trilinear", "2x", "4x", "8x", "16x" }),
            Setting("trilinear", "Trilinear Filtering", new[] { "Off", "On" }),
            Setting("dynamic_texture_streaming", "Dynamic Texture Streaming", new[] { "Off", "On" })
        });

        SetTabHeader("shadows", "4) Shadows", "Sun shadow coverage & detail, dynamic shadows, quality, spot shadow detail.");
        AddSection("shadows", "4) Shadows", "", new[]
        {
            Setting("sun_shadow_coverage", "Sun Shadow Coverage", new[] { "Off", "Low", "High" }),
            Setting("sun_shadow_resolution", "Sun Shadow Resolution / Sun Shadow Detail", new[] { "Low (256)", "Medium (512)", "High (1024)", "256", "512", "1024" }),
            Setting("dynamic_shadows", "Dynamic Shadows", new[] { "Off", "On" }),
            Setting("shadow_quality", "Shadow Quality", new[] { "Off", "Low", "Medium", "High" }),
            Setting("spot_shadow_detail", "Spot Shadow Detail", new[] { "Disabled", "Low", "High", "Medium" })
        });

        SetTabHeader("effects", "5) Effects & Lighting", "All 15+ lighting, particle, decal, ragdoll, LOD and fade controls — wired to real Apex keys.");
        AddSection("effects", "5) Effects & Lighting", "", new[]
        {
            Setting("ssao", "SSAO / Ambient Occlusion Quality", new[] { "Off", "On" }),
            Setting("volumetric_lighting", "Volumetric Lighting", new[] { "Disabled", "Enabled" }),
            Setting("volumetric_fog", "Volumetric Fog", new[] { "Disabled", "Enabled" }),
            Setting("anti_aliasing", "Anti-Aliasing", new[] { "None", "TSAA" }),
            Setting("particle_detail", "Particle Detail", new[] { "Low", "Medium", "High" }),
            Setting("particle_fallback_base", "Particle Fallback Base", null),
            Setting("particle_fallback_multiplier", "Particle Fallback Multiplier", null),
            Setting("surface_decals", "Surface Decals", new[] { "Off", "Low", "On" }),
            Setting("decal_limit", "Decal Limit (r_decals)", null),
            Setting("impact_marks", "Impact Marks", new[] { "Disabled", "Enabled" }),
            Setting("breakable_debris", "Breakable Debris", new[] { "Disabled", "Enabled" }),
            Setting("ragdoll_count", "Ragdoll Count", new[] { "0", "4", "8", "16" }),
            Setting("ragdoll_self_collision", "Ragdoll Self Collision", new[] { "Off", "On" }),
            Setting("lod_distance_scale", "LOD Distance Scale (r_lod_switch_scale)", null),
            Setting("model_detail", "Map Detail / Model Detail", new[] { "Low", "Medium", "High" }),
            Setting("fade_distance_scale", "Fade Distance Scale (fadeDistScale)", null)
        });

        SetTabHeader("performance", "6) Performance / Potato", "Preset mode & reversible engine potato tweaks (bloom, particles, cheap water, shadow updates).");
        AddSection("performance", "6) Performance / Potato", "", new[]
        {
            Setting("preset_mode", "Full Preset Mode (switches preset)", new[] { "Competitive / Potato", "Balanced", "Ultra" }),
            Setting("nvidia_potato", "Extra Potato Tweaks (engine cvars + NVIDIA CP tip)", new[] { "Off", "On" })
        });

        SetTabHeader("hud", "7) HUD & Quality of Life", "Hide HUD hotkey, reticle color, background audio, damage numbers, UI layout, chain heal, privacy.");
        AddSection("hud", "7) HUD & Quality of Life", "", new[]
        {
            Setting("hide_hud_hotkey", "Hide HUD Hotkey (toggle cl_drawhud)", new[] { "F10", "F9", "F8", "F11", "INSERT", "None" }),
            Setting("reticle_color", "Reticle / Crosshair Color (R G B or preset)", new[] { "Neon Green (0 255 100)", "Green (0 255 0)", "Red (255 0 0)", "Cyan (0 255 255)", "Yellow (255 255 0)", "Purple (190 0 255)", "Magenta (255 0 255)", "White (255 255 255)", "Orange (255 128 0)" }),
            Setting("background_audio", "Background Audio (sound without focus)", new[] { "Enabled", "Disabled" }),
            Setting("damage_numbers", "Damage Numbers", new[] { "On / Stacking", "Floating", "Both (Stacking + Floating)", "Off" }),
            Setting("ui_layout", "UI Layout Mode", new[] { "Default (Clean)", "Default", "Minimal HUD" }),
            Setting("chain_healing", "Chain Healing (Season 29 Gameplay option)", new[] { "Single", "Off", "Auto" }),
            Setting("telemetry_optout", "Telemetry / PIN Opt-Out (Privacy)", new[] { "Opt-out / Disabled", "Opt-in / Enabled" })
        });

        SetTabHeader("input", "8) Input & Launch", "Sensitivity, acceleration, Steam/EA launch options & config read-only lock.");
        AddSection("input", "8) Input & Launch", "", new[]
        {
            Setting("mouse_sensitivity", "Mouse Sensitivity", null),
            Setting("mouse_acceleration", "Mouse Acceleration (m_acceleration / m_customaccel)", new[] { "Off", "On" }),
            Setting("launch_options_mode", "Launch Options Mode (Steam / EA App)", new[] { "Enabled (Steam / EA App)", "Disabled" }),
            Setting("config_lock_mode", "Config Lock (read-only videoconfig.txt)", new[] { "ON (after apply)", "OFF (unlocked)" })
        });

        SetTabHeader("extras", "9) Extras", "Named profiles, vibrance/color controls, True Sens cm/360 calculator & original backups.");
        AddSection("extras", "9) Extras", "", new[]
        {
            Setting("saved_profiles", "Saved Profiles System", new[] { "Enabled", "Disabled" }),
            Setting("vibrance", "Vibrance Preset (syncs % below; NVIDIA CP button sets exact %)", new[] { "Vibrance 70%", "Vibrance 50% (Default)", "Vibrance 80%", "Vibrance 100%", "Off (50%)" }),
            Setting("vib_percent", "Digital Vibrance % (reference for NVIDIA Control Panel)", new[] { "50", "60", "70", "80", "100" }),
            Setting("vib_brightness", "Display Brightness % (applied live via GPU gamma ramp)", new[] { "95", "100", "102", "105", "110" }),
            Setting("vib_contrast", "Display Contrast % (applied live via GPU gamma ramp)", new[] { "100", "105", "108", "112", "120" }),
            Setting("vib_gamma", "Display Gamma (1.0 = neutral)", new[] { "0.9", "1.0", "1.1", "1.2" }),
            Setting("vib_temp", "Color Temperature K (6500 neutral, lower warmer)", new[] { "5500", "6000", "6500", "7000", "7500" }),
            Setting("true_sens", "True Sens / Measured Sensitivity Tools", new[] { "Enabled", "Open cm/360 Calculator...", "Disabled" }),
            Setting("restore_backup", "Restore Original Config Backup System", new[] { "Restore Original Backup...", "Choose Backup to Restore...", "Open Backups Folder" })
        });

        BuildExtrasTools();
    }

    private static (string key, string label, string[]? options) Setting(string key, string label, string[]? options) => (key, label, options);
}
