using System.Diagnostics;
using System.Runtime.InteropServices;

namespace XefwwConfigEditor;

public class InstallerForm : Form
{
    private readonly string InstallDir;
    private readonly string InstalledExe;
    private TextBox txtPath = null!;
    private CheckBox chkDesktop = null!;
    private CheckBox chkStart = null!;
    private Label lblStatus = null!;
    private ProgressBar bar = null!;

    public InstallerForm(string installDir, string installedExe)
    {
        InstallDir = installDir;
        InstalledExe = installedExe;
        BuildUi();
    }

    private void BuildUi()
    {
        Text = "Xefww ConfigEditor - Installer";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        Size = new Size(660, 560);
        BackColor = Color.FromArgb(12, 16, 22);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 9.5f);
        try { Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath ?? Application.ExecutablePath); } catch { }

        var header = new Panel { Dock = DockStyle.Top, Height = 110, BackColor = Color.FromArgb(24, 92, 196) };
        Controls.Add(header);

        var logo = new Panel { Size = new Size(58, 58), Location = new Point(24, 24), BackColor = Color.FromArgb(18, 74, 168) };
        logo.Paint += (s, e) =>
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var b = new SolidBrush(Color.White);
            using var f = new Font("Segoe UI", 26, FontStyle.Bold);
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            e.Graphics.DrawString("X", f, b, new RectangleF(0, 0, 58, 58), sf);
        };
        header.Controls.Add(logo);

        header.Controls.Add(new Label { Text = "Xefww ConfigEditor", Font = new Font("Segoe UI", 22, FontStyle.Bold), ForeColor = Color.White, AutoSize = true, Location = new Point(96, 20) });
        header.Controls.Add(new Label { Text = "Apex Legends Competitive Config  •  Installer & App in one EXE", ForeColor = Color.FromArgb(224, 238, 255), AutoSize = true, Location = new Point(100, 66) });

        int y = 130;
        Controls.Add(new Label
        {
            Text = "Welcome! This single file is BOTH the installer and the desktop app.\r\n\r\n• Install it to your PC (recommended) with Desktop + Start Menu shortcuts.\r\n• Once installed, double-clicking XefwwConfigEditor.exe opens the app directly.\r\n• Auto-applies & locks your competitive config before Apex launches.\r\n• Edit FOV, FPS cap, textures, shadows, effects and more inside the app.",
            ForeColor = Color.FromArgb(218, 230, 244),
            AutoSize = false,
            Size = new Size(600, 175),
            Location = new Point(24, y)
        });
        y += 186;

        Controls.Add(new Label { Text = "Install location:", ForeColor = Color.FromArgb(170, 190, 214), AutoSize = true, Location = new Point(24, y), Font = new Font("Segoe UI", 9, FontStyle.Bold) });
        y += 24;
        txtPath = new TextBox { Text = InstallDir, Location = new Point(24, y), Width = 490, BackColor = Color.FromArgb(28, 38, 52), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
        Controls.Add(txtPath);
        var btnBrowse = new Button { Text = "Browse...", Location = new Point(524, y - 1), Size = new Size(92, 27), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(36, 48, 66), ForeColor = Color.White };
        btnBrowse.FlatAppearance.BorderColor = Color.FromArgb(60, 80, 108);
        btnBrowse.Click += (s, e) =>
        {
            using var dlg = new FolderBrowserDialog { Description = "Choose install folder", SelectedPath = txtPath.Text };
            if (dlg.ShowDialog() == DialogResult.OK) txtPath.Text = dlg.SelectedPath;
        };
        Controls.Add(btnBrowse);
        y += 38;

        chkDesktop = new CheckBox { Text = "Create Desktop shortcut", Checked = true, AutoSize = true, Location = new Point(24, y), ForeColor = Color.White };
        chkStart = new CheckBox { Text = "Create Start Menu shortcut", Checked = true, AutoSize = true, Location = new Point(230, y), ForeColor = Color.White };
        Controls.Add(chkDesktop); Controls.Add(chkStart);
        y += 32;

        bar = new ProgressBar { Location = new Point(24, y), Width = 592, Height = 8, Style = ProgressBarStyle.Blocks };
        Controls.Add(bar);
        y += 16;

        lblStatus = new Label { Text = "Ready to install.", ForeColor = Color.FromArgb(120, 190, 255), AutoSize = true, Location = new Point(24, y) };
        Controls.Add(lblStatus);

        var btnRunNoInstall = new Button { Text = "Run Once (No Install)", Location = new Point(24, 478), Size = new Size(180, 38), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(32, 42, 58), ForeColor = Color.White, Cursor = Cursors.Hand };
        btnRunNoInstall.FlatAppearance.BorderColor = Color.FromArgb(64, 84, 112);
        btnRunNoInstall.Click += (s, e) =>
        {
            Process.Start(new ProcessStartInfo { FileName = Environment.ProcessPath ?? Application.ExecutablePath, Arguments = "--app", UseShellExecute = true });
            Application.Exit();
        };
        Controls.Add(btnRunNoInstall);

        var btnCancel = new Button { Text = "Cancel", Location = new Point(432, 478), Size = new Size(88, 38), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(32, 42, 58), ForeColor = Color.White, Cursor = Cursors.Hand };
        btnCancel.FlatAppearance.BorderColor = Color.FromArgb(64, 84, 112);
        btnCancel.Click += (s, e) => { Close(); Application.Exit(); };
        Controls.Add(btnCancel);

        var btnInstall = new Button { Text = "INSTALL", Location = new Point(528, 478), Size = new Size(88, 38), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(24, 92, 196), ForeColor = Color.White, Font = new Font("Segoe UI", 9, FontStyle.Bold), Cursor = Cursors.Hand };
        btnInstall.FlatAppearance.BorderColor = Color.FromArgb(80, 150, 255);
        btnInstall.Click += (s, e) => DoInstall();
        Controls.Add(btnInstall);
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHChangeNotify(uint wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

    private void DoInstall()
    {
        try
        {
            string dir = txtPath.Text.Trim();
            if (string.IsNullOrWhiteSpace(dir)) throw new Exception("Please choose an install folder.");
            Directory.CreateDirectory(dir);

            lblStatus.Text = "Installing files...";
            bar.Value = 25; Application.DoEvents();

            string target = Path.Combine(dir, "XefwwConfigEditor.exe");
            string self = Environment.ProcessPath ?? Application.ExecutablePath;

            if (!string.Equals(self, target, StringComparison.OrdinalIgnoreCase))
            {
                File.Copy(self, target, true);
            }

            bar.Value = 55; Application.DoEvents();
            lblStatus.Text = "Creating shortcuts...";

            var shellType = Type.GetTypeFromProgID("WScript.Shell");
            dynamic shell = Activator.CreateInstance(shellType)!;

            if (chkStart.Checked)
            {
                string startMenu = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Microsoft", "Windows", "Start Menu", "Programs");
                Directory.CreateDirectory(startMenu);
                dynamic lnk = shell.CreateShortcut(Path.Combine(startMenu, "Xefww ConfigEditor.lnk"));
                lnk.TargetPath = target;
                lnk.WorkingDirectory = dir;
                lnk.Description = "Xefww ConfigEditor - Apex Legends";
                lnk.Save();
            }

            if (chkDesktop.Checked)
            {
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                dynamic lnk2 = shell.CreateShortcut(Path.Combine(desktop, "Xefww ConfigEditor.lnk"));
                lnk2.TargetPath = target;
                lnk2.WorkingDirectory = dir;
                lnk2.Description = "Xefww ConfigEditor - Apex Legends";
                lnk2.Save();
            }

            bar.Value = 85; Application.DoEvents();

            // Uninstaller next to app
            File.WriteAllText(Path.Combine(dir, "installed.marker"), DateTime.Now.ToString("s"));
            File.WriteAllText(Path.Combine(dir, "Uninstall.txt"),
                "To uninstall: delete this folder and remove the Xefww ConfigEditor shortcuts on Desktop and Start Menu.\r\n");

            lblStatus.Text = "Install complete! Launching app...";
            bar.Value = 100; Application.DoEvents();

            // Launch the installed exe (opens straight into the app because it's in the install folder)
            Process.Start(new ProcessStartInfo { FileName = target, UseShellExecute = true });
            Close();
            Application.Exit();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Install failed:\n" + ex.Message, "Xefww ConfigEditor Installer", MessageBoxButtons.OK, MessageBoxIcon.Error);
            lblStatus.Text = "Install failed.";
            lblStatus.ForeColor = Color.FromArgb(255, 130, 130);
        }
    }
}
