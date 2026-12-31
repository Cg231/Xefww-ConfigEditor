using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace XefwwConfigEditor;

public partial class Form1
{
    private string GetConfigDir()
    {
        string t = txtConfigDir?.Text.Trim() ?? "";
        if (!string.IsNullOrWhiteSpace(t)) return t;
        if (S.TryGetValue("configDir", out var cd) && !string.IsNullOrWhiteSpace(cd)) return cd;
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Saved Games", "Respawn", "Apex", "local");
    }

    private string GetGameDir()
    {
        string gp = txtGamePath?.Text.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(gp)) gp = S.TryGetValue("gamePath", out var g2) ? g2 : "";
        if (string.IsNullOrWhiteSpace(gp)) return "";
        if (File.Exists(gp)) return Path.GetDirectoryName(gp) ?? "";
        if (gp.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return Path.GetDirectoryName(gp) ?? "";
        return gp.TrimEnd('\\', '/');
    }

    private string GetProfileDir()
    {
        string cfg = GetConfigDir().TrimEnd('\\', '/');
        string parent = Path.GetDirectoryName(cfg) ?? "";
        string defaultProf = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Saved Games", "Respawn", "Apex", "profile");
        if (!string.IsNullOrEmpty(parent))
        {
            string sib = Path.Combine(parent, "profile");
            if (Directory.Exists(sib) || Directory.Exists(parent) || Directory.Exists(defaultProf)) return sib;
        }
        return defaultProf;
    }

    private static bool LooksLikeApexGameDir(string dir)
    {
        if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir)) return false;
        return File.Exists(Path.Combine(dir, "r5apex.exe")) ||
               File.Exists(Path.Combine(dir, "r5apex_dx12.exe")) ||
               File.Exists(Path.Combine(dir, "EAAntiCheat.GameServiceLauncher.exe"));
    }

    public void AutoDetect()
    {
        string foundGame = "";
        var candidates = new List<string>();

        // 1) Steam install & all Steam library folders from libraryfolders.vdf
        string steamDir = FindSteamDir();
        var libs = new List<string>();
        if (!string.IsNullOrWhiteSpace(steamDir))
        {
            libs.Add(steamDir);
            foreach (string vdf in new[] { Path.Combine(steamDir, "config", "libraryfolders.vdf"), Path.Combine(steamDir, "steamapps", "libraryfolders.vdf") })
            {
                try
                {
                    if (!File.Exists(vdf)) continue;
                    foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\"", RegexOptions.IgnoreCase))
                        libs.Add(m.Groups[1].Value.Replace("\\\\", "\\"));
                }
                catch { }
            }
        }

        foreach (string lib in libs.Distinct(StringComparer.OrdinalIgnoreCase))
            candidates.Add(Path.Combine(lib, "steamapps", "common", "Apex Legends"));

        // 2) EA App & other common drive locations
        foreach (string root in new[] { @"C:\", @"D:\", @"E:\", @"F:\", @"G:\" })
        {
            candidates.Add(root + @"Program Files (x86)\Steam\steamapps\common\Apex Legends");
            candidates.Add(root + @"SteamLibrary\steamapps\common\Apex Legends");
            candidates.Add(root + @"Steam\steamapps\common\Apex Legends");
            candidates.Add(root + @"Program Files\EA Games\Apex");
            candidates.Add(root + @"Program Files\EA Games\Apex Legends");
        }

        foreach (string c in candidates)
        {
            if (LooksLikeApexGameDir(c)) { foundGame = c; break; }
        }

        bool prev = isSyncingInputs;
        isSyncingInputs = true;
        try
        {
            if (!string.IsNullOrWhiteSpace(foundGame))
            {
                txtGamePath.Text = foundGame;
                S["gamePath"] = foundGame;
            }

            string defCfg = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Saved Games", "Respawn", "Apex", "local");
            string curCfg = txtConfigDir.Text.Trim();
            if (string.IsNullOrWhiteSpace(curCfg) || (!Directory.Exists(curCfg) && Directory.Exists(Path.GetDirectoryName(defCfg)!)))
            {
                txtConfigDir.Text = defCfg;
                S["configDir"] = defCfg;
            }
            try { Directory.CreateDirectory(txtConfigDir.Text.Trim()); } catch { }
        }
        finally { isSyncingInputs = prev; }

        SetStatus(!string.IsNullOrWhiteSpace(foundGame)
            ? $"Auto-found Apex:\n{foundGame}\nConfig folder: {txtConfigDir.Text}"
            : $"Apex game folder not found automatically — click Browse Folder and select your Apex Legends install folder.\nConfig folder set to:\n{txtConfigDir.Text}");
    }

    private void BrowseGameFolder()
    {
        using var dlg = new FolderBrowserDialog { Description = "Select Apex Legends game folder (contains r5apex.exe / r5apex_dx12.exe)", UseDescriptionForTitle = true };
        string cur = GetGameDir();
        if (Directory.Exists(cur)) dlg.SelectedPath = cur;
        if (dlg.ShowDialog() == DialogResult.OK)
        {
            txtGamePath.Text = dlg.SelectedPath;
            S["gamePath"] = dlg.SelectedPath;
            SaveAppSettings();
            SetStatus("Game folder set: " + dlg.SelectedPath);
        }
    }

    private void BrowseGameExe()
    {
        using var dlg = new OpenFileDialog { Title = "Select Apex EXE (r5apex.exe / r5apex_dx12.exe)", Filter = "Apex Executables (*.exe)|*.exe|All files (*.*)|*.*" };
        string cur = GetGameDir();
        if (Directory.Exists(cur)) dlg.InitialDirectory = cur;
        if (dlg.ShowDialog() == DialogResult.OK)
        {
            txtGamePath.Text = dlg.FileName;
            S["gamePath"] = dlg.FileName;
            SaveAppSettings();
            SetStatus("Game EXE set: " + dlg.FileName);
        }
    }

    private void BrowseConfigDir()
    {
        using var dlg = new FolderBrowserDialog { Description = "Select Apex config folder (Saved Games\\Respawn\\Apex\\local)", UseDescriptionForTitle = true };
        string cur = GetConfigDir();
        if (Directory.Exists(cur)) dlg.SelectedPath = cur;
        if (dlg.ShowDialog() == DialogResult.OK)
        {
            txtConfigDir.Text = dlg.SelectedPath;
            S["configDir"] = dlg.SelectedPath;
            SaveAppSettings();
            SetStatus("Config folder set: " + dlg.SelectedPath);
        }
    }

    private static bool IsGameRunning()
        => Process.GetProcessesByName("r5apex").Length > 0 || Process.GetProcessesByName("r5apex_dx12").Length > 0;

    private void LaunchGame()
    {
        if (string.IsNullOrWhiteSpace(GetGameDir()) || string.IsNullOrWhiteSpace(GetConfigDir()))
            AutoDetect();

        // Pre-apply before Apex process starts so settings/lock are already in place
        ApplyConfigCore(showDialogs: false);
        if (string.IsNullOrWhiteSpace(GetConfigDir())) return;

        bool launchArgsOn = !Val("launch_options_mode", "Enabled").StartsWith("Disabled", StringComparison.OrdinalIgnoreCase);
        string args = launchArgsOn ? txtLaunchArgs.Text.Trim() : "";
        string gameDir = GetGameDir();

        try
        {
            bool isSteamInstall = gameDir.IndexOf("steamapps", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                  File.Exists(Path.Combine(gameDir, "steam_appid.txt"));

            if (isSteamInstall)
            {
                // Steam URI always boots EA Anti-Cheat cleanly and loads our locked videoconfig + game cfg autoexec.
                Process.Start(new ProcessStartInfo("steam://rungameid/1172470") { UseShellExecute = true });
                SetStatus("Launching Apex via Steam. Config pre-applied; autoexec.cfg in game cfg runs automatically.\nSteam launch args are applied via Steam launch options (sync when Steam closed).");
            }
            else
            {
                string exe = new[] { "r5apex.exe", "r5apex_dx12.exe" }.Select(n => Path.Combine(gameDir, n)).FirstOrDefault(File.Exists) ?? "";
                if (string.IsNullOrWhiteSpace(exe))
                    exe = new[] { "r5apex_dx12.exe", "r5apex.exe" }.Select(n => Path.Combine(gameDir, n)).FirstOrDefault(File.Exists) ?? "";

                if (!string.IsNullOrWhiteSpace(exe))
                {
                    Process.Start(new ProcessStartInfo(exe) { Arguments = args, WorkingDirectory = gameDir, UseShellExecute = true });
                    SetStatus("Launching Apex directly with launch args:\n" + args);
                }
                else
                {
                    Process.Start(new ProcessStartInfo("steam://rungameid/1172470") { UseShellExecute = true });
                    SetStatus("Game EXE not found; launched via Steam.");
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show("Could not launch Apex Legends:\n" + ex.Message, "Xefww ConfigEditor", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            SetStatus("Launch failed: " + ex.Message);
        }
    }

    private void WatchGame(object? sender, EventArgs e)
    {
        bool running = IsGameRunning();
        string wtext = running ? "Watcher: Apex RUNNING — config locked & monitored" : "Watcher: monitoring for Apex (Steam / EA / shortcut)...";
        if (lblWatcher.Text != wtext) lblWatcher.Text = wtext;

        if (!wasGameRunning && running)
        {
            wasGameRunning = true;
            if (chkAutoApply.Checked)
            {
                SetStatus("Detected Apex starting — re-applying & locking config.");
                ApplyConfigCore(showDialogs: false);
            }
        }
        else if (wasGameRunning && !running)
        {
            wasGameRunning = false;
            if (chkAutoApply.Checked)
            {
                SetStatus("Apex closed — re-applied & locked config ready for next launch (any launch method).");
                ApplyConfigCore(showDialogs: false);
            }
        }
    }

    private void SaveAppSettings()
    {
        try
        {
            Directory.CreateDirectory(AppDataDir);
            S["gamePath"] = txtGamePath.Text.Trim();
            S["configDir"] = txtConfigDir.Text.Trim();
            if (launchArgsEdited) S["customLaunchArgs"] = txtLaunchArgs.Text.Trim();

            var payload = new Dictionary<string, object?>
            {
                ["gamePath"] = txtGamePath.Text.Trim(),
                ["configDir"] = txtConfigDir.Text.Trim(),
                ["launchArgs"] = txtLaunchArgs.Text.Trim(),
                ["launchArgsEdited"] = launchArgsEdited,
                ["autoApply"] = chkAutoApply.Checked,
                ["lockConfig"] = chkLockConfig.Checked,
                ["preset"] = activePreset,
                ["values"] = S.Where(kv => Inputs.ContainsKey(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value)
            };
            string json = JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(AppSettingsFile, json, Utf8NoBom);
        }
        catch { }
    }

    private void LoadAppSettings()
    {
        bool prev = isSyncingInputs;
        try
        {
            isSyncingInputs = true;
            if (!File.Exists(AppSettingsFile)) return;
            using var doc = JsonDocument.Parse(File.ReadAllText(AppSettingsFile));
            var root = doc.RootElement;

            string GetStr(string name, string def) => root.TryGetProperty(name, out var el) && el.ValueKind == JsonValueKind.String ? el.GetString() ?? def : def;
            bool GetBool(string name, bool def) => root.TryGetProperty(name, out var el) && (el.ValueKind == JsonValueKind.True || el.ValueKind == JsonValueKind.False) ? el.GetBoolean() : def;

            string gp = GetStr("gamePath", "");
            string cd = GetStr("configDir", "");
            string la = GetStr("launchArgs", "");
            activePreset = GetStr("preset", "competitive");
            if (activePreset != "balanced" && activePreset != "ultra") activePreset = "competitive";

            if (root.TryGetProperty("values", out var vals) && vals.ValueKind == JsonValueKind.Object)
            {
                foreach (var p in vals.EnumerateObject())
                    if (p.Value.ValueKind == JsonValueKind.String)
                        S[p.Name] = p.Value.GetString() ?? "";
            }

            // Migrate old text labels to clean current labels
            if (S.TryGetValue("chain_healing", out var ch))
            {
                if (ch.StartsWith("Enabled", StringComparison.OrdinalIgnoreCase)) S["chain_healing"] = "Single";
                else if (ch.StartsWith("Disabled", StringComparison.OrdinalIgnoreCase)) S["chain_healing"] = "Off";
            }
            if (S.TryGetValue("anisotropic", out var an) && an == "Bilinear / 1x") S["anisotropic"] = "Bilinear / 1x (Off)";
            if (S.TryGetValue("mouse_sensitivity", out var ms)) S["mouse_sensitivity"] = CleanFloatStr(ms, "1.2");
            if (S.TryGetValue("reticle_color", out var rc)) S["reticle_color"] = rc.Replace(", ", " ").Replace(",", " ");
            if (S.TryGetValue("vibrance", out var vb))
            {
                if (vb.StartsWith("Vibrance 50", StringComparison.OrdinalIgnoreCase) || vb.StartsWith("Off", StringComparison.OrdinalIgnoreCase)) S["vibrance"] = "Vibrance 50% (Default)";
                else if (vb.StartsWith("Vibrance 80", StringComparison.OrdinalIgnoreCase)) S["vibrance"] = "Vibrance 80%";
                else if (vb.StartsWith("Vibrance 100", StringComparison.OrdinalIgnoreCase)) S["vibrance"] = "Vibrance 100%";
                else S["vibrance"] = "Vibrance 70%";
            }
            if (S.TryGetValue("damage_numbers", out var dn) && dn == "On / Stacking") S["damage_numbers"] = "On / Stacking";

            if (!string.IsNullOrWhiteSpace(gp)) { S["gamePath"] = gp; txtGamePath.Text = gp; }
            if (!string.IsNullOrWhiteSpace(cd)) { S["configDir"] = cd; txtConfigDir.Text = cd; }
            launchArgsEdited = GetBool("launchArgsEdited", false);
            if (!string.IsNullOrWhiteSpace(la)) txtLaunchArgs.Text = la;
            chkAutoApply.Checked = GetBool("autoApply", true);
            chkLockConfig.Checked = GetBool("lockConfig", S["config_lock_mode"].StartsWith("ON", StringComparison.OrdinalIgnoreCase));
            S["config_lock_mode"] = chkLockConfig.Checked ? "ON (after apply)" : "OFF (unlocked)";
            cmbPreset.SelectedIndex = activePreset == "balanced" ? 1 : activePreset == "ultra" ? 2 : 0;
        }
        catch { }
        finally { isSyncingInputs = prev; }

        if (string.IsNullOrWhiteSpace(txtGamePath.Text) || string.IsNullOrWhiteSpace(txtConfigDir.Text))
            AutoDetect();
    }

    public void PreloadAndEnsureConfigsOnStartup()
    {
        isApplyingStartup = true;
        try
        {
            if (string.IsNullOrWhiteSpace(txtGamePath.Text) || string.IsNullOrWhiteSpace(txtConfigDir.Text))
                AutoDetect();
            SaveAppSettings();
        }
        catch { }
        finally { isApplyingStartup = false; }

        wasGameRunning = IsGameRunning();
        if (chkAutoApply.Checked)
        {
            AutoApplyNowIfEnabled();
            SetStatus("Config ready & locked BEFORE Apex starts. Auto-load is ON — launch Apex from Steam, EA, or any shortcut.");
        }
        else
        {
            SetStatus("Ready. Auto-load is OFF — click APPLY CONFIG TO GAME to write your settings.");
        }
    }

    private void AutoApplyNowIfEnabled()
    {
        if (isApplyingStartup || !chkAutoApply.Checked) return;
        ApplyConfigCore(showDialogs: false);
    }

    private void UpdateGeneratedPreview()
    {
        UpdatePresetNote();
    }

    private void OpenConfigFolder()
    {
        try
        {
            string dir = GetConfigDir();
            Directory.CreateDirectory(dir);
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{dir}\"") { UseShellExecute = true });
        }
        catch { }
    }

    private void SetStatus(string msg)
    {
        try
        {
            if (lblStatus == null) return;
            if (lblStatus.InvokeRequired) lblStatus.BeginInvoke(() => lblStatus.Text = msg);
            else lblStatus.Text = msg;
        }
        catch { }
    }

    // ---------- Profiles (named + file dialogs) ----------
    private string SerializeProfileJson(string name) => JsonSerializer.Serialize(new
    {
        profileName = name,
        preset = activePreset,
        gamePath = txtGamePath.Text.Trim(),
        configDir = txtConfigDir.Text.Trim(),
        launchArgs = txtLaunchArgs.Text.Trim(),
        values = S.Where(kv => Inputs.ContainsKey(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value)
    }, new JsonSerializerOptions { WriteIndented = true });

    private void ApplyProfileJson(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (root.TryGetProperty("values", out var vals) && vals.ValueKind == JsonValueKind.Object)
            foreach (var p in vals.EnumerateObject())
                if (p.Value.ValueKind == JsonValueKind.String && Inputs.ContainsKey(p.Name))
                    S[p.Name] = p.Value.GetString() ?? "";

        string preset = root.TryGetProperty("preset", out var pr) && pr.ValueKind == JsonValueKind.String ? pr.GetString() ?? activePreset : activePreset;
        if (preset == "balanced" || preset == "ultra" || preset == "competitive") activePreset = preset;

        bool prev = isSyncingInputs;
        isSyncingInputs = true;
        try
        {
            if (root.TryGetProperty("gamePath", out var gp) && gp.ValueKind == JsonValueKind.String) { txtGamePath.Text = gp.GetString() ?? ""; S["gamePath"] = txtGamePath.Text; }
            if (root.TryGetProperty("configDir", out var cd) && cd.ValueKind == JsonValueKind.String) { txtConfigDir.Text = cd.GetString() ?? ""; S["configDir"] = txtConfigDir.Text; }
            if (root.TryGetProperty("launchArgs", out var la) && la.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(la.GetString()))
            {
                txtLaunchArgs.Text = la.GetString();
                launchArgsEdited = true;
                S["customLaunchArgs"] = txtLaunchArgs.Text;
            }
        }
        finally { isSyncingInputs = prev; }

        RefreshAllInputs();
        SaveAppSettings();
    }

    private static string SafeFileName(string s)
    {
        foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
        return s.Trim();
    }

    private void SaveNamedProfile(string name)
    {
        name = SafeFileName(name);
        if (string.IsNullOrWhiteSpace(name)) { MessageBox.Show("Enter a profile name first."); return; }
        try
        {
            Directory.CreateDirectory(ProfilesDir);
            File.WriteAllText(Path.Combine(ProfilesDir, name + ".json"), SerializeProfileJson(name), Utf8NoBom);
            RefreshProfileList();
            cmbProfileListSelected(name);
            SetStatus("Saved profile: " + name);
        }
        catch (Exception ex) { MessageBox.Show("Could not save profile: " + ex.Message); }
    }

    private void cmbProfileListSelected(string name)
    {
        if (cmbProfileList == null) return;
        if (cmbProfileList.Items.Contains(name)) cmbProfileList.SelectedItem = name;
    }

    private void RefreshProfileList()
    {
        if (cmbProfileList == null) return;
        try
        {
            string sel = cmbProfileList.Text;
            Directory.CreateDirectory(ProfilesDir);
            var names = Directory.GetFiles(ProfilesDir, "*.json").Select(f => Path.GetFileNameWithoutExtension(f)).OrderBy(n => n).ToList();
            bool prev = isSyncingInputs;
            isSyncingInputs = true;
            try
            {
                cmbProfileList.BeginUpdate();
                cmbProfileList.Items.Clear();
                foreach (string n in names) cmbProfileList.Items.Add(n);
                cmbProfileList.EndUpdate();
                if (!string.IsNullOrWhiteSpace(sel) && names.Contains(sel)) cmbProfileList.SelectedItem = sel;
            }
            finally { isSyncingInputs = prev; }
        }
        catch { }
    }

    private void LoadNamedProfileByName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) { MessageBox.Show("Select a saved profile from the list first."); return; }
        string path = Path.Combine(ProfilesDir, name + ".json");
        if (!File.Exists(path)) { MessageBox.Show("Profile file not found: " + name); return; }
        try
        {
            ApplyProfileJson(File.ReadAllText(path));
            SetStatus($"Loaded profile '{name}'. Click Apply or Launch to write it to the game.");
            MessageBox.Show($"Loaded profile '{name}'. Click APPLY CONFIG TO GAME (or Launch) to write it to Apex.", "Profiles", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { MessageBox.Show("Could not load profile: " + ex.Message); }
    }

    private void DeleteNamedProfile(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        string path = Path.Combine(ProfilesDir, name + ".json");
        if (!File.Exists(path)) return;
        if (MessageBox.Show($"Delete profile '{name}'?", "Delete Profile", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try { File.Delete(path); RefreshProfileList(); SetStatus("Deleted profile: " + name); } catch { }
    }

    private void SaveProfileDialog()
    {
        using var dlg = new SaveFileDialog { Filter = "Xefww Profile (*.json)|*.json", FileName = "XefwwProfile.json", InitialDirectory = Directory.Exists(ProfilesDir) ? ProfilesDir : AppDataDir };
        if (dlg.ShowDialog() == DialogResult.OK)
        {
            try { File.WriteAllText(dlg.FileName, SerializeProfileJson(Path.GetFileNameWithoutExtension(dlg.FileName)), Utf8NoBom); SetStatus("Saved profile file: " + dlg.FileName); }
            catch (Exception ex) { MessageBox.Show("Save failed: " + ex.Message); }
        }
    }

    private void LoadProfileDialog()
    {
        using var dlg = new OpenFileDialog { Filter = "Xefww Profile (*.json)|*.json" };
        if (dlg.ShowDialog() == DialogResult.OK)
        {
            try { ApplyProfileJson(File.ReadAllText(dlg.FileName)); SetStatus("Loaded profile file: " + dlg.FileName); }
            catch (Exception ex) { MessageBox.Show("Load failed: " + ex.Message); }
        }
    }

    // ---------- Read Current Game Config ----------
    private void ReadCurrentGameConfig()
    {
        if (ReadCurrentGameConfigSilent())
        {
            SetStatus("Loaded current settings from Apex config files into the editor. Click Apply to keep them.");
            MessageBox.Show("Read current values from videoconfig.txt, settings.cfg, profile.cfg and autoexec.cfg into the app.\nReview them and click APPLY if you want to keep them.", "Xefww ConfigEditor", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        else
        {
            MessageBox.Show("No Apex config files were found to read. Check your config folder path:\n" + GetConfigDir(), "Xefww ConfigEditor", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private Dictionary<string, string> ReadKeyValueCfg(string path)
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            if (!File.Exists(path)) return d;
            foreach (var raw in File.ReadAllLines(path))
            {
                string l = raw.Trim();
                if (l.Length == 0 || l.StartsWith("//")) continue;
                if (l.StartsWith("bind", StringComparison.OrdinalIgnoreCase)) continue;
                var m = Regex.Match(l, @"^(?:\s*)([A-Za-z0-9_.]+)\s+""([^""]*)""");
                if (m.Success) d[m.Groups[1].Value] = m.Groups[2].Value;
            }
        }
        catch { }
        return d;
    }

    private string ReadAutoexecCvar(string cfgDir, string gameDir, string cvar)
    {
        string[] paths = { Path.Combine(cfgDir, "autoexec.cfg"), string.IsNullOrWhiteSpace(gameDir) ? "" : Path.Combine(gameDir, "cfg", "autoexec.cfg") };
        foreach (string p in paths)
        {
            if (string.IsNullOrWhiteSpace(p) || !File.Exists(p)) continue;
            var m = Regex.Match(File.ReadAllText(p), @"(?m)^\s*" + Regex.Escape(cvar) + @"\s+""?([^""\r\n/]+?)""?\s*(?://.*)?$", RegexOptions.IgnoreCase);
            if (m.Success) return m.Groups[1].Value.Trim();
        }
        return "";
    }

    private bool ReadCurrentGameConfigSilent()
    {
        string cfgDir = GetConfigDir();
        if (!Directory.Exists(cfgDir)) return false;
        string vcPath = Path.Combine(cfgDir, "videoconfig.txt");
        if (!File.Exists(vcPath)) return false;

        var v = ReadExistingVideoPairs(vcPath);
        var s = ReadKeyValueCfg(Path.Combine(cfgDir, "settings.cfg"));
        var p = ReadKeyValueCfg(Path.Combine(GetProfileDir(), "profile.cfg"));
        string gameDir = GetGameDir();

        string V(string k, string def = "") => v.TryGetValue(k, out var val) ? val : def;
        string SK(string k, string def = "") => s.TryGetValue(k, out var val) ? val : def;
        string PK(string k, string def = "") => p.TryGetValue(k, out var val) ? val : def;
        string Any(string key, string def = "") { string a = SK(key); if (!string.IsNullOrEmpty(a)) return a; string b = PK(key); if (!string.IsNullOrEmpty(b)) return b; string c = ReadAutoexecCvar(cfgDir, gameDir, key); return !string.IsNullOrEmpty(c) ? c : def; }

        (int w, int h) = ParseResolutionText($"{V("setting.defaultres", "1920")}x{V("setting.defaultresheight", "1080")}", 1920, 1080);
        int sw = Screen.PrimaryScreen?.Bounds.Width ?? 1920, sh = Screen.PrimaryScreen?.Bounds.Height ?? 1080;
        SetControlText("resolution", $"{w}x{h}");
        SetControlText("resolution_mode", (w == sw && h == sh) ? "Native" : "Custom");
        SetControlText("display_mode", V("setting.fullscreen", "1") == "1" ? "Fullscreen" : V("setting.nowindowborder", "0") == "1" ? "Borderless" : "Windowed");
        SetControlText("vsync", V("setting.mat_vsync_mode", "0") != "0" ? "Enabled" : "Disabled");
        SetControlText("backbuffer", V("setting.mat_backbuffer_count", V("setting.backbufferCount", "1")));
        SetControlText("gamma", CleanFloatStr(V("setting.gamma", "1.0"), "1.0"));
        SetControlText("adaptive_resolution", V("setting.dvs_enable", "0") == "1" ? "On" : "Off");
        int dvsMax = NumOr(V("setting.dvs_gpuframetime_max", "0"), 0);
        SetControlText("adaptive_fps_target", dvsMax > 500 ? ((int)Math.Round(1000000.0 / dvsMax)).ToString() : "0");

        string rLow = Any("gfx_nvnUseLowLatency", "0"), rBoost = Any("gfx_nvnUseLowLatencyBoost", "0");
        SetControlText("reflex", rLow == "0" ? "Off" : rBoost == "1" ? "On + Boost" : "On");

        string fps = Any("fps_max", "0");
        SetControlText("fps_cap", fps == "0" ? "Unlimited (+fps_max 0)" : fps);

        string fovScale = PK("cl_fovScale", Any("cl_fovScale", "1.5714"));
        double fs = ParseDoubleSafe(fovScale, 1.5714);
        double fovDeg = Math.Round(fs * 70.0, 1);
        SetControlText("fov", fovDeg.ToString("0.#", CultureInfo.InvariantCulture));

        string sv = Any("sprint_view_shake_style", PK("sprint_view_shake_style", "1"));
        SetControlText("sprint_shake", sv == "0" ? "Minimal" : "Default");

        string sm = V("setting.stream_memory", "0");
        int smN = NumOr(sm, 0);
        SetControlText("texture_streaming_budget", smN <= 0 ? "None" : $"{Math.Max(1, (int)Math.Round(smN / 1000000.0))}GB");
        string mp = V("setting.mat_picmip", "4");
        SetControlText("texture_detail", mp == "4" ? "Low" : mp == "2" ? "Medium" : mp == "0" ? "High" : mp);
        string an = V("setting.mat_forceaniso", "0");
        SetControlText("anisotropic", an == "1" ? "Trilinear" : an == "0" ? "Bilinear / 1x (Off)" : an + "x");
        SetControlText("trilinear", V("setting.mat_mip_linear", "0") == "1" ? "On" : "Off");
        SetControlText("dynamic_texture_streaming", V("setting.dynamic_streaming_budget", "0") == "1" ? "On" : "Off");

        bool csOn = V("setting.csm_enabled", "0") == "1";
        SetControlText("sun_shadow_coverage", !csOn ? "Off" : V("setting.csm_coverage", "1") == "2" ? "High" : "Low");
        string cr = V("setting.csm_cascade_res", "512");
        SetControlText("sun_shadow_resolution", cr == "256" ? "Low (256)" : cr == "1024" ? "High (1024)" : cr == "512" ? "Medium (512)" : cr);
        string md = V("setting.shadow_maxdynamic", "0");
        SetControlText("dynamic_shadows", md != "0" && md != "" ? "On" : "Off");
        SetControlText("spot_shadow_detail", md == "0" ? "Disabled" : md == "2" ? "Low" : md == "4" ? "Medium" : md == "8" ? "High" : md);
        SetControlText("shadow_quality", V("setting.shadow_enable", "0") == "0" ? "Off" : NumOr(V("setting.shadow_depth_dimen_min", "256"), 256) >= 1024 ? "High" : NumOr(V("setting.shadow_depth_dimen_min", "256"), 256) >= 512 ? "Medium" : "Low");

        SetControlText("ssao", V("setting.ssao_enabled", V("setting.ssao_quality", "0")) != "0" ? "On" : "Off");
        SetControlText("volumetric_lighting", V("setting.volumetric_lighting", "0") == "1" ? "Enabled" : "Disabled");
        SetControlText("volumetric_fog", V("setting.volumetric_fog", "0") == "1" ? "Enabled" : "Disabled");
        SetControlText("anti_aliasing", V("setting.mat_antialias_mode", "0") == "12" ? "TSAA" : "None");
        string pc = V("setting.particle_cpu_level", "0");
        SetControlText("particle_detail", pc == "2" ? "High" : pc == "1" ? "Medium" : "Low");
        SetControlText("particle_fallback_base", V("setting.cl_particle_fallback_base", "0"));
        SetControlText("particle_fallback_multiplier", V("setting.cl_particle_fallback_multiplier", "0"));
        SetControlText("surface_decals", V("setting.r_createmodeldecals", "0") == "0" ? "Off" : NumOr(V("setting.r_decals", "64"), 64) > 64 ? "On" : "Low");
        SetControlText("decal_limit", V("setting.r_decals", "0"));
        SetControlText("impact_marks", Any("r_drawmodeldecals", "1") == "0" ? "Disabled" : "Enabled");
        SetControlText("breakable_debris", V("setting.cl_gib_allow", "0") == "1" ? "Enabled" : "Disabled");
        SetControlText("ragdoll_count", V("setting.cl_ragdoll_maxcount", "0"));
        SetControlText("ragdoll_self_collision", V("setting.cl_ragdoll_self_collision", "0") == "1" ? "On" : "Off");
        SetControlText("lod_distance_scale", V("setting.r_lod_switch_scale", "1"));
        string ml = V("setting.map_detail_level", "1");
        SetControlText("model_detail", ml == "0" ? "Low" : ml == "2" ? "High" : "Medium");
        SetControlText("fade_distance_scale", CleanFloatStr(V("setting.fadeDistScale", "1"), "1"));

        SetControlText("mouse_sensitivity", CleanFloatStr(Any("mouse_sensitivity", "1.2"), "1.2"));
        SetControlText("mouse_acceleration", Any("m_acceleration", "0") != "0" ? "On" : "Off");

        string dt = Any("hud_setting_damageTextStyle", PK("hud_setting_damageTextStyle", "1"));
        SetControlText("damage_numbers", dt == "0" ? "Off" : dt == "2" ? "Floating" : dt == "3" ? "Both (Stacking + Floating)" : "On / Stacking");
        string rc = PK("reticle_color", Any("reticle_color", ""));
        if (!string.IsNullOrWhiteSpace(rc)) SetControlText("reticle_color", rc);
        string sbf = Any("sound_without_focus", PK("sound_without_focus", "1"));
        SetControlText("background_audio", sbf == "1" ? "Enabled" : "Disabled");
        string ch = PK("hud_setting_chainHeal", "1");
        SetControlText("chain_healing", ch == "0" ? "Off" : ch == "2" ? "Auto" : "Single");
        SetControlText("ui_layout", SK("ui_layout_mode", "0") == "0" ? "Default" : "Default (Clean)");
        SetControlText("telemetry_optout", PK("pin_opt_in", SK("pin_opt_in", "1")) == "0" ? "Opt-out / Disabled" : "Opt-in / Enabled");

        SaveAppSettings();
        return true;
    }
}
