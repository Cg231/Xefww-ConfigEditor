using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace XefwwConfigEditor;

public partial class Form1
{
    private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);
    private const string AutoexecBegin = "// >>> Xefww ConfigEditor BEGIN";
    private const string AutoexecEnd = "// <<< Xefww ConfigEditor END";

    private (string key, string src, string dst)[] BackupItems()
    {
        string cfg = GetConfigDir();
        string prof = GetProfileDir();
        string game = GetGameDir();
        var list = new List<(string key, string src, string dst)>
        {
            ("videoconfig.txt", Path.Combine(cfg, "videoconfig.txt"), Path.Combine(cfg, "videoconfig.txt")),
            ("settings.cfg", Path.Combine(cfg, "settings.cfg"), Path.Combine(cfg, "settings.cfg")),
            ("autoexec.cfg", Path.Combine(cfg, "autoexec.cfg"), Path.Combine(cfg, "autoexec.cfg")),
            ("profile.cfg", Path.Combine(prof, "profile.cfg"), Path.Combine(prof, "profile.cfg"))
        };
        if (!string.IsNullOrWhiteSpace(game))
            list.Add(("gamecfg_autoexec.cfg", Path.Combine(game, "cfg", "autoexec.cfg"), Path.Combine(game, "cfg", "autoexec.cfg")));
        return list.ToArray();
    }

    private void ApplyConfig()
    {
        ApplyConfigCore(showDialogs: true);
    }

    private void ApplyConfigCore(bool showDialogs)
    {
        if (isApplyingConfig) return;
        isApplyingConfig = true;
        try
        {
            string cfgDir = GetConfigDir();
            if (string.IsNullOrWhiteSpace(cfgDir))
            {
                if (showDialogs) MessageBox.Show("Set or Auto-Find your config folder first (Saved Games\\Respawn\\Apex\\local).", "Xefww ConfigEditor", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            S["gamePath"] = txtGamePath.Text.Trim();
            S["configDir"] = cfgDir;
            if (launchArgsEdited) S["customLaunchArgs"] = txtLaunchArgs.Text.Trim();

            Directory.CreateDirectory(cfgDir);
            Directory.CreateDirectory(BackupsDir);
            Directory.CreateDirectory(ProfilesDir);

            BackupAllConfigFiles();

            // 1) videoconfig.txt
            string vcPath = Path.Combine(cfgDir, "videoconfig.txt");
            UnlockFile(vcPath);
            File.WriteAllText(vcPath, BuildVideoConfig(), Utf8NoBom);

            // 2) autoexec.cfg (local + game cfg auto-load block)
            string localAuto = Path.Combine(cfgDir, "autoexec.cfg");
            UnlockFile(localAuto);
            File.WriteAllText(localAuto, BuildFullAutoexec(), Utf8NoBom);

            string gameDir = GetGameDir();
            if (!string.IsNullOrWhiteSpace(gameDir) && Directory.Exists(gameDir))
            {
                try
                {
                    string gameCfgDir = Path.Combine(gameDir, "cfg");
                    Directory.CreateDirectory(gameCfgDir);
                    string gameAuto = Path.Combine(gameCfgDir, "autoexec.cfg");
                    UnlockFile(gameAuto);
                    string existing = File.Exists(gameAuto) ? File.ReadAllText(gameAuto) : "";
                    File.WriteAllText(gameAuto, MergeAutoexecBlock(existing), Utf8NoBom);
                }
                catch (Exception ex)
                {
                    SetStatus("Wrote local autoexec.cfg (game cfg folder needs permission: " + ex.Message + ")");
                }
            }

            // 3) settings.cfg & 4) profile.cfg
            ApplySettingsCfg(cfgDir);
            ApplyProfileCfg();

            // 5) Display colors (brightness/contrast/gamma/temp) if user configured them
            try { ApplyDisplayColors(silent: true); } catch { }

            // 6) Lock videoconfig.txt read-only if requested
            bool lockOn = chkLockConfig.Checked || S.TryGetValue("config_lock_mode", out var lm) && lm.StartsWith("ON", StringComparison.OrdinalIgnoreCase);
            if (lockOn) LockFile(vcPath);
            else UnlockFile(vcPath);

            UpdateBackupStatusLabel();
            SaveAppSettings();
            TrySyncSteamLaunchOptionsSilent();

            string msg = $"Applied {S.Count(kv => Inputs.ContainsKey(kv.Key))} settings to:\n{cfgDir}\n" +
                         (string.IsNullOrWhiteSpace(gameDir) ? "" : $"+ autoexec in {Path.Combine(gameDir, "cfg")}\n") +
                         $"videoconfig.txt locked (read-only): {(lockOn ? "YES" : "NO")}";
            SetStatus(msg);
            if (showDialogs)
                MessageBox.Show("Config applied!\n\n" + msg, "Xefww ConfigEditor", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            SetStatus("Apply failed: " + ex.Message);
            if (showDialogs) MessageBox.Show("Failed to apply config:\n" + ex.Message, "Xefww ConfigEditor", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { isApplyingConfig = false; }
    }

    private Dictionary<string, string> ReadExistingVideoPairs(string path)
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            if (File.Exists(path))
            {
                foreach (Match m in Regex.Matches(File.ReadAllText(path), "\"(setting\\.[^\"]+)\"\\s+\"([^\"]*)\""))
                    d[m.Groups[1].Value] = m.Groups[2].Value;
            }
        }
        catch { }
        return d;
    }

    private string BuildVideoConfig()
    {
        string cfg = GetConfigDir();
        var d = ReadExistingVideoPairs(Path.Combine(cfg, "videoconfig.txt"));

        void Put(string k, string v) => d[k] = v;

        // Remove stale/bogus keys written by older buggy versions (never present in real Apex videoconfig.txt)
        d.Remove("setting.backbufferCount");
        d.Remove("setting.csm_quality_level");
        d.Remove("setting.modeldecals_forceAllowed");
        d.Remove("setting.stream_enable");

        // Textures
        Put("setting.stream_memory", MapStreamMemory(Val("texture_streaming_budget", "4GB")));
        Put("setting.mat_picmip", MapPicmip(Val("texture_detail", "Low")));
        Put("setting.mat_forceaniso", MapAniso(Val("anisotropic", "Bilinear")));
        Put("setting.mat_mip_linear", On(Val("trilinear", "Off")));
        Put("setting.dynamic_streaming_budget", On(Val("dynamic_texture_streaming", "Off")));

        // Shadows
        var (anyShadow, sunOn, dimen, spotVal) = GetShadowValues();
        string shadowQ = Val("shadow_quality", "Low");
        string sunCov = Val("sun_shadow_coverage", "Off");

        Put("setting.shadow_enable", anyShadow ? "1" : "0");
        Put("setting.shadow_depth_dimen_min", anyShadow ? dimen.ToString() : "0");
        Put("setting.shadow_depth_upres_factor_max", anyShadow ? (shadowQ.StartsWith("High", StringComparison.OrdinalIgnoreCase) ? "3" : "2") : "0");
        Put("setting.shadow_maxdynamic", spotVal);
        Put("setting.csm_enabled", sunOn ? "1" : "0");
        Put("setting.csm_coverage", sunOn ? (sunCov.StartsWith("High", StringComparison.OrdinalIgnoreCase) ? "2" : "1") : "0");
        Put("setting.csm_cascade_res", anyShadow ? dimen.ToString() : "0");
        Put("setting.new_shadow_settings", "1");

        // Effects & Lighting
        Put("setting.ssao_enabled", On(Val("ssao", "Off")));
        Put("setting.ssao_quality", On(Val("ssao", "Off")) == "1" ? PreserveNonZero(d, "setting.ssao_quality", "1") : "0");
        Put("setting.ssao_downsample", "3");
        Put("setting.volumetric_lighting", On(Val("volumetric_lighting", "Disabled")));
        Put("setting.volumetric_fog", On(Val("volumetric_fog", "Disabled")));
        Put("setting.mat_antialias_mode", MapAa(Val("anti_aliasing", "None")));
        Put("setting.particle_cpu_level", MapParticleCpu(Val("particle_detail", "Low")));
        Put("setting.cl_particle_fallback_base", NumOr(Val("particle_fallback_base", "0"), 0).ToString(CultureInfo.InvariantCulture));
        Put("setting.cl_particle_fallback_multiplier", DecStr(Val("particle_fallback_multiplier", "0"), "0"));
        Put("setting.r_createmodeldecals", Val("surface_decals", "Off").StartsWith("Off", StringComparison.OrdinalIgnoreCase) ? "0" : "1");
        int decals = NumOr(Val("decal_limit", "0"), 0);
        if (Val("surface_decals", "Off").StartsWith("Off", StringComparison.OrdinalIgnoreCase)) decals = 0;
        Put("setting.r_decals", Math.Max(0, decals).ToString(CultureInfo.InvariantCulture));
        Put("setting.cl_gib_allow", On(Val("breakable_debris", "Disabled")));
        Put("setting.cl_ragdoll_maxcount", Math.Max(0, NumOr(Val("ragdoll_count", "0"), 0)).ToString(CultureInfo.InvariantCulture));
        Put("setting.cl_ragdoll_self_collision", On(Val("ragdoll_self_collision", "Off")));
        Put("setting.r_lod_switch_scale", DecStr(Val("lod_distance_scale", "0.5"), "0.5"));
        Put("setting.map_detail_level", MapLevel012(Val("model_detail", "Low")));
        Put("setting.fadeDistScale", DecFormat(Val("fade_distance_scale", "0.5"), 0.5, "0.000000"));

        // Display, Resolution, Adaptive Res, VSync, Backbuffer, Gamma
        var (w, h) = ResolveDisplayResolution();
        Put("setting.defaultres", w.ToString(CultureInfo.InvariantCulture));
        Put("setting.defaultresheight", h.ToString(CultureInfo.InvariantCulture));
        Put("setting.last_display_width", w.ToString(CultureInfo.InvariantCulture));
        Put("setting.last_display_height", h.ToString(CultureInfo.InvariantCulture));
        string dm = Val("display_mode", "Fullscreen");
        Put("setting.fullscreen", dm.StartsWith("Fullscreen", StringComparison.OrdinalIgnoreCase) ? "1" : "0");
        Put("setting.nowindowborder", dm.StartsWith("Borderless", StringComparison.OrdinalIgnoreCase) ? "1" : "0");
        Put("setting.mat_vsync_mode", IsYes(Val("vsync", "Disabled")) ? "2" : "0");
        Put("setting.mat_backbuffer_count", Math.Max(1, NumOr(Val("backbuffer", "1"), 1)).ToString(CultureInfo.InvariantCulture));
        Put("setting.gamma", DecFormat(Val("gamma", "1.0"), 1.0, "0.000000"));

        Put("setting.dvs_enable", On(Val("adaptive_resolution", "Off")));
        int targetFps = NumOr(Val("adaptive_fps_target", "0"), 0);
        if (targetFps > 0)
        {
            // Apex dvs_gpuframetime_* values are in microseconds (min < max, e.g. 13195/13611)
            int maxUs = (int)Math.Round(1000000.0 / targetFps);
            int minUs = (int)Math.Round(1000000.0 / (targetFps * 1.03));
            Put("setting.dvs_gpuframetime_min", minUs.ToString(CultureInfo.InvariantCulture));
            Put("setting.dvs_gpuframetime_max", maxUs.ToString(CultureInfo.InvariantCulture));
        }
        else
        {
            int minUs = ParseFrameUs(d, "setting.dvs_gpuframetime_min", 15000);
            int maxUs = ParseFrameUs(d, "setting.dvs_gpuframetime_max", 16500);
            if (minUs >= maxUs) { minUs = 15000; maxUs = 16500; }
            Put("setting.dvs_gpuframetime_min", minUs.ToString(CultureInfo.InvariantCulture));
            Put("setting.dvs_gpuframetime_max", maxUs.ToString(CultureInfo.InvariantCulture));
        }
        Put("setting.dvs_supersample_enable", "0");
        Put("setting.configversion", "10");

        var sb = new StringBuilder();
        sb.Append("\"VideoConfig\"\r\n{\r\n");
        foreach (var kv in d)
            sb.Append('\t').Append('"').Append(kv.Key).Append("\"\t\t\"").Append(kv.Value).Append("\"\r\n");
        sb.Append("}\r\n");
        return sb.ToString();
    }

    private string MergeAutoexecBlock(string existing)
    {
        if (string.IsNullOrEmpty(existing)) return BuildFullAutoexec();

        string cleaned;
        int b = existing.IndexOf(AutoexecBegin, StringComparison.Ordinal);
        if (b >= 0)
        {
            int e = existing.IndexOf(AutoexecEnd, StringComparison.Ordinal);
            cleaned = e > b ? existing.Remove(b, (e + AutoexecEnd.Length) - b) : existing.Remove(b);
        }
        else if (existing.StartsWith("// Xefww ConfigEditor - Generated autoexec.cfg", StringComparison.Ordinal))
        {
            cleaned = "";
        }
        else cleaned = existing;

        cleaned = Regex.Replace(cleaned,
            @"(?ms)^// >>> Xefww ConfigEditor BEGIN[^\r\n]*\r?\n.*?^// <<< Xefww ConfigEditor END[^\r\n]*(?:\r?\n)?",
            "").Trim();

        string block = AutoexecBegin + "\r\n" + BuildManagedCvarBlock() + "\r\n" + AutoexecEnd + "\r\n";
        return (cleaned.Length > 0 ? cleaned.TrimEnd() + "\r\n\r\n" : "// Apex autoexec.cfg - runs automatically at game launch.\r\n") + block;
    }

    private string BuildFullAutoexec()
    {
        return "// Xefww ConfigEditor - autoexec.cfg (auto-run by Source at Apex startup)\r\n" +
               "// Preset: " + Val("preset_mode", "Competitive / Potato") + "\r\n" +
               AutoexecBegin + "\r\n" + BuildManagedCvarBlock() + "\r\n" + AutoexecEnd + "\r\n";
    }

    private string BuildManagedCvarBlock()
    {
        var sb = new StringBuilder();
        void Line(string cvar, string val) => sb.Append(cvar).Append(" \"").Append(val).Append("\"\r\n");
        void Note(string text) => sb.Append("// ").Append(text).Append("\r\n");

        // FOV & View
        Note($"Field of View: {Val("fov", "120")} deg -> cl_fovScale = FOV / 70");
        Line("cl_fovScale", ComputeFovScale());
        string shake = Val("sprint_shake", "Minimal");
        if (shake.StartsWith("Minimal", StringComparison.OrdinalIgnoreCase))
        {
            Line("sprint_view_shake_style", "0");
            Line("cl_bob_lower_amt", "0"); Line("cl_bobamt_lat", "0"); Line("cl_bobamt_vert", "0");
            Line("cl_viewmodel_shift_left_amt", "0"); Line("cl_viewmodel_shift_right_amt", "0");
        }
        else if (shake.StartsWith("Low", StringComparison.OrdinalIgnoreCase))
        {
            Line("sprint_view_shake_style", "0");
            Line("cl_bob_lower_amt", "0.2"); Line("cl_bobamt_lat", "0.1"); Line("cl_bobamt_vert", "0.1");
            Line("cl_viewmodel_shift_left_amt", "0.3"); Line("cl_viewmodel_shift_right_amt", "0.2");
        }
        else if (shake.StartsWith("High", StringComparison.OrdinalIgnoreCase))
        {
            Line("sprint_view_shake_style", "1");
            Line("cl_bob_lower_amt", "1"); Line("cl_bobamt_lat", "0.8"); Line("cl_bobamt_vert", "0.8");
            Line("cl_viewmodel_shift_left_amt", "2"); Line("cl_viewmodel_shift_right_amt", "2");
        }
        else
        {
            Line("sprint_view_shake_style", "1");
            Line("cl_bob_lower_amt", "0.5"); Line("cl_bobamt_lat", "0.4"); Line("cl_bobamt_vert", "0.25");
            Line("cl_viewmodel_shift_left_amt", "1"); Line("cl_viewmodel_shift_right_amt", "1");
        }

        // Stretched black-bar removal & fullscreen cvar
        if (Val("resolution_mode", "Native").StartsWith("Stretched", StringComparison.OrdinalIgnoreCase))
        {
            Note("Stretched resolution: remove black side bars");
            Line("mat_letterbox_aspect_goal", "0");
            Line("mat_letterbox_aspect_threshold", "0");
        }
        Line("r_fullscreen", Val("display_mode", "Fullscreen").StartsWith("Fullscreen", StringComparison.OrdinalIgnoreCase) ? "1" : "0");

        // FPS & NVIDIA Reflex
        Line("fps_max", GetFpsMaxArg());
        string reflex = Val("reflex", "On + Boost");
        if (reflex.StartsWith("Off", StringComparison.OrdinalIgnoreCase))
        { Line("gfx_nvnUseLowLatency", "0"); Line("gfx_nvnUseLowLatencyBoost", "0"); }
        else if (reflex.IndexOf("Boost", StringComparison.OrdinalIgnoreCase) >= 0)
        { Line("gfx_nvnUseLowLatency", "1"); Line("gfx_nvnUseLowLatencyBoost", "1"); }
        else
        { Line("gfx_nvnUseLowLatency", "1"); Line("gfx_nvnUseLowLatencyBoost", "0"); }

        // Input
        Line("mouse_sensitivity", CleanFloatStr(Val("mouse_sensitivity", "1.2"), "1.2"));
        Line("m_acceleration", IsYes(Val("mouse_acceleration", "Off")) ? "1" : "0");
        Line("m_customaccel", IsYes(Val("mouse_acceleration", "Off")) ? "1" : "0");
        Line("m_rawinput", "1");
        Line("m_filter", "0");

        // Textures
        Line("mat_picmip", MapPicmip(Val("texture_detail", "Low")));
        Line("mat_forceaniso", MapAniso(Val("anisotropic", "Bilinear")));
        Line("mat_mip_linear", On(Val("trilinear", "Off")));
        Line("stream_memory", MapStreamMemory(Val("texture_streaming_budget", "4GB")));
        Line("stream_enable", On(Val("dynamic_texture_streaming", "Off")));
        Line("stream_drop_unused", IsYes(Val("dynamic_texture_streaming", "Off")) ? "0" : "1");

        // Shadows (same shared state as videoconfig.txt)
        var (shOn, _, _, shMaxDyn) = GetShadowValues();
        Line("r_shadows", shOn ? "1" : "0");
        Line("shadow_maxdynamic", shMaxDyn);
        Line("shadow_always_update", shOn ? "1" : "0");

        // Effects, particles, decals, ragdolls, LOD/fade
        Line("mat_antialias", MapAa(Val("anti_aliasing", "None")));
        Line("ssao_enabled", On(Val("ssao", "Off")));
        Line("ssao_blur", On(Val("ssao", "Off")) == "1" ? "1" : "0");
        Line("r_volumetric_lighting_enabled", On(Val("volumetric_lighting", "Disabled")));
        Line("fog_enable", On(Val("volumetric_fog", "Disabled")));
        Line("particle_cpu_level", MapParticleCpu(Val("particle_detail", "Low")));
        Line("cl_particle_fallback_base", NumOr(Val("particle_fallback_base", "0"), 0).ToString(CultureInfo.InvariantCulture));
        Line("cl_particle_fallback_multiplier", DecStr(Val("particle_fallback_multiplier", "0"), "0"));
        Line("r_decals", Math.Max(0, NumOr(Val("decal_limit", "0"), 0)).ToString(CultureInfo.InvariantCulture));
        Line("r_createmodeldecals", Val("surface_decals", "Off").StartsWith("Off", StringComparison.OrdinalIgnoreCase) ? "0" : "1");
        bool impact = IsYes(Val("impact_marks", "Disabled"));
        Line("r_drawmodeldecals", impact ? "1" : "0");
        Line("r_maxmodeldecal", impact ? "32" : "0");
        Line("r_decalstaticprops", Val("surface_decals", "Off").StartsWith("Off", StringComparison.OrdinalIgnoreCase) ? "0" : "1");
        Line("cl_gib_allow", On(Val("breakable_debris", "Disabled")));
        Line("cl_ragdoll_maxcount", Math.Max(0, NumOr(Val("ragdoll_count", "0"), 0)).ToString(CultureInfo.InvariantCulture));
        Line("cl_ragdoll_self_collision", On(Val("ragdoll_self_collision", "Off")));
        Line("r_lod_switch_scale", DecStr(Val("lod_distance_scale", "0.5"), "0.5"));
        Line("map_detail_level", MapLevel012(Val("model_detail", "Low")));
        double fadeScale = ParseDoubleSafe(Val("fade_distance_scale", "0.5"), 0.5);
        Line("fadeDistScale", DecFormat(Val("fade_distance_scale", "0.5"), 0.5, "0.000000"));
        Line("cl_detaildist", Math.Max(0, (int)Math.Round(1200 * Math.Clamp(fadeScale, 0, 3))).ToString(CultureInfo.InvariantCulture));
        Line("cl_detailfade", Math.Max(0, (int)Math.Round(400 * Math.Clamp(fadeScale, 0, 3))).ToString(CultureInfo.InvariantCulture));

        // Potato tweaks (explicit & reversible when toggled Off)
        bool potato = IsYes(Val("nvidia_potato", "Off"));
        Note("Extra potato engine tweaks (reversible): " + (potato ? "ON" : "OFF"));
        Line("mat_reduceparticles", potato ? "1" : "0");
        Line("mat_disable_bloom", potato ? "1" : "0");
        Line("mat_bloom_scalefactor_scalar", potato ? "0" : "1");
        Line("r_forcecheapwater", potato ? "1" : "0");
        Line("r_eyes", potato ? "0" : "1");
        Line("r_teeth", potato ? "0" : "1");
        Line("r_flex", potato ? "0" : "1");
        if (potato)
        {
            Note("NVIDIA Control Panel tip: set Texture Filtering -> LOD Bias (DX) = Allow, Transparency Supersampling = Off for max FPS.");
        }

        // HUD & Quality of Life
        Line("hud_setting_damageTextStyle", DamageTextStyleVal());
        Line("reticle_color", ParseReticleRgb(Val("reticle_color", "0 255 100")));
        Line("sound_without_focus", IsYes(Val("background_audio", "Enabled")) ? "1" : "0");
        Line("ui_layout_mode", UiLayoutModeVal());
        ApplyUiLayoutLines(Line);

        string hudKey = SanitizeHotkey(Val("hide_hud_hotkey", "F10"));
        if (!string.IsNullOrWhiteSpace(hudKey))
        {
            Note($"Press {hudKey} in game to toggle HUD on/off (cl_drawhud)");
            sb.Append("bind \"").Append(hudKey).Append("\" \"incrementvar cl_drawhud 0 1 1\"\r\n");
        }
        else Note("Hide HUD hotkey disabled (None).");

        string chainVal = ChainHealVal();
        Note($"Chain Healing (profile.cfg key hud_setting_chainHeal): {chainVal} (0=Off, 1=Single, 2=Auto)");
        Line("hud_setting_chainHeal", chainVal);

        // Telemetry / PIN privacy
        bool optOut = !Val("telemetry_optout", "Opt-out / Disabled").StartsWith("Opt-in", StringComparison.OrdinalIgnoreCase);
        Line("telemetry_client_enable", optOut ? "0" : "1");
        Line("telemetry_client_sendInterval", optOut ? "0" : "1");
        Line("pin_opt_in", optOut ? "0" : "1");
        Line("pin_plat_id", optOut ? "0" : "1");

        return sb.ToString().TrimEnd();
    }

    private void ApplyUiLayoutLines(Action<string, string> writeLine)
    {
        string ui = Val("ui_layout", "Default (Clean)");
        if (ui.StartsWith("Minimal", StringComparison.OrdinalIgnoreCase))
        {
            writeLine("hud_setting_showButtonHints", "0");
            writeLine("hud_setting_accolades_hudState", "1");
            writeLine("hud_setting_showTips", "0");
            writeLine("hud_setting_showWeaponFlyouts", "0");
        }
        else if (ui.IndexOf("Clean", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            writeLine("hud_setting_showButtonHints", "0");
            writeLine("hud_setting_accolades_hudState", "1");
            writeLine("hud_setting_showTips", "1");
            writeLine("hud_setting_showWeaponFlyouts", "1");
        }
        else
        {
            writeLine("hud_setting_showButtonHints", "1");
            writeLine("hud_setting_accolades_hudState", "0");
            writeLine("hud_setting_showTips", "1");
            writeLine("hud_setting_showWeaponFlyouts", "1");
        }
    }

    private void ApplySettingsCfg(string cfgDir)
    {
        try
        {
            string path = Path.Combine(cfgDir, "settings.cfg");
            UnlockFile(path);
            var lines = File.Exists(path) ? File.ReadAllLines(path).ToList() : new List<string>();
            lines.RemoveAll(l => string.IsNullOrWhiteSpace(l));

            SetKv(lines, "gfx_nvnUseLowLatency", ReflexLowLatency());
            SetKv(lines, "gfx_nvnUseLowLatencyBoost", ReflexBoost());
            SetKv(lines, "fps_max", GetFpsMaxArg());
            SetKv(lines, "mouse_sensitivity", CleanFloatStr(Val("mouse_sensitivity", "1.2"), "1.2"));
            SetKv(lines, "m_acceleration", IsYes(Val("mouse_acceleration", "Off")) ? "1" : "0");
            SetKv(lines, "m_customaccel", IsYes(Val("mouse_acceleration", "Off")) ? "1" : "0");
            SetKv(lines, "ui_layout_mode", UiLayoutModeVal());
            SetKv(lines, "sound_without_focus", IsYes(Val("background_audio", "Enabled")) ? "1" : "0");
            SetKv(lines, "hud_setting_damageTextStyle", DamageTextStyleVal());
            SetKv(lines, "reticle_color", ParseReticleRgb(Val("reticle_color", "0 255 100")));

            bool optOut = !Val("telemetry_optout", "Opt-out / Disabled").StartsWith("Opt-in", StringComparison.OrdinalIgnoreCase);
            SetKv(lines, "telemetry_client_enable", optOut ? "0" : "1");
            SetKv(lines, "pin_opt_in", optOut ? "0" : "1");
            SetKv(lines, "pin_plat_id", optOut ? "0" : "1");

            File.WriteAllText(path, string.Join("\r\n", lines) + "\r\n", Utf8NoBom);
        }
        catch (Exception ex)
        {
            SetStatus("settings.cfg warning: " + ex.Message);
        }
    }

    private void ApplyProfileCfg()
    {
        try
        {
            string profDir = GetProfileDir();
            string profFile = Path.Combine(profDir, "profile.cfg");
            if (!Directory.Exists(profDir))
            {
                string apexUserDir = Path.GetDirectoryName(profDir.TrimEnd('\\', '/')) ?? "";
                if (!Directory.Exists(apexUserDir)) return;
                Directory.CreateDirectory(profDir);
            }
            UnlockFile(profFile);
            var lines = File.Exists(profFile) ? File.ReadAllLines(profFile).ToList() : new List<string>();

            SetKv(lines, "cl_fovScale", ComputeFovScale());
            SetKv(lines, "hud_setting_chainHeal", ChainHealVal());
            SetKv(lines, "sprint_view_shake_style", Val("sprint_shake", "Minimal").StartsWith("Default", StringComparison.OrdinalIgnoreCase) || Val("sprint_shake", "Minimal").StartsWith("High", StringComparison.OrdinalIgnoreCase) ? "1" : "0");
            SetKv(lines, "reticle_color", ParseReticleRgb(Val("reticle_color", "0 255 100")));
            SetKv(lines, "hud_setting_damageTextStyle", DamageTextStyleVal());
            SetKv(lines, "sound_without_focus", IsYes(Val("background_audio", "Enabled")) ? "1" : "0");
            bool optOut = !Val("telemetry_optout", "Opt-out / Disabled").StartsWith("Opt-in", StringComparison.OrdinalIgnoreCase);
            SetKv(lines, "pin_opt_in", optOut ? "0" : "1");
            ApplyUiLayoutLines((k, v) => SetKv(lines, k, v));

            File.WriteAllText(profFile, string.Join("\r\n", lines.Where(l => !string.IsNullOrWhiteSpace(l))) + "\r\n", Utf8NoBom);
        }
        catch (Exception ex)
        {
            SetStatus("profile.cfg warning: " + ex.Message);
        }
    }

    private static void SetKv(List<string> lines, string key, string value)
    {
        string safeVal = (value ?? "").Replace("\"", "");
        string formatted = $"{key} \"{safeVal}\"";
        string prefix = key + " ";
        string prefixTab = key + "\t";
        bool found = false;
        for (int i = 0; i < lines.Count; i++)
        {
            string t = lines[i].TrimStart();
            if (t.StartsWith("bind", StringComparison.OrdinalIgnoreCase) && key != "bind") continue;
            if (t.StartsWith(prefix, StringComparison.Ordinal) || t.StartsWith(prefixTab, StringComparison.Ordinal))
            {
                if (!found) { lines[i] = formatted; found = true; }
                else lines.RemoveAt(i--);
            }
        }
        if (!found) lines.Insert(0, formatted);
    }

    // ---------- Value mapping helpers ----------
    private string Val(string key, string fallback) => S.TryGetValue(key, out var v) && !string.IsNullOrWhiteSpace(v) ? v : fallback;
    private static string On(string s) => IsYes(s) ? "1" : "0";
    private static bool IsYes(string s) => s.StartsWith("On", StringComparison.OrdinalIgnoreCase) || s.StartsWith("Enabled", StringComparison.OrdinalIgnoreCase) || s == "1" || s.StartsWith("True", StringComparison.OrdinalIgnoreCase);
    private static int NumOr(string s, int def)
    {
        var m = Regex.Match(s ?? "", @"-?\d+");
        return m.Success && int.TryParse(m.Value, out int n) ? n : def;
    }
    private static int ExtractFirstInt(string s, int def) => NumOr(s, def);
    private static double ParseDoubleSafe(string s, double def)
    {
        var m = Regex.Match(s ?? "", @"[-+]?\d+(?:[.,]\d+)?");
        if (m.Success && double.TryParse(m.Value.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double d)) return d;
        return def;
    }
    private static string CleanFloatStr(string s, string def)
    {
        double d = ParseDoubleSafe(s, ParseDoubleSafe(def, 1.2));
        return d.ToString("0.#####", CultureInfo.InvariantCulture);
    }
    private static string DecStr(string s, string def) => CleanFloatStr(s, def);
    private static string DecFormat(string s, double def, string fmt) => ParseDoubleSafe(s, def).ToString(fmt, CultureInfo.InvariantCulture);
    private static string PreserveNonZero(Dictionary<string, string> d, string k, string def)
        => d.TryGetValue(k, out var v) && NumOr(v, 0) > 0 ? v : def;

    private static int ParseFrameUs(Dictionary<string, string> d, string k, int def)
    {
        if (d.TryGetValue(k, out var v) && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int us) && us >= 1000 && us <= 200000)
            return us;
        return def;
    }

    private static string MapStreamMemory(string s)
    {
        if (s.StartsWith("None", StringComparison.OrdinalIgnoreCase)) return "0";
        var m = Regex.Match(s, @"(\d+)\s*GB", RegexOptions.IgnoreCase);
        if (m.Success) return (int.Parse(m.Groups[1].Value) * 1000000).ToString(CultureInfo.InvariantCulture);
        var m2 = Regex.Match(s, @"\d{4,}");
        return m2.Success ? m2.Value : "4000000";
    }

    private static string MapPicmip(string s)
    {
        if (s.StartsWith("Low", StringComparison.OrdinalIgnoreCase)) return "4";
        if (s.StartsWith("Med", StringComparison.OrdinalIgnoreCase)) return "2";
        if (s.StartsWith("High", StringComparison.OrdinalIgnoreCase)) return "0";
        return NumOr(s, 4).ToString(CultureInfo.InvariantCulture);
    }

    private static string MapAniso(string s)
    {
        var m = Regex.Match(s, @"(\d+)\s*[xX]");
        if (m.Success) return m.Groups[1].Value;
        if (s.StartsWith("Trilinear", StringComparison.OrdinalIgnoreCase)) return "1";
        if (s.StartsWith("Bilinear", StringComparison.OrdinalIgnoreCase) || s.StartsWith("Off", StringComparison.OrdinalIgnoreCase)) return "0";
        return NumOr(s, 0).ToString(CultureInfo.InvariantCulture);
    }

    private static string MapAa(string s)
    {
        if (s.StartsWith("TSAA", StringComparison.OrdinalIgnoreCase)) return "12";
        if (s.StartsWith("None", StringComparison.OrdinalIgnoreCase) || s.StartsWith("Off", StringComparison.OrdinalIgnoreCase)) return "0";
        return NumOr(s, 0).ToString(CultureInfo.InvariantCulture);
    }

    private static string MapParticleCpu(string s)
    {
        if (s.StartsWith("Low", StringComparison.OrdinalIgnoreCase)) return "0";
        if (s.StartsWith("Med", StringComparison.OrdinalIgnoreCase)) return "1";
        if (s.StartsWith("High", StringComparison.OrdinalIgnoreCase)) return "2";
        return NumOr(s, 0).ToString(CultureInfo.InvariantCulture);
    }

    private static string MapLevel012(string s)
    {
        if (s.StartsWith("Low", StringComparison.OrdinalIgnoreCase)) return "0";
        if (s.StartsWith("Med", StringComparison.OrdinalIgnoreCase)) return "1";
        if (s.StartsWith("High", StringComparison.OrdinalIgnoreCase)) return "2";
        return NumOr(s, 0).ToString(CultureInfo.InvariantCulture);
    }

    private (bool anyShadow, bool sunOn, int dimen, string spotVal) GetShadowValues()
    {
        string sunCov = Val("sun_shadow_coverage", "Off");
        string shadowQ = Val("shadow_quality", "Low");
        bool shadowsMaster = !shadowQ.StartsWith("Off", StringComparison.OrdinalIgnoreCase);
        bool sunOn = !sunCov.StartsWith("Off", StringComparison.OrdinalIgnoreCase) && shadowsMaster;

        string spotVal = MapSpotShadow(Val("spot_shadow_detail", "Disabled"));
        if (spotVal == "0" && IsYes(Val("dynamic_shadows", "Off"))) spotVal = "4";
        if (!shadowsMaster) spotVal = "0";
        int.TryParse(spotVal, out int spotNum);
        bool anyShadow = sunOn || spotNum > 0 || (IsYes(Val("dynamic_shadows", "Off")) && shadowsMaster);

        int dimen = NumOr(Val("sun_shadow_resolution", "512"), 512);
        if (dimen < 64) dimen = shadowQ.StartsWith("High", StringComparison.OrdinalIgnoreCase) ? 1024 : shadowQ.StartsWith("Low", StringComparison.OrdinalIgnoreCase) ? 256 : 512;
        return (anyShadow, sunOn, dimen, spotVal);
    }

    private static string MapSpotShadow(string s)
    {
        if (s.StartsWith("Disabled", StringComparison.OrdinalIgnoreCase) || s.StartsWith("Off", StringComparison.OrdinalIgnoreCase)) return "0";
        if (s.StartsWith("Low", StringComparison.OrdinalIgnoreCase)) return "2";
        if (s.StartsWith("Med", StringComparison.OrdinalIgnoreCase)) return "4";
        if (s.StartsWith("High", StringComparison.OrdinalIgnoreCase)) return "8";
        return NumOr(s, 0).ToString(CultureInfo.InvariantCulture);
    }

    private string ReflexLowLatency() => Val("reflex", "On + Boost").StartsWith("Off", StringComparison.OrdinalIgnoreCase) ? "0" : "1";
    private string ReflexBoost() => Val("reflex", "On + Boost").IndexOf("Boost", StringComparison.OrdinalIgnoreCase) >= 0 ? "1" : "0";
    private string UiLayoutModeVal() => Val("ui_layout", "Default (Clean)").StartsWith("Default", StringComparison.OrdinalIgnoreCase) && Val("ui_layout", "").IndexOf("Clean", StringComparison.OrdinalIgnoreCase) < 0 ? "0" : "1";

    private string DamageTextStyleVal()
    {
        string v = Val("damage_numbers", "On / Stacking");
        if (v.StartsWith("Off", StringComparison.OrdinalIgnoreCase) || v == "0") return "0";
        if (v.StartsWith("Floating", StringComparison.OrdinalIgnoreCase) || v == "2") return "2";
        if (v.StartsWith("Both", StringComparison.OrdinalIgnoreCase) || v == "3") return "3";
        return "1"; // Stacking / On
    }

    private string ChainHealVal()
    {
        string v = Val("chain_healing", "Single");
        if (v.StartsWith("Off", StringComparison.OrdinalIgnoreCase) || v == "0" || v.StartsWith("Disabled", StringComparison.OrdinalIgnoreCase)) return "0";
        if (v.StartsWith("Auto", StringComparison.OrdinalIgnoreCase) || v == "2") return "2";
        return "1"; // Single (also maps legacy "Enabled")
    }

    private static string ParseReticleRgb(string s)
    {
        string v = s ?? "";
        // Match 3 numbers in "(R G B)" or "R G B" format
        var paren = Regex.Match(v, @"\(\s*(\d{1,3})\s*[, ]\s*(\d{1,3})\s*[, ]\s*(\d{1,3})\s*\)");
        if (paren.Success)
            return $"{Math.Clamp(int.Parse(paren.Groups[1].Value), 0, 255)} {Math.Clamp(int.Parse(paren.Groups[2].Value), 0, 255)} {Math.Clamp(int.Parse(paren.Groups[3].Value), 0, 255)}";
        var triple = Regex.Match(v, @"\b(\d{1,3})[,\s]+(\d{1,3})[,\s]+(\d{1,3})\b");
        if (triple.Success)
            return $"{Math.Clamp(int.Parse(triple.Groups[1].Value), 0, 255)} {Math.Clamp(int.Parse(triple.Groups[2].Value), 0, 255)} {Math.Clamp(int.Parse(triple.Groups[3].Value), 0, 255)}";
        if (v.IndexOf("Cyan", StringComparison.OrdinalIgnoreCase) >= 0) return "0 255 255";
        if (v.IndexOf("Red", StringComparison.OrdinalIgnoreCase) >= 0) return "255 0 0";
        if (v.IndexOf("Yellow", StringComparison.OrdinalIgnoreCase) >= 0) return "255 255 0";
        if (v.IndexOf("Purple", StringComparison.OrdinalIgnoreCase) >= 0 || v.IndexOf("Magenta", StringComparison.OrdinalIgnoreCase) >= 0) return "190 0 255";
        if (v.IndexOf("White", StringComparison.OrdinalIgnoreCase) >= 0) return "255 255 255";
        if (v.IndexOf("Orange", StringComparison.OrdinalIgnoreCase) >= 0) return "255 128 0";
        return "0 255 100";
    }

    private static string SanitizeHotkey(string s)
    {
        string k = (s ?? "").Trim().Trim('"').ToUpperInvariant();
        if (k == "" || k == "NONE" || k == "OFF" || k.StartsWith("DISABLE")) return "";
        k = Regex.Replace(k, @"[^A-Z0-9_\+\-]", "");
        return k;
    }
}
