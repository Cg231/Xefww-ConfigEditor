using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace XefwwConfigEditor;

public partial class Form1
{
    private static string FindSteamDir()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
            if (key?.GetValue("SteamPath") is string sp && !string.IsNullOrWhiteSpace(sp))
            {
                string full = Path.GetFullPath(sp.Replace('/', '\\'));
                if (Directory.Exists(full)) return full;
            }
        }
        catch { }

        foreach (string p in new[] { @"C:\Program Files (x86)\Steam", @"C:\Program Files\Steam", @"D:\Steam", @"E:\Steam" })
            if (File.Exists(Path.Combine(p, "steam.exe"))) return p;

        // Fallback: parse steam path from running process if present
        try
        {
            var proc = Process.GetProcessesByName("steam").FirstOrDefault();
            if (proc?.MainModule?.FileName is string fn && File.Exists(fn))
                return Path.GetDirectoryName(fn) ?? "";
        }
        catch { }

        return "";
    }

    private List<string> GetSteamLocalConfigFiles()
    {
        var list = new List<string>();
        string steamDir = FindSteamDir();
        if (string.IsNullOrWhiteSpace(steamDir)) return list;
        string userdata = Path.Combine(steamDir, "userdata");
        if (!Directory.Exists(userdata)) return list;
        foreach (string dir in Directory.GetDirectories(userdata))
        {
            string f = Path.Combine(dir, "config", "localconfig.vdf");
            if (File.Exists(f)) list.Add(f);
        }
        return list;
    }

    private int WriteSteamLaunchOptions(string launchArgs)
    {
        int updated = 0;
        string escaped = (launchArgs ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");
        foreach (string file in GetSteamLocalConfigFiles())
        {
            try
            {
                string original = File.ReadAllText(file, Encoding.UTF8);
                string? edited = SetLaunchOptionsInVdf(original, "1172470", escaped);
                if (edited == null) continue;
                if (edited == original) { updated++; continue; }

                string bak = file + ".xefww.bak";
                if (!File.Exists(bak)) File.Copy(file, bak, false);

                File.WriteAllText(file, edited, Utf8NoBom);
                updated++;
            }
            catch { }
        }
        return updated;
    }

    private void TrySyncSteamLaunchOptionsSilent()
    {
        try
        {
            if (Val("launch_options_mode", "Enabled").StartsWith("Disabled", StringComparison.OrdinalIgnoreCase)) return;
            if (Process.GetProcessesByName("steam").Length > 0) return; // Never edit while Steam is running (it overwrites on exit)
            string args = (launchArgsEdited ? txtLaunchArgs.Text : txtLaunchArgs.Text).Trim();
            if (string.IsNullOrWhiteSpace(args)) return;
            WriteSteamLaunchOptions(args);
        }
        catch { }
    }

    private void SyncSteamLaunchOptionsInteractive()
    {
        string args = txtLaunchArgs.Text.Trim();
        if (Val("launch_options_mode", "Enabled").StartsWith("Disabled", StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show("Launch Options Mode is currently Disabled.\nSet 'Launch Options Mode' to Enabled in the Input & Launch tab first.", "Xefww ConfigEditor");
            return;
        }

        try { Clipboard.SetText(args); } catch { }

        string steamDir = FindSteamDir();
        if (string.IsNullOrWhiteSpace(steamDir))
        {
            MessageBox.Show("Steam folder was not found on this PC.\n\nYour launch args have been copied to the clipboard — paste them into EA App:\nLibrary → Apex Legends → Manage → Properties → Advanced launch options:\n\n" + args, "Launch Options (EA App)");
            return;
        }

        bool steamRunning = Process.GetProcessesByName("steam").Length > 0;
        bool restarted = false;
        if (steamRunning)
        {
            var res = MessageBox.Show(
                "Steam is currently running. Steam only reads launch options from localconfig.vdf at startup and overwrites it when closing.\n\n" +
                "Close Steam now, write your launch options, and restart Steam automatically?\n\n(If you click No, launch via 'LAUNCH APEX LEGENDS' — autoexec.cfg in the game cfg folder still applies your settings.)",
                "Sync Steam Launch Options", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (res != DialogResult.Yes) return;

            foreach (var p in Process.GetProcessesByName("steam"))
            {
                try { p.CloseMainWindow(); } catch { }
            }
            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < 12000 && Process.GetProcessesByName("steam").Length > 0)
                Thread.Sleep(400);

            if (Process.GetProcessesByName("steam").Length > 0)
            {
                MessageBox.Show("Steam did not fully close (it may still be syncing cloud saves or running in the tray).\nPlease Exit Steam from the system tray, then click 'Sync Steam Launch Args' again.", "Steam Still Running", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int nClosed = WriteSteamLaunchOptions(args);
            string steamExe = Path.Combine(steamDir, "steam.exe");
            if (File.Exists(steamExe))
            {
                try { Process.Start(new ProcessStartInfo(steamExe) { UseShellExecute = true }); restarted = true; } catch { }
            }
            ShowSteamSyncResult(nClosed, args, restarted, steamDir);
            return;
        }

        int n = WriteSteamLaunchOptions(args);
        ShowSteamSyncResult(n, args, false, steamDir);
    }

    private void ShowSteamSyncResult(int count, string args, bool restartedSteam, string steamDir)
    {
        string extra = count == 0
            ? "\n\n(No Steam user localconfig.vdf was found. Log into Steam once so userdata\\<id>\\config\\localconfig.vdf is created.)"
            : $"\n\nUpdated {count} Steam account profile(s) in userdata\\*\\config\\localconfig.vdf." +
              (restartedSteam ? "\nSteam has been restarted so it reads the new launch options." : "\nSteam was closed — launch options will load next time Steam starts.") +
              "\n\nEA App users: your args are also copied to the clipboard — paste into EA App → Apex → Manage → Properties → Advanced launch options.";

        MessageBox.Show("Steam launch options for Apex (app 1172470):\n\n" + args + extra, "Xefww ConfigEditor — Steam Launch Options", MessageBoxButtons.OK, MessageBoxIcon.Information);
        SetStatus("Steam launch options written (" + count + " profile(s)).");
    }

    private static string? SetLaunchOptionsInVdf(string text, string appId, string escapedArgs)
    {
        var lines = text.Replace("\r\n", "\n").Split('\n').ToList();
        string lineToken = $"\"{appId}\"";

        int appLine = -1;
        for (int i = 0; i < lines.Count; i++)
        {
            if (lines[i].Trim() == lineToken) { appLine = i; break; }
        }

        if (appLine >= 0)
        {
            int openIdx = -1;
            for (int j = appLine; j < Math.Min(appLine + 4, lines.Count); j++)
                if (lines[j].Contains('{')) { openIdx = j; break; }
            if (openIdx < 0) return null;
            int closeIdx = FindBlockEnd(lines, openIdx);
            if (closeIdx <= openIdx) return null;

            int existingLo = -1;
            for (int j = openIdx + 1; j < closeIdx; j++)
            {
                if (Regex.IsMatch(lines[j], @"^\s*""LaunchOptions""\s+"))
                {
                    existingLo = j;
                    break;
                }
            }

            if (existingLo >= 0)
            {
                string indent = Regex.Match(lines[existingLo], @"^\s*").Value;
                lines[existingLo] = $"{indent}\"LaunchOptions\"\t\t\"{escapedArgs}\"";
            }
            else
            {
                string indent = lines[openIdx].Length > 0 ? Regex.Match(lines[openIdx], @"^\s*").Value + "\t" : "\t\t\t\t\t\t";
                if (openIdx + 1 < lines.Count)
                {
                    string childIndent = Regex.Match(lines[openIdx + 1], @"^\s*").Value;
                    if (childIndent.Length > Regex.Match(lines[openIdx], @"^\s*").Value.Length) indent = childIndent;
                }
                lines.Insert(openIdx + 1, $"{indent}\"LaunchOptions\"\t\t\"{escapedArgs}\"");
            }
            return string.Join("\r\n", lines);
        }

        // App block not present yet -> create inside "apps" block
        for (int i = 0; i < lines.Count; i++)
        {
            if (lines[i].Trim() == "\"apps\"")
            {
                int openIdx = -1;
                for (int j = i; j < Math.Min(i + 4, lines.Count); j++)
                    if (lines[j].Contains('{')) { openIdx = j; break; }
                if (openIdx < 0) continue;
                string baseIndent = Regex.Match(lines[openIdx], @"^\s*").Value + "\t";
                lines.InsertRange(openIdx + 1, new[]
                {
                    $"{baseIndent}\"{appId}\"",
                    $"{baseIndent}{{",
                    $"{baseIndent}\t\"LaunchOptions\"\t\t\"{escapedArgs}\"",
                    $"{baseIndent}}}"
                });
                return string.Join("\r\n", lines);
            }
        }
        return null;
    }

    private static int FindBlockEnd(List<string> lines, int openLine)
    {
        int depth = 0;
        for (int i = openLine; i < lines.Count; i++)
        {
            string l = lines[i];
            bool inQuote = false;
            for (int c = 0; c < l.Length; c++)
            {
                char ch = l[c];
                if (ch == '"' && (c == 0 || l[c - 1] != '\\')) inQuote = !inQuote;
                else if (!inQuote)
                {
                    if (ch == '{') depth++;
                    else if (ch == '}') { depth--; if (depth == 0) return i; }
                }
            }
        }
        return -1;
    }
}
