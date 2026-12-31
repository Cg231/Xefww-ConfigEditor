using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace XefwwConfigEditor;

public class Form1 : Form
{
    // Blue/white theme to match icon
    private readonly Color Bg = Color.FromArgb(12, 16, 22);
    private readonly Color Panel = Color.FromArgb(20, 27, 37);
    private readonly Color Panel2 = Color.FromArgb(28, 38, 52);
    private readonly Color Line = Color.FromArgb(45, 62, 84);
    private readonly Color TextCol = Color.FromArgb(236, 242, 248);
    private readonly Color Muted = Color.FromArgb(156, 173, 191);
    private readonly Color Accent = Color.FromArgb(66, 150, 255);
    private readonly Color Accent2 = Color.FromArgb(24, 92, 196);

    private readonly Dictionary<string, string> S = new();
    private readonly Dictionary<string, Control> Inputs = new();
    private string activePreset = "competitive";

    private TextBox txtGamePath = null!;
    private TextBox txtConfigDir = null!;
    private TextBox txtLaunchArgs = null!;
    private CheckBox chkAutoApply = null!;
    private CheckBox chkLockConfig = null!;
    private Label lblStatus = null!;
    private Label lblWatcher = null!;
    private System.Windows.Forms.Timer watchTimer = null!;
    private bool wasGameRunning = false;
    private ComboBox cmbPreset = null!;
    private FlowLayoutPanel settingsHost = null!;

    private string AppDataDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XefwwConfigEditor");
    private string ProfilesDir => Path.Combine(AppDataDir, "profiles");
    private string BackupsDir => Path.Combine(AppDataDir, "backups");
    private string AppSettingsPath => Path.Combine(AppDataDir, "appsettings.json");

    public Form1() { BuildUi(); LoadDefaults("competitive"); LoadAppSettings(); RefreshAllInputs(); UpdateGeneratedPreview(); }

    private void BuildUi()
    {
        Text = "Xefww ConfigEditor - Apex Legends";
        BackColor = Bg; ForeColor = TextCol;
        MinimumSize = new Size(1240, 760); Size = new Size(1460, 900);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9f);
        try { Icon = new Icon(Path.Combine(AppContext.BaseDirectory, "app_icon.ico")); } catch { try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch {} }

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Bg };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 330));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(root);

        var side = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(10, 14, 20), Padding = new Padding(16), AutoScroll = true };
        root.Controls.Add(side, 0, 0);

        // Logo block
        var logo = new Panel { Size = new Size(46,46), Location = new Point(16,16), BackColor = Accent2 };
        logo.Paint += (s,e)=> { e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; using var b=new SolidBrush(Color.White); using var f=new Font("Segoe UI", 20, FontStyle.Bold); var sf=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}; e.Graphics.DrawString("X", f, b, new RectangleF(0,0,46,46), sf); };
        side.Controls.Add(logo);
        side.Controls.Add(new Label { Text = "Xefww ConfigEditor", Font = new Font("Segoe UI", 16, FontStyle.Bold), ForeColor = TextCol, AutoSize = true, Location = new Point(70, 14) });
        side.Controls.Add(new Label { Text = "Apex Legends PC Config Tool", ForeColor = Muted, AutoSize = true, Location = new Point(72, 44) });
        side.Controls.Add(new Label { Text = "DESKTOP APP  •  COMPETITIVE", ForeColor = Accent, AutoSize = true, Location = new Point(18, 74), Font = new Font("Segoe UI", 8, FontStyle.Bold) });

        int y = 106;
        side.Controls.Add(MakeSectionLabel("GAME & CONFIG", 18, y)); y += 26;
        side.Controls.Add(new Label { Text = "Game location (r5apex.exe) or game folder:", ForeColor = Muted, AutoSize = true, Location = new Point(18, y), MaximumSize=new Size(290,0) }); y += 34;
        txtGamePath = MakeTextBox(18, y, 200); side.Controls.Add(txtGamePath);
        var btnBrowseGame = MakeButton("File", 224, y-1, 42, 28); btnBrowseGame.Click += (s,e)=>BrowseGame(); side.Controls.Add(btnBrowseGame);
        var btnBrowseFolder = MakeButton("Folder", 270, y-1, 48, 28); btnBrowseFolder.Click += (s,e)=>BrowseGameFolder(); side.Controls.Add(btnBrowseFolder); y += 36;
        var btnAutoDetect = MakeAccentButton("Auto-Find Game & Config", 18, y, 300, 32); btnAutoDetect.Click += (s,e)=>AutoDetect(); side.Controls.Add(btnAutoDetect); y += 40;

        side.Controls.Add(new Label { Text = "Config folder (Saved Games\\Respawn\\Apex\\local):", ForeColor = Muted, AutoSize = true, Location = new Point(18, y), MaximumSize = new Size(290,0) }); y += 34;
        txtConfigDir = MakeTextBox(18, y, 250); side.Controls.Add(txtConfigDir);
        var btnBrowseCfg = MakeButton("...", 274, y-1, 44, 28); btnBrowseCfg.Click += (s,e)=>BrowseConfigDir(); side.Controls.Add(btnBrowseCfg); y += 38;

        side.Controls.Add(new Label { Text = "Launch options:", ForeColor = Muted, AutoSize = true, Location = new Point(18, y) }); y += 20;
        txtLaunchArgs = MakeTextBox(18, y, 300); txtLaunchArgs.Text = "+fps_max 0 -novid -dev +exec autoexec.cfg"; side.Controls.Add(txtLaunchArgs); y += 40;

        chkAutoApply = new CheckBox { Text = "Auto-apply config when Apex launches", ForeColor = TextCol, AutoSize = true, Location = new Point(18, y), Checked = true }; side.Controls.Add(chkAutoApply); y += 28;
        chkLockConfig = new CheckBox { Text = "Lock videoconfig.txt (read-only) after apply", ForeColor = TextCol, AutoSize = true, Location = new Point(18, y), Checked = true }; side.Controls.Add(chkLockConfig); y += 34;

        side.Controls.Add(MakeSectionLabel("PRESET", 18, y)); y += 26;
        cmbPreset = new ComboBox { Location = new Point(18, y), Width = 300, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Panel2, ForeColor = TextCol, FlatStyle = FlatStyle.Flat };
        cmbPreset.Items.AddRange(new object[] { "Competitive / Potato (Recommended)", "Balanced", "Ultra", "Restore Original Defaults" });
        cmbPreset.SelectedIndex = 0;
        cmbPreset.SelectedIndexChanged += (s,e)=> { var idx=cmbPreset.SelectedIndex; if(idx==0) LoadDefaults("competitive"); else if(idx==1) LoadDefaults("balanced"); else if(idx==2) LoadDefaults("ultra"); else RestoreOriginalDefaults(); RefreshAllInputs(); UpdateGeneratedPreview(); };
        side.Controls.Add(cmbPreset); y += 40;

        side.Controls.Add(MakeSectionLabel("ACTIONS", 18, y)); y += 26;
        var btnApply = MakeAccentButton("APPLY CONFIG TO GAME", 18, y, 300, 38); btnApply.Click += (s,e)=>ApplyConfig(); side.Controls.Add(btnApply); y += 44;
        var btnLaunch = MakeButton("LAUNCH APEX LEGENDS", 18, y, 300, 34); btnLaunch.Click += (s,e)=>LaunchGame(); side.Controls.Add(btnLaunch); y += 40;
        var btnSave = MakeButton("Save Profile", 18, y, 146, 30); btnSave.Click += (s,e)=>SaveProfile(); side.Controls.Add(btnSave);
        var btnLoad = MakeButton("Load Profile", 172, y, 146, 30); btnLoad.Click += (s,e)=>LoadProfile(); side.Controls.Add(btnLoad); y += 36;
        var btnBackup = MakeButton("Backup Configs", 18, y, 146, 30); btnBackup.Click += (s,e)=>BackupConfigs(); side.Controls.Add(btnBackup);
        var btnRestore = MakeButton("Restore Backup", 172, y, 146, 30); btnRestore.Click += (s,e)=>RestoreBackup(); side.Controls.Add(btnRestore); y += 36;
        var btnOpenFolder = MakeButton("Open Config Folder", 18, y, 300, 30); btnOpenFolder.Click += (s,e)=>OpenConfigFolder(); side.Controls.Add(btnOpenFolder); y += 42;

        lblWatcher = new Label { Text = "Watcher: waiting...", ForeColor = Muted, AutoSize = true, Location = new Point(18, y), MaximumSize = new Size(290,0) }; side.Controls.Add(lblWatcher); y += 24;
        lblStatus = new Label { Text = "Ready. Auto-find your game, pick a preset, then Apply or Launch.", ForeColor = Accent, AutoSize = true, Location = new Point(18, y), MaximumSize = new Size(290, 90) }; side.Controls.Add(lblStatus);

        // Main
        var main = new Panel { Dock = DockStyle.Fill, BackColor = Bg, AutoScroll = true };
        root.Controls.Add(main, 1, 0);

        var header = new Panel { Dock = DockStyle.Top, Height = 96, BackColor = Color.FromArgb(16, 28, 46), Padding = new Padding(20, 14, 20, 10) };
        header.Paint += (s,e)=> { using var p=new Pen(Color.FromArgb(40,90,160)); e.Graphics.DrawLine(p,0,header.Height-1,header.Width,header.Height-1); };
        main.Controls.Add(header);
        header.Controls.Add(new Label { Text = "Xefww ConfigEditor", Font = new Font("Segoe UI", 24, FontStyle.Bold), ForeColor = Color.White, AutoSize = true, Location = new Point(20, 10) });
        header.Controls.Add(new Label { Text = "Competitive Apex Legends config  •  Auto-find game  •  Apply on launch  •  Launch from app  •  All settings explicit", ForeColor = Color.FromArgb(180,205,235), AutoSize = true, Location = new Point(22, 58) });

        settingsHost = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(16), BackColor = Bg };
        main.Controls.Add(settingsHost);
        main.Controls.SetChildIndex(settingsHost, 0);

        BuildSettingsSections();
        watchTimer = new System.Windows.Forms.Timer { Interval = 2500 };
        watchTimer.Tick += (s,e)=>WatchGame();
        watchTimer.Start();
        FormClosing += (s,e)=>SaveAppSettings();
    }
    private Label MakeSectionLabel(string text, int x, int y) => new Label { Text = text, ForeColor = Color.FromArgb(127,147,168), Font = new Font("Segoe UI", 8, FontStyle.Bold), AutoSize = true, Location = new Point(x,y) };
    private TextBox MakeTextBox(int x,int y,int w) => new TextBox { Location = new Point(x,y), Width = w, BackColor = Panel2, ForeColor = TextCol, BorderStyle = BorderStyle.FixedSingle };
    private Button MakeButton(string text,int x,int y,int w,int h){ var b=new Button{Text=text,Location=new Point(x,y),Size=new Size(w,h),FlatStyle=FlatStyle.Flat,BackColor=Panel2,ForeColor=TextCol,Cursor=Cursors.Hand}; b.FlatAppearance.BorderColor=Line; return b; }
    private Button MakeAccentButton(string text,int x,int y,int w,int h){ var b=new Button{Text=text,Location=new Point(x,y),Size=new Size(w,h),FlatStyle=FlatStyle.Flat,BackColor=Accent2,ForeColor=Color.White,Font=new Font("Segoe UI",9,FontStyle.Bold),Cursor=Cursors.Hand}; b.FlatAppearance.BorderColor=Accent; return b; }

    private void BuildSettingsSections()
    {
        settingsHost.Controls.Clear(); settingsHost.SuspendLayout();
        AddSection("1) Display & Resolution", "Native/Fullscreen/low-latency competitive defaults.", new[] {
            Setting("resolution_mode","Resolution mode", new[]{"Native","Stretched","Custom"}),
            Setting("stretched_res","Stretched resolution support (4:3 / 5:4 / 16:10)", new[]{"Off (Native)","4:3 (1440x1080)","4:3 (1280x960)","5:4 (1280x1024)","16:10 (1680x1050)","16:10 (1728x1080)","Custom stretched"}),
            Setting("display_mode","Display Mode", new[]{"Fullscreen","Borderless","Windowed"}),
            Setting("resolution","Resolution (Native/Custom)", null),
            Setting("adaptive_resolution","Adaptive Resolution / Dynamic Resolution", new[]{"Off","On"}),
            Setting("adaptive_fps_target","Target FPS / Adaptive Resolution FPS Target", null),
            Setting("fps_cap","FPS Cap (including Unlimited / +fps_max 0)", new[]{"Unlimited (+fps_max 0)","+fps_max 0","300","240","190","165","144","120","60"}),
            Setting("vsync","V-Sync", new[]{"Disabled","Enabled"}),
            Setting("backbuffer","Backbuffer Count", new[]{"1","2","3"}),
            Setting("gamma","Gamma", null),
            Setting("reflex","NVIDIA Reflex", new[]{"Off","On","On + Boost"}),
        });
        AddSection("2) Field of View & View", "Max awareness, minimal camera shake.", new[] {
            Setting("fov","Field of View (FOV) up to 120° (beyond in-game 110)", new[]{"120","110","100","90","104","Custom (70-120)"}),
            Setting("sprint_shake","Sprint View Shake", new[]{"Minimal","Low","Default","High"}),
        });
        AddSection("3) Textures", "Balance VRAM and clarity.", new[] {
            Setting("texture_streaming_budget","Texture Streaming Budget", new[]{"None","2GB","3GB","4GB","6GB","8GB"}),
            Setting("texture_detail","Texture Detail", new[]{"Low","Medium","High"}),
            Setting("anisotropic","Anisotropic Filtering", new[]{"Bilinear / 1x","2x","4x","8x","16x"}),
            Setting("trilinear","Trilinear Filtering", new[]{"Off","On"}),
            Setting("dynamic_texture_streaming","Dynamic Texture Streaming", new[]{"Off","On"}),
        });
        AddSection("4) Shadows", "Shadows off = max FPS and less clutter.", new[] {
            Setting("sun_shadow_coverage","Sun Shadow Coverage", new[]{"Off","Low","High"}),
            Setting("sun_shadow_resolution","Sun Shadow Resolution / Sun Shadow Detail", new[]{"Low","Medium","High"}),
            Setting("dynamic_shadows","Dynamic Shadows", new[]{"Off","On"}),
            Setting("shadow_quality","Shadow Quality", new[]{"Low","Medium","High"}),
            Setting("spot_shadow_detail","Spot Shadow Detail", new[]{"Disabled","Low","High"}),
        });
        AddSection("5) Effects & Lighting", "Disable visual noise for clean fights.", new[] {
            Setting("ssao","SSAO / Ambient Occlusion Quality", new[]{"Off","On"}),
            Setting("volumetric_lighting","Volumetric Lighting", new[]{"Disabled","Enabled"}),
            Setting("volumetric_fog","Volumetric Fog", new[]{"Disabled","Enabled"}),
            Setting("anti_aliasing","Anti-Aliasing", new[]{"None","TSAA","MSAA","SMAA"}),
            Setting("particle_detail","Particle Detail", new[]{"Low","Medium","High"}),
            Setting("particle_fallback_base","Particle Fallback Base", null),
            Setting("particle_fallback_multiplier","Particle Fallback Multiplier", null),
            Setting("surface_decals","Surface Decals / Decal Limit", new[]{"Off","Low","On"}),
            Setting("decal_limit","Decal Limit", null),
            Setting("impact_marks","Impact Marks", new[]{"Disabled","Enabled"}),
            Setting("breakable_debris","Breakable Debris", new[]{"Disabled","Enabled"}),
            Setting("ragdoll_count","Ragdoll Count", null),
            Setting("ragdoll_self_collision","Ragdoll Self Collision", new[]{"Off","On"}),
            Setting("lod_distance_scale","LOD Distance Scale", null),
            Setting("model_detail","Map Detail / Model Detail", new[]{"Low","Medium","High"}),
            Setting("fade_distance_scale","Fade Distance Scale", null),
        });
        AddSection("6) Performance / Potato Options", "Preset modes and NVIDIA potato mode.", new[] {
            Setting("preset_mode","Full preset mode (Competitive/Potato, Balanced, Ultra)", new[]{"Competitive / Potato","Balanced","Ultra"}),
            Setting("nvidia_potato","NVIDIA Potato Graphics mode (Transparency Supersampling + LOD Bias)", new[]{"Off","On (NVIDIA only)"}),
        });
        AddSection("7) HUD & Quality of Life", "Visibility, convenience, privacy.", new[] {
            Setting("hide_hud_hotkey","Hide HUD hotkey", null),
            Setting("reticle_color","Reticle / Crosshair Color", null),
            Setting("background_audio","Background Audio (sound without focus)", new[]{"Enabled","Disabled"}),
            Setting("damage_numbers","Damage Numbers", new[]{"On / Stacking","Floating","Both","Off"}),
            Setting("ui_layout","UI Layout Mode", new[]{"Default (Clean)","Default","Custom"}),
            Setting("chain_healing","Chain Healing related options (if present)", new[]{"Enabled","Disabled","Auto"}),
            Setting("telemetry_optout","Telemetry / PIN opt-out (privacy)", new[]{"Opt-out / Disabled","Opt-in / Enabled"}),
        });
        AddSection("8) Input & Launch", "Aim consistency and startup.", new[] {
            Setting("mouse_sensitivity","Mouse Sensitivity", null),
            Setting("mouse_acceleration","Mouse Acceleration", new[]{"Off","On"}),
            Setting("launch_options_mode","Launch Options support (Steam / EA App)", new[]{"Enabled (Steam / EA App)","Disabled"}),
            Setting("config_lock_mode","Config lock (read-only videoconfig.txt)", new[]{"ON (after apply)","OFF"}),
        });
        AddSection("9) Extras", "Profiles, vibrance, True Sens, backup/restore.", new[] {
            Setting("saved_profiles","Saved Profiles system", new[]{"Enabled","Disabled"}),
            Setting("vibrance","Vibrance / Digital Vibrance (color, contrast, brightness, temperature)", null),
            Setting("true_sens","True Sens / measured sensitivity tools", new[]{"Enabled (measure cm/360)","Disabled"}),
            Setting("restore_backup","Restore original config files backup system", new[]{"Backup available (use buttons)","No backup yet"}),
        });
        settingsHost.ResumeLayout();
    }

    private (string key,string label,string[]? options) Setting(string key,string label,string[]? options) => (key,label,options);

    private void AddSection(string title, string desc, (string key,string label,string[]? options)[] items)
    {
        var panel = new Panel { Width = 980, AutoSize = true, BackColor = Panel, Margin = new Padding(0,0,0,14), Padding = new Padding(0) };
        panel.Paint += (s,e)=> { using var p=new Pen(Line); e.Graphics.DrawRectangle(p,0,0,panel.Width-1,panel.Height-1); };
        var head = new Panel { Dock = DockStyle.Top, Height = 54, BackColor = Color.FromArgb(24,36,52) };
        head.Controls.Add(new Label { Text = title, Font = new Font("Segoe UI", 11, FontStyle.Bold), ForeColor = TextCol, AutoSize = true, Location = new Point(12, 8) });
        head.Controls.Add(new Label { Text = desc, ForeColor = Muted, AutoSize = true, Location = new Point(13, 30) });
        panel.Controls.Add(head);
        var grid = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Padding = new Padding(10), BackColor = Panel };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        for (int i = 0; i < items.Length; i++)
        {
            if (i % 2 == 0) { grid.RowStyles.Add(new RowStyle(SizeType.AutoSize)); grid.RowCount++; }
            var it = items[i];
            var cell = new Panel { Dock = DockStyle.Fill, Padding = new Padding(6), AutoSize = true, MinimumSize = new Size(420, 58) };
            cell.Controls.Add(new Label { Text = it.label, ForeColor = TextCol, AutoSize = true, Location = new Point(4, 4), Font = new Font("Segoe UI", 9, FontStyle.Bold), MaximumSize = new Size(420,0) });
            Control input;
            if (it.options != null)
            {
                var cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 420, Location = new Point(4, 28), BackColor = Panel2, ForeColor = TextCol, FlatStyle = FlatStyle.Flat };
                cb.Items.AddRange(it.options);
                cb.SelectedIndexChanged += (s,e) => { S[it.key] = cb.SelectedItem?.ToString() ?? ""; if (it.key=="config_lock_mode") chkLockConfig.Checked = S[it.key].StartsWith("ON"); UpdateGeneratedPreview(); };
                input = cb;
            }
            else
            {
                var tb = new TextBox { Width = 420, Location = new Point(4, 28), BackColor = Color.FromArgb(15,22,32), ForeColor = TextCol, BorderStyle = BorderStyle.FixedSingle };
                tb.TextChanged += (s,e) => { S[it.key] = tb.Text; UpdateGeneratedPreview(); };
                input = tb;
            }
            cell.Controls.Add(input); Inputs[it.key] = input;
            grid.Controls.Add(cell, i % 2, grid.RowCount - 1);
        }
        panel.Controls.Add(grid); grid.BringToFront();
        panel.Height = head.Height + grid.PreferredSize.Height + 20;
        settingsHost.Controls.Add(panel);
    }
    private void LoadDefaults(string preset)
    {
        activePreset = preset; S.Clear();
        void D(string k,string v)=>S[k]=v;
        D("resolution_mode","Native"); D("stretched_res","Off (Native)"); D("display_mode","Fullscreen"); D("resolution","1920x1080 (Native / Custom)");
        D("adaptive_resolution","Off"); D("adaptive_fps_target","0"); D("fps_cap","Unlimited (+fps_max 0)"); D("vsync","Disabled"); D("backbuffer","1"); D("gamma","1.0"); D("reflex","On + Boost");
        D("fov","120"); D("sprint_shake","Minimal");
        D("texture_streaming_budget","4GB"); D("texture_detail","Low"); D("anisotropic","Bilinear / 1x"); D("trilinear","Off"); D("dynamic_texture_streaming","Off");
        D("sun_shadow_coverage","Off"); D("sun_shadow_resolution","Low"); D("dynamic_shadows","Off"); D("shadow_quality","Low"); D("spot_shadow_detail","Disabled");
        D("ssao","Off"); D("volumetric_lighting","Disabled"); D("volumetric_fog","Disabled"); D("anti_aliasing","None"); D("particle_detail","Low");
        D("particle_fallback_base","0"); D("particle_fallback_multiplier","0"); D("surface_decals","Off"); D("decal_limit","0"); D("impact_marks","Disabled");
        D("breakable_debris","Disabled"); D("ragdoll_count","0"); D("ragdoll_self_collision","Off"); D("lod_distance_scale","0.5"); D("model_detail","Low"); D("fade_distance_scale","0.5");
        D("preset_mode","Competitive / Potato"); D("nvidia_potato","Off");
        D("hide_hud_hotkey","F10"); D("reticle_color","Neon Green (0, 255, 100)"); D("background_audio","Enabled"); D("damage_numbers","On / Stacking"); D("ui_layout","Default (Clean)");
        D("chain_healing","Enabled"); D("telemetry_optout","Opt-out / Disabled");
        D("mouse_sensitivity","1.2 (set your own)"); D("mouse_acceleration","Off"); D("launch_options_mode","Enabled (Steam / EA App)"); D("config_lock_mode","ON (after apply)");
        D("saved_profiles","Enabled"); D("vibrance","Vibrance 70%, Color +15, Contrast +8, Brightness +2, Temp 6500K"); D("true_sens","Enabled (measure cm/360)"); D("restore_backup","Backup available (use buttons)");

        if (preset=="balanced") {
            D("texture_streaming_budget","4GB"); D("texture_detail","Medium"); D("anisotropic","4x"); D("trilinear","On");
            D("sun_shadow_coverage","Low"); D("sun_shadow_resolution","Low"); D("lod_distance_scale","0.8"); D("model_detail","Medium"); D("fade_distance_scale","0.8");
            D("surface_decals","Low"); D("decal_limit","64"); D("preset_mode","Balanced");
        } else if (preset=="ultra") {
            D("reflex","On"); D("fov","110"); D("sprint_shake","Default"); D("texture_streaming_budget","8GB"); D("texture_detail","High"); D("anisotropic","16x"); D("trilinear","On");
            D("dynamic_texture_streaming","On"); D("sun_shadow_coverage","High"); D("sun_shadow_resolution","High"); D("dynamic_shadows","On"); D("shadow_quality","High"); D("spot_shadow_detail","High");
            D("ssao","On"); D("volumetric_lighting","Enabled"); D("volumetric_fog","Enabled"); D("anti_aliasing","TSAA"); D("particle_detail","High"); D("particle_fallback_base","3"); D("particle_fallback_multiplier","1");
            D("surface_decals","On"); D("decal_limit","256"); D("impact_marks","Enabled"); D("breakable_debris","Enabled"); D("ragdoll_count","8"); D("ragdoll_self_collision","On");
            D("lod_distance_scale","1.0"); D("model_detail","High"); D("fade_distance_scale","1.0"); D("preset_mode","Ultra"); D("config_lock_mode","OFF"); D("vibrance","Optional (personal preference)");
        }
    }

    private void RestoreOriginalDefaults()
    {
        LoadDefaults("competitive");
        S["fov"]="110"; S["sprint_shake"]="Default"; S["texture_streaming_budget"]="4GB"; S["texture_detail"]="High"; S["anisotropic"]="8x"; S["trilinear"]="On"; S["dynamic_texture_streaming"]="On";
        S["sun_shadow_coverage"]="High"; S["sun_shadow_resolution"]="High"; S["dynamic_shadows"]="On"; S["shadow_quality"]="High"; S["spot_shadow_detail"]="High";
        S["ssao"]="On"; S["volumetric_lighting"]="Enabled"; S["volumetric_fog"]="Enabled"; S["anti_aliasing"]="TSAA"; S["particle_detail"]="High"; S["particle_fallback_base"]="3"; S["particle_fallback_multiplier"]="1";
        S["surface_decals"]="On"; S["decal_limit"]="256"; S["impact_marks"]="Enabled"; S["breakable_debris"]="Enabled"; S["ragdoll_count"]="8"; S["ragdoll_self_collision"]="On";
        S["lod_distance_scale"]="1.0"; S["model_detail"]="High"; S["fade_distance_scale"]="1.0"; S["nvidia_potato"]="Off"; S["reflex"]="On"; S["config_lock_mode"]="OFF"; S["preset_mode"]="Competitive / Potato";
        activePreset="defaults"; SetStatus("Original/default baseline restored in editor. Click Apply to write to game.");
    }

    private void RefreshAllInputs()
    {
        foreach (var kv in Inputs)
        {
            if (!S.TryGetValue(kv.Key, out var val)) continue;
            if (kv.Value is ComboBox cb) { int idx = cb.Items.IndexOf(val); if (idx>=0) cb.SelectedIndex=idx; else { cb.Items.Add(val); cb.SelectedItem=val; } }
            else if (kv.Value is TextBox tb) tb.Text = val;
        }
        chkLockConfig.Checked = S.TryGetValue("config_lock_mode", out var lm) && lm.StartsWith("ON");
    }
    private void UpdateGeneratedPreview(){ if (txtLaunchArgs!=null){ txtLaunchArgs.Text = $"{GetFpsMaxArg()} -novid -dev +exec autoexec.cfg"; } }
    private string GetFpsMaxArg(){ var cap=S.GetValueOrDefault("fps_cap","Unlimited (+fps_max 0)"); if (cap.Contains("Unlimited")||cap.Trim()=="+fps_max 0") return "+fps_max 0"; var d=new string(cap.Where(char.IsDigit).ToArray()); return "+fps_max " + (string.IsNullOrWhiteSpace(d)?"0":d); }
    private string GetConfigDir(){ var p=txtConfigDir.Text.Trim(); if(!string.IsNullOrWhiteSpace(p)) return p; return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Saved Games","Respawn","Apex","local"); }
    private string GetProfileDir(){ var local=GetConfigDir(); var apex=Directory.GetParent(local)?.FullName ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Saved Games","Respawn","Apex"); return Path.Combine(apex,"profile"); }

    private void AutoDetect()
    {
        var defaultCfg = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Saved Games", "Respawn", "Apex", "local");
        if (Directory.Exists(defaultCfg)) txtConfigDir.Text = defaultCfg; else txtConfigDir.Text = defaultCfg;

        string[] candidates = {
            @"C:\Program Files (x86)\Steam\steamapps\common\Apex Legends\r5apex.exe",
            @"D:\SteamLibrary\steamapps\common\Apex Legends\r5apex.exe",
            @"E:\SteamLibrary\steamapps\common\Apex Legends\r5apex.exe",
            @"F:\SteamLibrary\steamapps\common\Apex Legends\r5apex.exe",
            @"C:\Program Files\EA Games\Apex\r5apex.exe",
            @"D:\EA Games\Apex\r5apex.exe",
            @"C:\Program Files\Electronic Arts\Apex\r5apex.exe",
        };
        foreach (var c in candidates) { if (File.Exists(c)) { txtGamePath.Text = c; break; } }
        if (string.IsNullOrWhiteSpace(txtGamePath.Text) || !File.Exists(txtGamePath.Text))
        {
            try {
                var vdf = @"C:\Program Files (x86)\Steam\steamapps\libraryfolders.vdf";
                if (File.Exists(vdf)) {
                    var text = File.ReadAllText(vdf);
                    foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(text, "\"path\"\\s*\"([^\"]+)\"")) {
                        var p = m.Groups[1].Value.Replace("\\\\","\\");
                        var exe = Path.Combine(p, "steamapps","common","Apex Legends","r5apex.exe");
                        if (File.Exists(exe)) { txtGamePath.Text = exe; break; }
                    }
                }
            } catch {}
        }
        SaveAppSettings();
        SetStatus("Auto-find done. Verify paths, then Apply or Launch.");
    }

    private void BrowseGame() { using var dlg=new OpenFileDialog{Title="Select r5apex.exe",Filter="Apex Legends (r5apex.exe)|r5apex.exe|Exe files (*.exe)|*.exe|All files (*.*)|*.*"}; if(File.Exists(txtGamePath.Text)) dlg.InitialDirectory=Path.GetDirectoryName(txtGamePath.Text); if(dlg.ShowDialog()==DialogResult.OK){ txtGamePath.Text=dlg.FileName; SaveAppSettings(); } }
    private void BrowseGameFolder() { using var dlg=new FolderBrowserDialog{Description="Select your Apex Legends game folder (contains r5apex.exe)"}; if(Directory.Exists(txtGamePath.Text)) dlg.SelectedPath=txtGamePath.Text; else if(File.Exists(txtGamePath.Text)) dlg.SelectedPath=Path.GetDirectoryName(txtGamePath.Text)!; if(dlg.ShowDialog()==DialogResult.OK){ var exe=Path.Combine(dlg.SelectedPath,"r5apex.exe"); txtGamePath.Text = File.Exists(exe)? exe : dlg.SelectedPath; SaveAppSettings(); } }
    private void BrowseConfigDir() { using var dlg=new FolderBrowserDialog{Description="Select Apex local config folder (Saved Games\\Respawn\\Apex\\local)"}; if(Directory.Exists(txtConfigDir.Text)) dlg.SelectedPath=txtConfigDir.Text; if(dlg.ShowDialog()==DialogResult.OK){ txtConfigDir.Text=dlg.SelectedPath; SaveAppSettings(); } }
    private void ApplyConfig()
    {
        try {
            var cfgDir = GetConfigDir(); Directory.CreateDirectory(cfgDir); Directory.CreateDirectory(BackupsDir);
            BackupFileIfExists(Path.Combine(cfgDir,"videoconfig.txt")); BackupFileIfExists(Path.Combine(cfgDir,"settings.cfg")); BackupFileIfExists(Path.Combine(cfgDir,"autoexec.cfg"));
            var videoPath = Path.Combine(cfgDir,"videoconfig.txt"); UnlockFile(videoPath);
            File.WriteAllText(videoPath, BuildVideoConfig(), Encoding.UTF8);
            var autoexec = BuildAutoexec();
            File.WriteAllText(Path.Combine(cfgDir,"autoexec.cfg"), autoexec, Encoding.UTF8);
            // also write to game/cfg if game path known
            var gameExe = txtGamePath.Text.Trim();
            string gameDir = "";
            if (!string.IsNullOrWhiteSpace(gameExe)) {
                if (File.Exists(gameExe)) gameDir = Path.GetDirectoryName(gameExe) ?? "";
                else if (Directory.Exists(gameExe)) { gameDir = gameExe; var maybe = Path.Combine(gameExe,"r5apex.exe"); if (File.Exists(maybe)) txtGamePath.Text = maybe; }
            }
            if (!string.IsNullOrEmpty(gameDir)) { var gameCfg = Path.Combine(gameDir,"cfg"); if (Directory.Exists(gameCfg)) { try { File.WriteAllText(Path.Combine(gameCfg,"autoexec.cfg"), autoexec, Encoding.UTF8);} catch {} } }
            ApplySettingsCfg(Path.Combine(cfgDir,"settings.cfg"));
            if (chkLockConfig.Checked || S.GetValueOrDefault("config_lock_mode","").StartsWith("ON")) LockFile(videoPath);
            S["restore_backup"] = "Backup available (use buttons)"; RefreshAllInputs(); SaveAppSettings();
            SetStatus($"Applied config to: {cfgDir}" + (chkLockConfig.Checked ? "\nConfig locked (read-only)." : "\nConfig not locked."));
        } catch (Exception ex) { MessageBox.Show("Failed to apply config:\n"+ex.Message, "Xefww ConfigEditor", MessageBoxButtons.OK, MessageBoxIcon.Error); SetStatus("Apply failed: "+ex.Message); }
    }

    private void BackupFileIfExists(string path){ try { if(!File.Exists(path)) return; Directory.CreateDirectory(BackupsDir); var name=Path.GetFileName(path); File.Copy(path, Path.Combine(BackupsDir,name+".backup"), true); File.Copy(path, Path.Combine(BackupsDir,$"{Path.GetFileNameWithoutExtension(name)}_{DateTime.Now:yyyyMMdd_HHmmss}{Path.GetExtension(name)}"), true);} catch{} }
    private void BackupConfigs(){ try { var cfg=GetConfigDir(); BackupFileIfExists(Path.Combine(cfg,"videoconfig.txt")); BackupFileIfExists(Path.Combine(cfg,"settings.cfg")); BackupFileIfExists(Path.Combine(cfg,"autoexec.cfg")); SetStatus("Backup saved to: "+BackupsDir); MessageBox.Show("Backup saved to:\n"+BackupsDir,"Xefww ConfigEditor"); } catch(Exception ex){ MessageBox.Show("Backup failed: "+ex.Message);} }
    private int RestoreOne(string backup,string dest){ if(!File.Exists(backup)) return 0; UnlockFile(dest); Directory.CreateDirectory(Path.GetDirectoryName(dest)!); File.Copy(backup,dest,true); return 1; }
    private void RestoreBackup(){ try { var cfg=GetConfigDir(); int n=0; n+=RestoreOne(Path.Combine(BackupsDir,"videoconfig.txt.backup"), Path.Combine(cfg,"videoconfig.txt")); n+=RestoreOne(Path.Combine(BackupsDir,"settings.cfg.backup"), Path.Combine(cfg,"settings.cfg")); n+=RestoreOne(Path.Combine(BackupsDir,"autoexec.cfg.backup"), Path.Combine(cfg,"autoexec.cfg")); if(n==0){ MessageBox.Show("No backup found in:\n"+BackupsDir,"Restore",MessageBoxButtons.OK,MessageBoxIcon.Warning); return;} SetStatus($"Restored {n} file(s) from backup."); MessageBox.Show($"Restored {n} file(s).","Xefww ConfigEditor"); } catch(Exception ex){ MessageBox.Show("Restore failed: "+ex.Message);} }
    private void UnlockFile(string path){ try{ if(File.Exists(path)) File.SetAttributes(path, File.GetAttributes(path) & ~FileAttributes.ReadOnly);} catch{} }
    private void LockFile(string path){ try{ if(File.Exists(path)) File.SetAttributes(path, File.GetAttributes(path) | FileAttributes.ReadOnly);} catch{} }

    private void ApplySettingsCfg(string path)
    {
        try {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var lines = File.Exists(path) ? File.ReadAllLines(path).ToList() : new List<string>();
            void SetKv(string key,string value){ var idx=lines.FindIndex(l=>l.TrimStart().StartsWith(key+" ",StringComparison.OrdinalIgnoreCase)||l.TrimStart().StartsWith(key+"\t",StringComparison.OrdinalIgnoreCase)); var nl=$"{key}\t\t\"{value}\""; if(idx>=0) lines[idx]=nl; else lines.Add(nl); }
            var reflex=S.GetValueOrDefault("reflex","On + Boost"); var reflexVal = reflex.Contains("Boost")?"2": reflex.Contains("On")?"1":"0";
            SetKv("setting Reflex", reflexVal);
            File.WriteAllText(path, string.Join(Environment.NewLine, lines)+Environment.NewLine, Encoding.UTF8);
        } catch {}
    }

    private string BuildAutoexec()
    {
        var fov=S.GetValueOrDefault("fov","120");
        var fovScale = fov.Contains("120")?"1.7": fov.Contains("110")?"1.571428": fov.Contains("100")?"1.428571": fov.Contains("90")?"1.285714":"1.7";
        var sensRaw=S.GetValueOrDefault("mouse_sensitivity","1.2"); var sens=new string(sensRaw.TakeWhile(c=>char.IsDigit(c)||c=='.').ToArray()); if(string.IsNullOrWhiteSpace(sens)) sens="1.2";
        var accel=S.GetValueOrDefault("mouse_acceleration","Off").StartsWith("Off")?"0":"1";
        var shakeMinimal = S.GetValueOrDefault("sprint_shake","Minimal").Contains("Minimal")||S.GetValueOrDefault("sprint_shake","").Contains("Low");
        var sb=new StringBuilder();
        sb.AppendLine("// Xefww ConfigEditor - Generated autoexec.cfg");
        sb.AppendLine($"// Preset: {S.GetValueOrDefault("preset_mode",activePreset)}  |  {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine();
        sb.AppendLine("// FOV (menu caps at 110; 120 via cl_fovScale)");
        sb.AppendLine($"cl_fovScale \"{fovScale}\"    // {fov}");
        sb.AppendLine();
        if (shakeMinimal) { sb.AppendLine("cl_bob_lower_amt \"0\""); sb.AppendLine("cl_bobamt_lat \"0\""); sb.AppendLine("cl_bobamt_vert \"0\""); sb.AppendLine("cl_viewmodel_shift_left_amt \"0\""); sb.AppendLine("cl_viewmodel_shift_right_amt \"0\""); }
        else sb.AppendLine("// Sprint view shake: default");
        sb.AppendLine();
        sb.AppendLine($"m_acceleration \"{accel}\"");
        sb.AppendLine($"mouse_sensitivity \"{sens}\"");
        sb.AppendLine("rate \"128000\"");
        sb.AppendLine();
        sb.AppendLine(S.GetValueOrDefault("nvidia_potato","Off").StartsWith("On") ? "// NVIDIA Potato mode: ON (apply Transparency Supersampling + LOD Bias in NVIDIA Control Panel/Profile Inspector)" : "// NVIDIA Potato mode: Off");
        sb.AppendLine("// Launch option FPS cap: " + GetFpsMaxArg());
        return sb.ToString();
    }
    private string BuildVideoConfig()
    {
        string budget=S.GetValueOrDefault("texture_streaming_budget","4GB");
        string streamMemory = budget.Contains("8GB")?"8000000": budget.Contains("6GB")?"6000000": budget.Contains("4GB")?"4000000": budget.Contains("3GB")?"3000000": budget.Contains("2GB")?"2000000":"0";
        string texDetail = S.GetValueOrDefault("texture_detail","Low") switch {"Low"=>"4","Medium"=>"2","High"=>"0",_=>"4"};
        bool vsync=S.GetValueOrDefault("vsync","Disabled").StartsWith("Enabled");
        bool fullscreen=S.GetValueOrDefault("display_mode","Fullscreen").Contains("Fullscreen");
        bool borderless=S.GetValueOrDefault("display_mode","").Contains("Borderless");
        string backbuffer = DigitsOr(S.GetValueOrDefault("backbuffer","1"),"1");
        string gamma = DecimalOr(S.GetValueOrDefault("gamma","1.0"),"1.0");
        bool shadowsOff = S.GetValueOrDefault("sun_shadow_coverage","Off")=="Off" && S.GetValueOrDefault("dynamic_shadows","Off")=="Off";
        bool ssaoOff = S.GetValueOrDefault("ssao","Off")=="Off";
        bool volLight = S.GetValueOrDefault("volumetric_lighting","Disabled").StartsWith("Enabled");
        bool volFog = S.GetValueOrDefault("volumetric_fog","Disabled").StartsWith("Enabled");
        bool aaNone = S.GetValueOrDefault("anti_aliasing","None").StartsWith("None");
        string particleBase=DigitsOr(S.GetValueOrDefault("particle_fallback_base","0"),"0");
        string particleMult=DigitsOr(S.GetValueOrDefault("particle_fallback_multiplier","0"),"0");
        string ragdolls=DigitsOr(S.GetValueOrDefault("ragdoll_count","0"),"0");
        bool ragdollColl=S.GetValueOrDefault("ragdoll_self_collision","Off").StartsWith("On");
        string decalLimit=DigitsOr(S.GetValueOrDefault("decal_limit","0"), S.GetValueOrDefault("surface_decals","Off").StartsWith("Off")?"0":"256");
        bool impactMarks=S.GetValueOrDefault("impact_marks","Disabled").StartsWith("Enabled");
        bool debris=S.GetValueOrDefault("breakable_debris","Disabled").StartsWith("Enabled");
        string lod=DecimalOr(S.GetValueOrDefault("lod_distance_scale","0.5"),"0.5");
        bool dynStream=S.GetValueOrDefault("dynamic_texture_streaming","Off").StartsWith("On");
        bool adaptiveRes=S.GetValueOrDefault("adaptive_resolution","Off").StartsWith("On");
        string fpsTarget=DigitsOr(S.GetValueOrDefault("adaptive_fps_target","0"),"0");

        int width=1920,height=1080;
        try {
            var res=S.GetValueOrDefault("resolution","1920x1080");
            var m=System.Text.RegularExpressions.Regex.Match(res, "(\\d{3,5})\\s*[xX]\\s*(\\d{3,5})");
            if(m.Success){ width=int.Parse(m.Groups[1].Value); height=int.Parse(m.Groups[2].Value); }
            else { var sr=S.GetValueOrDefault("stretched_res",""); var m2=System.Text.RegularExpressions.Regex.Match(sr, "(\\d{3,5})\\s*[xX]\\s*(\\d{3,5})"); if(m2.Success){ width=int.Parse(m2.Groups[1].Value); height=int.Parse(m2.Groups[2].Value);} }
        } catch {}

        var sb=new StringBuilder();
        sb.AppendLine("\"VideoConfig\""); sb.AppendLine("{");
        void K(string k,string v)=>sb.AppendLine($"\t\"{k}\"\t\t\"{v}\"");
        K("setting.cl_gib_allow", debris?"1":"0");
        K("setting.cl_particle_fallback_base", particleBase);
        K("setting.cl_particle_fallback_multiplier", particleMult);
        K("setting.cl_ragdoll_maxcount", ragdolls);
        K("setting.cl_ragdoll_self_collision", ragdollColl?"1":"0");
        K("setting.r_decals", decalLimit);
        K("setting.r_lod_switch_scale", lod);
        K("setting.shadow_enable", shadowsOff?"0":"1");
        K("setting.shadow_depth_dimen_min", shadowsOff?"0":"256");
        K("setting.shadow_depth_upres_factor_max", shadowsOff?"0":"2");
        K("setting.shadow_maxdynamic", S.GetValueOrDefault("dynamic_shadows","Off").StartsWith("Off")?"0":"4");
        K("setting.ssao_enabled", ssaoOff?"0":"1");
        K("setting.modeldecals_forceAllowed", impactMarks?"1":"0");
        K("setting.dvs_enable", adaptiveRes?"1":"0");
        K("setting.dvs_gpuframetime_min", "1");
        K("setting.dvs_gpuframetime_max", fpsTarget=="0"?"1":fpsTarget);
        K("setting.defaultres", width.ToString());
        K("setting.defaultresheight", height.ToString());
        K("setting.fullscreen", fullscreen?"1":"0");
        K("setting.nowindowborder", borderless?"1":"0");
        K("setting.volumetric_lighting", volLight?"1":"0");
        K("setting.volumetric_fog", volFog?"1":"0");
        K("setting.mat_vsync_mode", vsync?"1":"0");
        K("setting.backbufferCount", backbuffer);
        K("setting.stream_memory", streamMemory);
        K("setting.mat_picmip", texDetail);
        K("setting.stream_enable", dynStream?"1":"0");
        K("setting.mat_antialias_mode", aaNone?"0":"12");
        K("setting.csm_enabled", S.GetValueOrDefault("sun_shadow_coverage","Off")=="Off"?"0":"1");
        K("setting.csm_coverage", S.GetValueOrDefault("sun_shadow_coverage","Off")=="High"?"2": S.GetValueOrDefault("sun_shadow_coverage","Off")=="Low"?"1":"0");
        K("setting.csm_quality_level", S.GetValueOrDefault("sun_shadow_resolution","Low")=="High"?"2": S.GetValueOrDefault("sun_shadow_resolution","Low")=="Medium"?"1":"0");
        K("setting.gamma", gamma);
        K("setting.configversion", "7");
        sb.AppendLine("}");
        return sb.ToString();
    }

    private static string DigitsOr(string s, string fallback) { var d=new string(s.Where(c=>char.IsDigit(c)||c=='-').ToArray()); return string.IsNullOrWhiteSpace(d)?fallback:d; }
    private static string DecimalOr(string s, string fallback) { var d=new string(s.Where(c=>char.IsDigit(c)||c=='.'||c=='-').ToArray()); return string.IsNullOrWhiteSpace(d)?fallback:d; }

    private void LaunchGame()
    {
        try {
            ApplyConfig(); // apply before launch so config loads for this game session
            var exe = txtGamePath.Text.Trim();
            var args = txtLaunchArgs.Text.Trim();
            if (!string.IsNullOrWhiteSpace(exe)) {
                if (Directory.Exists(exe)) { var maybe=Path.Combine(exe,"r5apex.exe"); if (File.Exists(maybe)) exe=maybe; }
                if (File.Exists(exe)) { Process.Start(new ProcessStartInfo{FileName=exe, Arguments=args, UseShellExecute=false, WorkingDirectory=Path.GetDirectoryName(exe)??""}); SetStatus("Applied config and launched Apex Legends."); return; }
            }
            Process.Start(new ProcessStartInfo{FileName="steam://rungameid/1172470//"+Uri.EscapeDataString(args), UseShellExecute=true});
            SetStatus("Applied config and launched Apex via Steam (set game path for direct launch).");
        } catch (Exception ex) { MessageBox.Show("Could not launch game:\n"+ex.Message+"\n\nUse Auto-Find or add your game folder/exe.", "Launch Game", MessageBoxButtons.OK, MessageBoxIcon.Warning); SetStatus("Launch failed: "+ex.Message); }
    }

    private void WatchGame()
    {
        bool running = Process.GetProcessesByName("r5apex").Any() || Process.GetProcessesByName("r5apex_dx12").Any();
        if (running && !wasGameRunning) {
            lblWatcher.Text = "Watcher: Apex detected (running)."; lblWatcher.ForeColor = Accent;
            if (chkAutoApply.Checked) { try { ApplyConfig(); SetStatus("Apex launch detected -> config auto-applied."); } catch(Exception ex){ SetStatus("Auto-apply failed: "+ex.Message); } }
        } else if (!running && wasGameRunning) { lblWatcher.Text="Watcher: Apex closed. Ready."; lblWatcher.ForeColor=Muted; }
        else if (!running) { lblWatcher.Text = chkAutoApply.Checked ? "Watcher: ON (auto-applies when Apex launches)" : "Watcher: OFF"; lblWatcher.ForeColor=Muted; }
        wasGameRunning = running;
    }

    private void OpenConfigFolder(){ try { var dir=GetConfigDir(); Directory.CreateDirectory(dir); Process.Start(new ProcessStartInfo{FileName=dir, UseShellExecute=true}); } catch(Exception ex){ MessageBox.Show("Could not open folder: "+ex.Message);} }

    private void SaveProfile(){ try { Directory.CreateDirectory(ProfilesDir); using var dlg=new SaveFileDialog{Title="Save Xefww Profile",Filter="JSON profile (*.json)|*.json",InitialDirectory=ProfilesDir,FileName=$"xefww-{activePreset}-profile.json"}; if(dlg.ShowDialog()!=DialogResult.OK) return; var data=new Dictionary<string,object?>{["app"]="Xefww ConfigEditor",["version"]="1.0.0",["preset"]=activePreset,["exportedAt"]=DateTime.Now.ToString("s"),["values"]=S,["gamePath"]=txtGamePath.Text,["configDir"]=txtConfigDir.Text,["launchArgs"]=txtLaunchArgs.Text}; File.WriteAllText(dlg.FileName, JsonSerializer.Serialize(data,new JsonSerializerOptions{WriteIndented=true})); SetStatus("Profile saved: "+dlg.FileName);} catch(Exception ex){ MessageBox.Show("Save failed: "+ex.Message);} }
    private void LoadProfile(){ try { Directory.CreateDirectory(ProfilesDir); using var dlg=new OpenFileDialog{Title="Load Xefww Profile",Filter="JSON profile (*.json)|*.json",InitialDirectory=ProfilesDir}; if(dlg.ShowDialog()!=DialogResult.OK) return; var json=File.ReadAllText(dlg.FileName); using var doc=JsonDocument.Parse(json); if(doc.RootElement.TryGetProperty("values", out var values) && values.ValueKind==JsonValueKind.Object){ foreach(var prop in values.EnumerateObject()) S[prop.Name]=prop.Value.ValueKind==JsonValueKind.String?(prop.Value.GetString()??""):prop.Value.ToString(); } if(doc.RootElement.TryGetProperty("preset", out var preset)) activePreset=preset.GetString()??activePreset; if(doc.RootElement.TryGetProperty("gamePath", out var gp)) txtGamePath.Text=gp.GetString()??txtGamePath.Text; if(doc.RootElement.TryGetProperty("configDir", out var cd)) txtConfigDir.Text=cd.GetString()??txtConfigDir.Text; if(doc.RootElement.TryGetProperty("launchArgs", out var la)) txtLaunchArgs.Text=la.GetString()??txtLaunchArgs.Text; RefreshAllInputs(); UpdateGeneratedPreview(); SetStatus("Profile loaded: "+Path.GetFileName(dlg.FileName)); } catch(Exception ex){ MessageBox.Show("Load failed: "+ex.Message);} }

    private void SaveAppSettings(){ try { Directory.CreateDirectory(AppDataDir); var data=new Dictionary<string,object?>{["gamePath"]=txtGamePath?.Text??"",["configDir"]=txtConfigDir?.Text??"",["launchArgs"]=txtLaunchArgs?.Text??"",["autoApply"]=chkAutoApply?.Checked??true,["lockConfig"]=chkLockConfig?.Checked??true,["preset"]=activePreset,["values"]=S}; File.WriteAllText(AppSettingsPath, JsonSerializer.Serialize(data,new JsonSerializerOptions{WriteIndented=true})); } catch{} }
    private void LoadAppSettings(){ try { if(!File.Exists(AppSettingsPath)){ AutoDetect(); return; } var json=File.ReadAllText(AppSettingsPath); using var doc=JsonDocument.Parse(json); if(doc.RootElement.TryGetProperty("gamePath", out var gp)) txtGamePath.Text=gp.GetString()??""; if(doc.RootElement.TryGetProperty("configDir", out var cd)) txtConfigDir.Text=cd.GetString()??""; if(doc.RootElement.TryGetProperty("launchArgs", out var la)) txtLaunchArgs.Text=la.GetString()??txtLaunchArgs.Text; if(doc.RootElement.TryGetProperty("autoApply", out var aa)) chkAutoApply.Checked=aa.GetBoolean(); if(doc.RootElement.TryGetProperty("lockConfig", out var lc)) chkLockConfig.Checked=lc.GetBoolean(); if(doc.RootElement.TryGetProperty("preset", out var preset)) activePreset=preset.GetString()??"competitive"; if(doc.RootElement.TryGetProperty("values", out var values) && values.ValueKind==JsonValueKind.Object){ foreach(var prop in values.EnumerateObject()) S[prop.Name]=prop.Value.ValueKind==JsonValueKind.String?(prop.Value.GetString()??""):prop.Value.ToString(); } cmbPreset.SelectedIndex = activePreset=="balanced"?1: activePreset=="ultra"?2:0; } catch { AutoDetect(); } }
    private void SetStatus(string msg){ if(lblStatus!=null) lblStatus.Text=msg; }
}
