using System.Text.RegularExpressions;

namespace XefwwConfigEditor;

public partial class Form1
{
    private static void UnlockFile(string path)
    {
        try { if (File.Exists(path)) File.SetAttributes(path, File.GetAttributes(path) & ~FileAttributes.ReadOnly); } catch { }
    }

    private static void LockFile(string path)
    {
        try { if (File.Exists(path)) File.SetAttributes(path, File.GetAttributes(path) | FileAttributes.ReadOnly); } catch { }
    }

    public void UnlockConfigNow()
    {
        try
        {
            string cfg = GetConfigDir();
            if (!string.IsNullOrWhiteSpace(cfg))
            {
                UnlockFile(Path.Combine(cfg, "videoconfig.txt"));
                UnlockFile(Path.Combine(cfg, "settings.cfg"));
            }
            UnlockFile(Path.Combine(GetProfileDir(), "profile.cfg"));

            bool prev = isSyncingInputs;
            isSyncingInputs = true;
            try { chkLockConfig.Checked = false; }
            finally { isSyncingInputs = prev; }
            SetControlText("config_lock_mode", "OFF (unlocked)");
            SaveAppSettings();
            SetStatus("Unlocked videoconfig.txt (read-only removed). You can now change settings in-game.");
        }
        catch (Exception ex) { SetStatus("Unlock failed: " + ex.Message); }
    }

    private static bool LooksXefwwModified(string key, string content)
    {
        if (string.IsNullOrEmpty(content)) return false;
        if (content.Contains("Xefww ConfigEditor BEGIN", StringComparison.Ordinal) ||
            content.Contains("// Xefww ConfigEditor", StringComparison.Ordinal)) return true;
        if (key == "videoconfig.txt")
        {
            return content.Contains("\"setting.backbufferCount\"", StringComparison.Ordinal) ||
                   content.Contains("\"setting.csm_quality_level\"", StringComparison.Ordinal) ||
                   content.Contains("\"setting.stream_enable\"", StringComparison.Ordinal);
        }
        if (key == "settings.cfg" && content.Contains("setting Reflex", StringComparison.Ordinal)) return true;
        return false;
    }

    private static string KeyBasePattern(string key)
    {
        // Old timestamped backups were named like videoconfig_20261230_215643.txt
        int dot = key.LastIndexOf('.');
        return dot > 0 ? key.Substring(0, dot) : key;
    }

    private string FindLatestTimestampedBackup(string key)
    {
        try
        {
            var stamps = GetBackupTimestamps();
            for (int i = 0; i < stamps.Count; i++)
            {
                string f = FindFileForKeyInGroup(key, stamps[i]);
                if (!string.IsNullOrEmpty(f) && File.Exists(f)) return f;
            }
        }
        catch { }
        return "";
    }

    private List<string> GetBackupTimestamps()
    {
        var set = new SortedSet<string>(StringComparer.Ordinal);
        if (!Directory.Exists(BackupsDir)) return new List<string>();
        foreach (var f in Directory.GetFiles(BackupsDir))
        {
            string name = Path.GetFileName(f);
            var m = Regex.Match(name, @"(?:^|_)(\d{8}_\d{6})(?:_|\.|$)");
            if (m.Success) set.Add(m.Groups[1].Value);
        }
        var list = set.ToList();
        list.Reverse(); // newest first
        return list;
    }

    private string FindFileForKeyInGroup(string key, string groupId)
    {
        if (groupId == "ORIGINAL")
        {
            string p = Path.Combine(BackupsDir, key + ".original");
            return File.Exists(p) ? p : "";
        }
        if (groupId == "LEGACY")
        {
            string p = Path.Combine(BackupsDir, key + ".backup");
            return File.Exists(p) ? p : "";
        }

        // New style: <yyyyMMdd_HHmmss>_<key>
        string pNew = Path.Combine(BackupsDir, $"{groupId}_{key}");
        if (File.Exists(pNew)) return pNew;

        // Old style: <base>_<yyyyMMdd_HHmmss>.<ext>
        string baseName = KeyBasePattern(key);
        string ext = key.Substring(key.LastIndexOf('.'));
        string pOld = Path.Combine(BackupsDir, $"{baseName}_{groupId}{ext}");
        if (File.Exists(pOld)) return pOld;

        return "";
    }

    public void BackupAllConfigFiles()
    {
        try
        {
            Directory.CreateDirectory(BackupsDir);
            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");

            foreach (var (key, src, _) in BackupItems())
            {
                string origPath = Path.Combine(BackupsDir, key + ".original");
                string absentPath = Path.Combine(BackupsDir, key + ".absent");

                // 1) Immutable .original backup (created ONCE, never overwritten)
                if (!File.Exists(origPath) && !File.Exists(absentPath))
                {
                    if (!File.Exists(src))
                    {
                        File.WriteAllText(absentPath, DateTime.Now.ToString("s"), Utf8NoBom);
                    }
                    else
                    {
                        string curText = File.ReadAllText(src);
                        bool curModified = LooksXefwwModified(key, curText);

                        if (!curModified)
                        {
                            File.Copy(src, origPath, false);
                        }
                        else
                        {
                            // Current file was already modified by Xefww: recover earliest clean pre-Xefww backup if one exists
                            string cleanBackup = FindEarliestCleanBackup(key);
                            if (!string.IsNullOrEmpty(cleanBackup))
                                File.Copy(cleanBackup, origPath, false);
                            else if (key == "gamecfg_autoexec.cfg")
                                File.WriteAllText(absentPath, "No pre-Xefww game cfg autoexec found; managed block will be stripped on restore.", Utf8NoBom);
                            else
                                File.Copy(src, origPath, false); // fallback so user always has a baseline
                        }
                    }
                }

                // 2) Timestamped deduplicated snapshot (only when content changed since last snapshot)
                if (File.Exists(src))
                {
                    string lastSnap = FindLatestTimestampedBackup(key);
                    bool sameAsLast = false;
                    if (!string.IsNullOrEmpty(lastSnap) && File.Exists(lastSnap))
                    {
                        try
                        {
                            var a = File.ReadAllBytes(src);
                            var b = File.ReadAllBytes(lastSnap);
                            if (a.Length == b.Length) { sameAsLast = true; for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) { sameAsLast = false; break; } }
                        }
                        catch { }
                    }
                    if (!sameAsLast)
                    {
                        string snapPath = Path.Combine(BackupsDir, $"{stamp}_{key}");
                        File.Copy(src, snapPath, true);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            SetStatus("Backup warning: " + ex.Message);
        }
    }

    private string FindEarliestCleanBackup(string key)
    {
        var candidates = new List<(DateTime when, string path)>();
        string baseName = KeyBasePattern(key);
        string ext = key.Substring(key.LastIndexOf('.'));
        foreach (var f in Directory.GetFiles(BackupsDir))
        {
            string name = Path.GetFileName(f);
            if (name.EndsWith(".original", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".absent", StringComparison.OrdinalIgnoreCase)) continue;
            bool match = false;
            if (name.StartsWith(baseName + "_", StringComparison.OrdinalIgnoreCase) || name.StartsWith("2026", StringComparison.OrdinalIgnoreCase) && name.EndsWith("_" + key, StringComparison.OrdinalIgnoreCase))
            {
                // exclude wrong extension for base matches
                if (name.StartsWith(baseName + "_", StringComparison.OrdinalIgnoreCase) && !name.EndsWith(ext, StringComparison.OrdinalIgnoreCase)) continue;
                match = true;
            }
            if (!match) continue;

            var m = Regex.Match(name, @"(\d{8})_(\d{6})");
            DateTime when = File.GetLastWriteTime(f);
            if (m.Success && DateTime.TryParseExact(m.Groups[1].Value + m.Groups[2].Value, "yyyyMMddHHmmss", null, System.Globalization.DateTimeStyles.None, out var dt))
                when = dt;
            candidates.Add((when, f));
        }

        foreach (var c in candidates.OrderBy(c => c.when))
        {
            try { if (!LooksXefwwModified(key, File.ReadAllText(c.path))) return c.path; }
            catch { }
        }
        return "";
    }

    public void RestoreOriginalBackups()
    {
        var dr = MessageBox.Show(
            "Restore your ORIGINAL pre-Xefww config files (.original backups)?\n\n" +
            "• videoconfig.txt read-only lock will be turned OFF.\n" +
            "• Auto-load will be paused so Xefww does not overwrite the restored files.\n" +
            "You can re-enable Auto-load or Apply anytime.",
            "Restore Original Config Backups", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (dr != DialogResult.Yes) return;

        int restored = 0;
        var missing = new List<string>();
        foreach (var (key, _, dst) in BackupItems())
        {
            try
            {
                UnlockFile(dst);
                string orig = Path.Combine(BackupsDir, key + ".original");
                string absent = Path.Combine(BackupsDir, key + ".absent");
                if (File.Exists(orig))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
                    File.Copy(orig, dst, true);
                    UnlockFile(dst);
                    restored++;
                }
                else if (File.Exists(absent))
                {
                    if (File.Exists(dst)) { File.Delete(dst); restored++; }
                }
                else
                {
                    missing.Add(key);
                }
            }
            catch (Exception ex)
            {
                SetStatus($"Restore warning ({key}): {ex.Message}");
            }
        }

        bool prev = isSyncingInputs;
        isSyncingInputs = true;
        try { chkLockConfig.Checked = false; chkAutoApply.Checked = false; }
        finally { isSyncingInputs = prev; }
        SetControlText("config_lock_mode", "OFF (unlocked)");
        SaveAppSettings();

        string msg = $"Restored {restored} original file(s) from .original backups.\n\n" +
                     "videoconfig.txt is now UNLOCKED and Auto-load is PAUSED so Apex can use your original settings.\n" +
                     (missing.Count > 0 ? "\nNo .original yet for: " + string.Join(", ", missing) + "\n(Click Apply once to create protected .original backups, or use 'Choose Backup' to pick a dated backup.)" : "");
        SetStatus(msg);
        MessageBox.Show(msg, "Xefww ConfigEditor — Restore Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    public void RestoreTimestampGroup(string groupId)
    {
        int restored = 0;
        foreach (var (key, _, dst) in BackupItems())
        {
            try
            {
                string src = FindFileForKeyInGroup(key, groupId);
                if (!string.IsNullOrEmpty(src) && File.Exists(src))
                {
                    UnlockFile(dst);
                    Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
                    File.Copy(src, dst, true);
                    UnlockFile(dst);
                    restored++;
                }
            }
            catch { }
        }

        bool prev = isSyncingInputs;
        isSyncingInputs = true;
        try { chkLockConfig.Checked = false; }
        finally { isSyncingInputs = prev; }
        SetControlText("config_lock_mode", "OFF (unlocked)");

        string label = groupId == "ORIGINAL" ? "Original (.original)" : groupId == "LEGACY" ? "Legacy .backup files" : groupId;
        string msg = $"Restored {restored} file(s) from backup: {label}\n(videoconfig.txt left unlocked so the game can read/update normally.)";
        SetStatus(msg);
        MessageBox.Show(msg, "Xefww ConfigEditor — Restore", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void OpenBackupsFolder()
    {
        try { Directory.CreateDirectory(BackupsDir); System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", $"\"{BackupsDir}\"") { UseShellExecute = true }); } catch { }
    }
}
