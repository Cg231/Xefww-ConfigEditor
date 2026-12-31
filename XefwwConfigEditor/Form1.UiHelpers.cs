using System.Globalization;
using System.Text.RegularExpressions;

namespace XefwwConfigEditor;

public partial class Form1
{
    private readonly Dictionary<string, (Label title, Label desc)> TabHeaders = new(StringComparer.OrdinalIgnoreCase);
    private bool inSideEffect;

    private void AddTab(string key, string title)
    {
        var page = new TabPage(title)
        {
            BackColor = Bg,
            ForeColor = TextCol,
            UseVisualStyleBackColor = false,
            Padding = new Padding(0)
        };

        var head = new Panel { Dock = DockStyle.Top, Height = 60, BackColor = Panel };
        head.Paint += (s, e) => { using var p = new Pen(Line); e.Graphics.DrawLine(p, 0, head.Height - 1, head.Width, head.Height - 1); };
        var lblTitle = new Label { Location = new Point(16, 7), AutoSize = true, Font = new Font("Segoe UI", 11.5f, FontStyle.Bold), ForeColor = TextCol, BackColor = Color.Transparent, Text = title };
        var lblDesc = new Label { Location = new Point(16, 34), Size = new Size(950, 20), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, AutoSize = false, Font = new Font("Segoe UI", 8.5f), ForeColor = Muted, BackColor = Color.Transparent, Text = "" };
        head.Controls.Add(lblTitle);
        head.Controls.Add(lblDesc);
        head.Resize += (s, e) => lblDesc.Width = Math.Max(200, head.ClientSize.Width - 32);

        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Bg };
        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = 0,
            BackColor = Bg,
            Margin = new Padding(0),
            Padding = new Padding(8, 8, 8, 20)
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        scroll.Controls.Add(grid);

        page.Controls.Add(scroll);
        page.Controls.Add(head);
        TabPages[key] = page;
        TabGrids[key] = grid;
        TabHeaders[key] = (lblTitle, lblDesc);
        tabs.TabPages.Add(page);
    }

    private static void DisableMnemonics(Control root)
    {
        foreach (Control c in root.Controls)
        {
            if (c is Label lbl) lbl.UseMnemonic = false;
            else if (c is CheckBox cb) cb.UseMnemonic = false;
            if (c.HasChildren) DisableMnemonics(c);
        }
    }

    private void SetTabHeader(string key, string title, string desc)
    {
        if (!TabHeaders.TryGetValue(key, out var h)) return;
        if (!string.IsNullOrWhiteSpace(title)) h.title.Text = title;
        if (!string.IsNullOrWhiteSpace(desc)) h.desc.Text = desc;
    }

    private void AddSection(string tabKey, string title, string desc, (string key, string label, string[]? options)[] items)
    {
        if (!TabGrids.TryGetValue(tabKey, out var grid)) return;
        if (!string.IsNullOrWhiteSpace(title)) SetTabHeader(tabKey, title, desc);

        foreach (var item in items)
        {
            if (Inputs.ContainsKey(item.key)) continue;

            var cell = new Panel { Dock = DockStyle.Fill, MinimumSize = new Size(220, 74), Margin = new Padding(6, 4, 6, 4), BackColor = Panel };
            cell.Paint += (s, e) => { using var p = new Pen(Line); e.Graphics.DrawRectangle(p, 0, 0, cell.Width - 1, cell.Height - 1); };

            var lbl = new Label
            {
                Text = item.label,
                Location = new Point(10, 4),
                Size = new Size(440, 32),
                AutoSize = false,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = TextCol,
                BackColor = Color.Transparent
            };

            Control input;
            if (item.options != null)
            {
                var cb = new ComboBox
                {
                    Location = new Point(10, 40),
                    Size = new Size(440, 26),
                    DropDownStyle = ComboBoxStyle.DropDown,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = SideInput,
                    ForeColor = TextCol,
                    Font = new Font("Segoe UI", 9.5f),
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
                };
                cb.Items.AddRange(item.options);
                HookInputEvents(item.key, cb, true);
                input = cb;
            }
            else
            {
                var tb = new TextBox
                {
                    Location = new Point(10, 40),
                    Size = new Size(440, 26),
                    BackColor = SideInput,
                    ForeColor = TextCol,
                    BorderStyle = BorderStyle.FixedSingle,
                    Font = new Font("Segoe UI", 9.5f),
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
                };
                HookInputEvents(item.key, tb, false);
                input = tb;
            }

            cell.Resize += (s, e) =>
            {
                int w = Math.Max(120, cell.ClientSize.Width - 20);
                lbl.Width = w;
                input.Width = w;
            };

            cell.Controls.Add(lbl);
            cell.Controls.Add(input);

            int countInGrid = grid.Controls.Count;
            int r = countInGrid / 2;
            int c = countInGrid % 2;
            grid.RowCount = r + 1;
            while (grid.RowStyles.Count < r + 1) grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            grid.Controls.Add(cell, c, r);
            Inputs[item.key] = input;
        }
    }

    private void AddFullWidthRow(string tabKey, Control content, int height)
    {
        if (!TabGrids.TryGetValue(tabKey, out var grid)) return;
        content.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        content.Margin = new Padding(8, 6, 8, 6);
        content.Height = height;
        content.Width = Math.Max(600, grid.ClientSize.Width - 40);
        grid.Resize += (s, e) => content.Width = Math.Max(500, grid.ClientSize.Width - 44);

        int r = grid.Controls.Cast<Control>().Max(c => grid.GetRow(c) + grid.GetColumnSpan(c) > 0 ? grid.GetRow(c) : 0) + 1;
        if (grid.Controls.Count == 0) r = 0;
        grid.RowCount = r + 1;
        while (grid.RowStyles.Count < r + 1) grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        grid.Controls.Add(content, 0, r);
        grid.SetColumnSpan(content, 2);
    }

    private void HookInputEvents(string key, Control ctrl, bool isCombo)
    {
        ctrl.TextChanged += (s, e) =>
        {
            if (isSyncingInputs || inSideEffect) return;
            S[key] = ctrl.Text;
            SyncLightLinks(key);
        };
        ctrl.Leave += (s, e) =>
        {
            if (isSyncingInputs || inSideEffect) return;
            S[key] = ctrl.Text;
            RunSettingSideEffects(key, fromDropdown: false);
        };
        ctrl.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                if (isSyncingInputs || inSideEffect) return;
                S[key] = ctrl.Text;
                RunSettingSideEffects(key, fromDropdown: false);
            }
        };
        if (isCombo && ctrl is ComboBox cb)
        {
            cb.SelectedIndexChanged += (s, e) =>
            {
                if (isSyncingInputs || inSideEffect) return;
                S[key] = cb.Text;
                RunSettingSideEffects(key, fromDropdown: true);
            };
        }
    }

    private void SetControlText(string key, string value)
    {
        S[key] = value ?? "";
        if (!Inputs.TryGetValue(key, out var c)) return;
        bool prev = isSyncingInputs;
        isSyncingInputs = true;
        try
        {
            if (!string.Equals(c.Text, S[key], StringComparison.Ordinal))
                c.Text = S[key];
        }
        finally { isSyncingInputs = prev; }
    }

    private void SyncLightLinks(string key)
    {
        if (key == "fps_cap" && !launchArgsEdited)
        {
            bool prev = isSyncingInputs;
            isSyncingInputs = true;
            try { txtLaunchArgs.Text = BuildLaunchArgsWithFps(txtLaunchArgs.Text, GetFpsMaxArg()); }
            finally { isSyncingInputs = prev; }
        }
        else if (key == "config_lock_mode")
        {
            bool on = S[key].StartsWith("ON", StringComparison.OrdinalIgnoreCase);
            bool prev = isSyncingInputs;
            isSyncingInputs = true;
            try { chkLockConfig.Checked = on; }
            finally { isSyncingInputs = prev; }
        }
        else if (key == "vibrance")
        {
            var m = Regex.Match(S[key], @"(\d{1,3})\s*%");
            if (m.Success) SetControlText("vib_percent", m.Groups[1].Value);
        }
    }

    private void RunSettingSideEffects(string key, bool fromDropdown)
    {
        if (inSideEffect || isSyncingInputs) return;
        inSideEffect = true;
        try
        {
            string v = S.TryGetValue(key, out var val) ? val : "";
            switch (key)
            {
                case "particle_detail":
                    if (v.StartsWith("Low", StringComparison.OrdinalIgnoreCase))
                    { SetControlText("particle_fallback_base", "0"); SetControlText("particle_fallback_multiplier", "0"); }
                    else if (v.StartsWith("Med", StringComparison.OrdinalIgnoreCase))
                    { SetControlText("particle_fallback_base", "2"); SetControlText("particle_fallback_multiplier", "0.5"); }
                    else if (v.StartsWith("High", StringComparison.OrdinalIgnoreCase))
                    { SetControlText("particle_fallback_base", "4"); SetControlText("particle_fallback_multiplier", "1"); }
                    break;

                case "surface_decals":
                    if (v.StartsWith("Off", StringComparison.OrdinalIgnoreCase)) SetControlText("decal_limit", "0");
                    else if (v.StartsWith("Low", StringComparison.OrdinalIgnoreCase)) SetControlText("decal_limit", "64");
                    else if (v.StartsWith("On", StringComparison.OrdinalIgnoreCase)) SetControlText("decal_limit", "256");
                    break;

                case "shadow_quality":
                    if (v.StartsWith("Off", StringComparison.OrdinalIgnoreCase)) { SetControlText("sun_shadow_coverage", "Off"); SetControlText("spot_shadow_detail", "Disabled"); SetControlText("dynamic_shadows", "Off"); }
                    else if (v.StartsWith("Low", StringComparison.OrdinalIgnoreCase)) { SetControlText("sun_shadow_resolution", "Low (256)"); SetControlText("spot_shadow_detail", "Low"); }
                    else if (v.StartsWith("Medium", StringComparison.OrdinalIgnoreCase)) { SetControlText("sun_shadow_resolution", "Medium (512)"); SetControlText("spot_shadow_detail", "Medium"); }
                    else if (v.StartsWith("High", StringComparison.OrdinalIgnoreCase)) { SetControlText("sun_shadow_resolution", "High (1024)"); SetControlText("spot_shadow_detail", "High"); }
                    break;

                case "model_detail":
                    if (v.StartsWith("Low", StringComparison.OrdinalIgnoreCase))
                    { SetControlText("lod_distance_scale", "0.5"); SetControlText("fade_distance_scale", "0.5"); }
                    else if (v.StartsWith("Med", StringComparison.OrdinalIgnoreCase))
                    { SetControlText("lod_distance_scale", "0.8"); SetControlText("fade_distance_scale", "0.8"); }
                    else if (v.StartsWith("High", StringComparison.OrdinalIgnoreCase))
                    { SetControlText("lod_distance_scale", "1.0"); SetControlText("fade_distance_scale", "1.0"); }
                    break;

                case "resolution_mode":
                case "stretched_res":
                    var (rw, rh) = ResolveDisplayResolution(forSyncOnly: true);
                    SetControlText("resolution", $"{rw}x{rh}");
                    break;

                case "preset_mode":
                    string target = v.IndexOf("Balanced", StringComparison.OrdinalIgnoreCase) >= 0 ? "balanced"
                        : v.IndexOf("Ultra", StringComparison.OrdinalIgnoreCase) >= 0 ? "ultra" : "competitive";
                    if (target != activePreset)
                    {
                        LoadDefaults(target);
                        RefreshAllInputs();
                    }
                    break;

                case "true_sens":
                    if (fromDropdown && v.Contains("Calculator", StringComparison.OrdinalIgnoreCase))
                    {
                        ShowTrueSensTool();
                        SetControlText("true_sens", "Enabled");
                    }
                    break;

                case "restore_backup":
                    if (fromDropdown)
                    {
                        try
                        {
                            if (v.StartsWith("Restore Original", StringComparison.OrdinalIgnoreCase)) RestoreOriginalBackups();
                            else if (v.StartsWith("Choose Backup", StringComparison.OrdinalIgnoreCase)) ShowRestorePicker();
                            else if (v.StartsWith("Open Backups", StringComparison.OrdinalIgnoreCase)) OpenBackupsFolder();
                        }
                        finally { SetControlText("restore_backup", "Backups safe — pick an action"); }
                    }
                    break;
            }
        }
        finally { inSideEffect = false; }
    }

    private void LoadDefaults(string preset)
    {
        string keepGame = S.TryGetValue("gamePath", out var gp) ? gp : (txtGamePath?.Text ?? "");
        string keepCfg = S.TryGetValue("configDir", out var cd) ? cd : (txtConfigDir?.Text ?? "");

        S.Clear();
        S["gamePath"] = keepGame;
        S["configDir"] = keepCfg;
        activePreset = preset;

        // Base: Competitive / Potato (maximum visibility & FPS)
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["resolution_mode"] = "Native",
            ["stretched_res"] = "Off (Native)",
            ["display_mode"] = "Fullscreen",
            ["resolution"] = $"{Screen.PrimaryScreen?.Bounds.Width ?? 1920}x{Screen.PrimaryScreen?.Bounds.Height ?? 1080}",
            ["adaptive_resolution"] = "Off",
            ["adaptive_fps_target"] = "0",
            ["fps_cap"] = "Unlimited (+fps_max 0)",
            ["vsync"] = "Disabled",
            ["backbuffer"] = "1",
            ["gamma"] = "1.0",
            ["reflex"] = "On + Boost",
            ["fov"] = "120",
            ["sprint_shake"] = "Minimal",
            ["texture_streaming_budget"] = "4GB",
            ["texture_detail"] = "Low",
            ["anisotropic"] = "Bilinear / 1x (Off)",
            ["trilinear"] = "Off",
            ["dynamic_texture_streaming"] = "Off",
            ["sun_shadow_coverage"] = "Off",
            ["sun_shadow_resolution"] = "Low (256)",
            ["dynamic_shadows"] = "Off",
            ["shadow_quality"] = "Low",
            ["spot_shadow_detail"] = "Disabled",
            ["ssao"] = "Off",
            ["volumetric_lighting"] = "Disabled",
            ["volumetric_fog"] = "Disabled",
            ["anti_aliasing"] = "None",
            ["particle_detail"] = "Low",
            ["particle_fallback_base"] = "0",
            ["particle_fallback_multiplier"] = "0",
            ["surface_decals"] = "Off",
            ["decal_limit"] = "0",
            ["impact_marks"] = "Disabled",
            ["breakable_debris"] = "Disabled",
            ["ragdoll_count"] = "0",
            ["ragdoll_self_collision"] = "Off",
            ["lod_distance_scale"] = "0.5",
            ["model_detail"] = "Low",
            ["fade_distance_scale"] = "0.5",
            ["preset_mode"] = "Competitive / Potato",
            ["nvidia_potato"] = "Off",
            ["hide_hud_hotkey"] = "F10",
            ["reticle_color"] = "Neon Green (0 255 100)",
            ["background_audio"] = "Enabled",
            ["damage_numbers"] = "On / Stacking",
            ["ui_layout"] = "Default (Clean)",
            ["chain_healing"] = "Single",
            ["telemetry_optout"] = "Opt-out / Disabled",
            ["mouse_sensitivity"] = "1.2",
            ["mouse_acceleration"] = "Off",
            ["launch_options_mode"] = "Enabled (Steam / EA App)",
            ["config_lock_mode"] = "ON (after apply)",
            ["saved_profiles"] = "Enabled",
            ["vibrance"] = "Vibrance 70%",
            ["vib_percent"] = "70",
            ["vib_brightness"] = "102",
            ["vib_contrast"] = "108",
            ["vib_gamma"] = "1.0",
            ["vib_temp"] = "6500",
            ["true_sens"] = "Enabled",
            ["restore_backup"] = "Backups safe — pick an action"
        };

        if (preset == "balanced")
        {
            d["texture_streaming_budget"] = "6GB";
            d["texture_detail"] = "Medium";
            d["anisotropic"] = "4x";
            d["trilinear"] = "Off";
            d["dynamic_texture_streaming"] = "On";
            d["sun_shadow_coverage"] = "Low";
            d["sun_shadow_resolution"] = "Medium (512)";
            d["dynamic_shadows"] = "On";
            d["shadow_quality"] = "Medium";
            d["spot_shadow_detail"] = "Low";
            d["ssao"] = "Off";
            d["anti_aliasing"] = "TSAA";
            d["particle_detail"] = "Medium";
            d["particle_fallback_base"] = "2";
            d["particle_fallback_multiplier"] = "0.5";
            d["surface_decals"] = "Low";
            d["decal_limit"] = "64";
            d["impact_marks"] = "Enabled";
            d["lod_distance_scale"] = "0.8";
            d["model_detail"] = "Medium";
            d["fade_distance_scale"] = "0.8";
            d["ragdoll_count"] = "4";
            d["fps_cap"] = "240";
            d["preset_mode"] = "Balanced";
        }
        else if (preset == "ultra")
        {
            d["texture_streaming_budget"] = "8GB";
            d["texture_detail"] = "High";
            d["anisotropic"] = "16x";
            d["trilinear"] = "On";
            d["dynamic_texture_streaming"] = "On";
            d["sun_shadow_coverage"] = "High";
            d["sun_shadow_resolution"] = "High (1024)";
            d["dynamic_shadows"] = "On";
            d["shadow_quality"] = "High";
            d["spot_shadow_detail"] = "High";
            d["ssao"] = "On";
            d["volumetric_lighting"] = "Enabled";
            d["volumetric_fog"] = "Enabled";
            d["anti_aliasing"] = "TSAA";
            d["particle_detail"] = "High";
            d["particle_fallback_base"] = "4";
            d["particle_fallback_multiplier"] = "1";
            d["surface_decals"] = "On";
            d["decal_limit"] = "256";
            d["impact_marks"] = "Enabled";
            d["breakable_debris"] = "Enabled";
            d["ragdoll_count"] = "16";
            d["ragdoll_self_collision"] = "On";
            d["lod_distance_scale"] = "1.0";
            d["model_detail"] = "High";
            d["fade_distance_scale"] = "1.0";
            d["fps_cap"] = "Unlimited (+fps_max 0)";
            d["preset_mode"] = "Ultra";
        }

        foreach (var kv in d) S[kv.Key] = kv.Value;
        S["gamePath"] = keepGame;
        S["configDir"] = keepCfg;

        bool prev = isSyncingInputs;
        isSyncingInputs = true;
        try
        {
            cmbPreset.SelectedIndex = preset == "balanced" ? 1 : preset == "ultra" ? 2 : 0;
            chkLockConfig.Checked = true;
        }
        finally { isSyncingInputs = prev; }

        UpdatePresetNote();
        launchArgsEdited = false;
        if (txtLaunchArgs != null)
        {
            isSyncingInputs = true;
            try { txtLaunchArgs.Text = BuildLaunchArgsWithFps(BuildDefaultLaunchArgs(), GetFpsMaxArg()); }
            finally { isSyncingInputs = prev; }
        }
    }

    private void UpdatePresetNote()
    {
        if (lblPresetNote == null) return;
        lblPresetNote.Text = activePreset switch
        {
            "balanced" => "Balanced notes: keeps enemy visibility & Reflex/FPS wins, adds 512 shadows, 4x AF, TSAA and 6GB streaming for cleaner image quality.",
            "ultra" => "Ultra notes: max visual quality (High textures, 16x AF, TSAA, High shadows, SSAO, volumetrics, fog) — much lower FPS, not for max-frame competitive play.",
            _ => "Competitive / Potato notes: max visibility & max FPS — shadows/SSAO/fog/volumetrics off, potato textures, Reflex On+Boost, FOV 120, fps_max 0."
        };
    }

    private void RefreshAllInputs()
    {
        bool prev = isSyncingInputs;
        isSyncingInputs = true;
        try
        {
            foreach (var kv in Inputs)
            {
                string val = S.TryGetValue(kv.Key, out var s) ? s : "";
                if (!string.Equals(kv.Value.Text, val, StringComparison.Ordinal))
                    kv.Value.Text = val;
            }
            txtGamePath.Text = S.TryGetValue("gamePath", out var gp) ? gp : "";
            txtConfigDir.Text = S.TryGetValue("configDir", out var cd) ? cd : "";
            txtLaunchArgs.Text = BuildLaunchArgsWithFps(BuildDefaultLaunchArgs(), GetFpsMaxArg());
            if (launchArgsEdited && S.TryGetValue("customLaunchArgs", out var cla) && !string.IsNullOrWhiteSpace(cla))
                txtLaunchArgs.Text = cla;
            chkLockConfig.Checked = S.TryGetValue("config_lock_mode", out var lm) ? lm.StartsWith("ON", StringComparison.OrdinalIgnoreCase) : true;
            cmbPreset.SelectedIndex = activePreset == "balanced" ? 1 : activePreset == "ultra" ? 2 : 0;
        }
        finally { isSyncingInputs = prev; }
        UpdatePresetNote();
        RefreshProfileList();
        UpdateBackupStatusLabel();
    }

    private void UpdateBackupStatusLabel()
    {
        SetControlText("restore_backup", "Backups safe — pick an action");
    }

    private string BuildDefaultLaunchArgs()
    {
        string fps = GetFpsMaxArg();
        return $"+fps_max {fps} -novid -dev +exec autoexec.cfg";
    }

    private string BuildLaunchArgsWithFps(string current, string fpsArg)
    {
        string args = string.IsNullOrWhiteSpace(current) ? BuildDefaultLaunchArgs() : current.Trim();
        if (Regex.IsMatch(args, @"\+fps_max\s+\S+", RegexOptions.IgnoreCase))
            args = Regex.Replace(args, @"\+fps_max\s+\S+", $"+fps_max {fpsArg}", RegexOptions.IgnoreCase);
        else
            args = $"+fps_max {fpsArg} " + args;
        return args.Trim();
    }

    private string GetFpsMaxArg()
    {
        string v = S.TryGetValue("fps_cap", out var s) ? s : "0";
        if (string.IsNullOrWhiteSpace(v)) return "0";
        if (v.IndexOf("unlimited", StringComparison.OrdinalIgnoreCase) >= 0) return "0";
        var m = Regex.Match(v, @"\d+");
        return m.Success ? m.Value : "0";
    }

    private string ComputeFovScale()
    {
        string raw = S.TryGetValue("fov", out var s) ? s : "110";
        var m = Regex.Match(raw, @"[-+]?\d+(?:[.,]\d+)?");
        double fov = 110;
        if (m.Success)
        {
            string numStr = m.Value.Replace(',', '.');
            double.TryParse(numStr, NumberStyles.Float, CultureInfo.InvariantCulture, out fov);
        }
        if (fov < 40) fov = 40;
        if (fov > 180) fov = 180;
        double scale = fov / 70.0;
        return scale.ToString("0.######", CultureInfo.InvariantCulture);
    }

    private (int w, int h) ParseResolutionText(string text, int fallbackW, int fallbackH)
    {
        var m = Regex.Match(text ?? "", @"(\d{3,4})\s*[xX×]\s*(\d{3,4})");
        if (m.Success && int.TryParse(m.Groups[1].Value, out int w) && int.TryParse(m.Groups[2].Value, out int h) && w >= 640 && h >= 480)
            return (w, h);
        return (fallbackW, fallbackH);
    }

    private (int w, int h) ResolveDisplayResolution(bool forSyncOnly = false)
    {
        int sw = Screen.PrimaryScreen?.Bounds.Width ?? 1920;
        int sh = Screen.PrimaryScreen?.Bounds.Height ?? 1080;
        string mode = S.TryGetValue("resolution_mode", out var rm) ? rm : "Native";

        if (mode.StartsWith("Stretched", StringComparison.OrdinalIgnoreCase))
        {
            string sr = S.TryGetValue("stretched_res", out var srVal) ? srVal : "";
            if (!sr.StartsWith("Off", StringComparison.OrdinalIgnoreCase) && !sr.StartsWith("Custom", StringComparison.OrdinalIgnoreCase))
                return ParseResolutionText(sr, 1280, 960);
            string curRes = S.TryGetValue("resolution", out var cr) ? cr : "";
            if (!forSyncOnly || Regex.IsMatch(curRes, @"\d{3,4}\s*x\s*\d{3,4}"))
                return ParseResolutionText(curRes, 1280, 960);
            return (1280, 960);
        }

        if (mode.StartsWith("Custom", StringComparison.OrdinalIgnoreCase))
        {
            string curRes = S.TryGetValue("resolution", out var cr) ? cr : "";
            return ParseResolutionText(curRes, sw, sh);
        }

        // Native
        return (sw, sh);
    }
}
