namespace XefwwConfigEditor;
internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        string installDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "XefwwConfigEditor");
        string installedExe = Path.Combine(installDir, "XefwwConfigEditor.exe");
        string currentExe = Environment.ProcessPath ?? Application.ExecutablePath;
        var args = Environment.GetCommandLineArgs();
        bool forceApp = args.Contains("--app");

        bool isDefaultInstalledPath = string.Equals(currentExe, installedExe, StringComparison.OrdinalIgnoreCase);
        // Also treat any path under an install dir that has install marker as app mode? Keep simple: if launched from anywhere else, show installer unless --app or named like app after install.
        bool hasMarker = File.Exists(Path.Combine(Path.GetDirectoryName(currentExe) ?? "", "installed.marker"));

        if (!isDefaultInstalledPath && !hasMarker && !forceApp)
        {
            Application.Run(new InstallerForm(installDir, installedExe));
            return;
        }

        if (!hasMarker)
        {
            try { File.WriteAllText(Path.Combine(Path.GetDirectoryName(currentExe) ?? "", "installed.marker"), DateTime.Now.ToString("s")); } catch { }
        }

        var app = new Form1();
        app.PreloadAndEnsureConfigsOnStartup();
        Application.Run(app);
    }
}
