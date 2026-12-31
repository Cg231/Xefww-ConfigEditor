using System.Globalization;

namespace XefwwConfigEditor;

public class TrueSensForm : Form
{
    private const double Yaw = 0.022; // Apex / Source default m_yaw (degrees per mouse count)
    private readonly Action<string> onApply;

    private readonly TextBox txtDpi = null!;
    private readonly TextBox txtCurrentSens = null!;
    private readonly TextBox txtTargetCm = null!;
    private readonly TextBox txtMeasuredCm = null!;
    private readonly Label lblCurrentCm = null!;
    private readonly Label lblTargetResult = null!;
    private readonly Label lblMeasuredResult = null!;
    private readonly Label lblRefTable = null!;
    private readonly Label lblBottomStatus = null!;

    private readonly Color Bg = Color.FromArgb(12, 16, 22);
    private readonly Color Panel = Color.FromArgb(20, 27, 37);
    private readonly Color Panel2 = Color.FromArgb(28, 38, 52);
    private readonly Color SideInput = Color.FromArgb(32, 44, 62);
    private readonly Color Line = Color.FromArgb(45, 62, 84);
    private readonly Color TextCol = Color.FromArgb(236, 242, 248);
    private readonly Color Muted = Color.FromArgb(156, 173, 191);
    private readonly Color Accent = Color.FromArgb(66, 150, 255);
    private readonly Color Accent2 = Color.FromArgb(24, 92, 196);
    private readonly Color GreenBtn = Color.FromArgb(22, 118, 82);

    public TrueSensForm(string currentSens, Action<string> applyCallback)
    {
        onApply = applyCallback ?? (_ => { });

        Text = "True Sens — Sensitivity & cm/360 Tools — Xefww ConfigEditor";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(664, 682);
        BackColor = Bg;
        ForeColor = TextCol;
        Font = new Font("Segoe UI", 9.5f);
        try { Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath ?? Application.ExecutablePath); } catch { }

        // Header
        Controls.Add(Lbl("True Sens — cm/360 & Measured Sensitivity", 20, 12, 624, 28, 13f, Accent, true));
        Controls.Add(Lbl("Apex yaw (m_yaw) = 0.022° per count  ·  sens = (360 × 2.54) ÷ (cm/360 × DPI × 0.022)", 20, 40, 624, 20, 8.5f, Muted, false));

        // Box 1: DPI & current sensitivity
        var b1 = Box(16, 70, 632, 112, "DPI & Current Sensitivity");
        b1.Controls.Add(Lbl("Mouse DPI:", 12, 38, 108, 22, 9f, TextCol, true));
        txtDpi = BoxIn(b1, "800", 120, 35, 130);
        b1.Controls.Add(Lbl("Current sens:", 272, 38, 100, 22, 9f, TextCol, true));
        txtCurrentSens = BoxIn(b1, CleanNum(currentSens, "1.2"), 374, 35, 130);
        lblCurrentCm = Lbl("", 12, 74, 608, 28, 9.5f, Accent, true);
        b1.Controls.Add(lblCurrentCm);
        Controls.Add(b1);

        // Box 2: Target cm/360 solver
        var b2 = Box(16, 192, 632, 132, "1) Solve Sensitivity for a Target cm/360");
        b2.Controls.Add(Lbl("Type the physical distance (cm) you want for one full 360° turn:", 12, 32, 608, 20, 8.5f, Muted, false));
        b2.Controls.Add(Lbl("Target cm/360:", 12, 60, 108, 22, 9f, TextCol, true));
        txtTargetCm = BoxIn(b2, "30", 120, 57, 110);
        lblTargetResult = Lbl("", 244, 59, 374, 24, 10f, Accent, true);
        b2.Controls.Add(lblTargetResult);
        b2.Controls.Add(Btn("Apply Sensitivity", 12, 92, 180, 32, GreenBtn, true, (s, e) =>
        {
            if (TryCalcSensFromCm(txtTargetCm.Text, out double sens, out string msg))
                ApplyValue(FormatSens(sens));
            else
                MessageBox.Show(msg, "True Sens", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }));
        b2.Controls.Add(Lbl("Updates Mouse Sensitivity in the main window", 204, 97, 414, 22, 8.5f, Muted, false));
        Controls.Add(b2);

        // Box 3: Measured physical cm
        var b3 = Box(16, 334, 632, 150, "2) True Sens from Measured Physical Distance");
        b3.Controls.Add(Lbl("In the Firing Range: mark your mouse position on the desk, do ONE exact 360° turn, and measure how many centimetres your mouse actually moved:", 12, 30, 608, 38, 8.5f, Muted, false));
        b3.Controls.Add(Lbl("Measured cm:", 12, 78, 108, 22, 9f, TextCol, true));
        txtMeasuredCm = BoxIn(b3, "30", 120, 75, 110);
        lblMeasuredResult = Lbl("", 244, 77, 374, 24, 10f, Accent, true);
        b3.Controls.Add(lblMeasuredResult);
        b3.Controls.Add(Btn("Use Measured Sens", 12, 108, 180, 32, GreenBtn, true, (s, e) =>
        {
            if (TryCalcSensFromCm(txtMeasuredCm.Text, out double sens, out string msg))
                ApplyValue(FormatSens(sens));
            else
                MessageBox.Show(msg, "True Sens", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }));
        b3.Controls.Add(Lbl("Matches your real physical mouse movement to the exact 360°", 204, 113, 414, 22, 8.5f, Muted, false));
        Controls.Add(b3);

        // Box 4: Quick reference
        var b4 = Box(16, 494, 632, 116, "Quick Reference (Sensitivity at your entered DPI)");
        lblRefTable = new Label { Location = new Point(12, 30), Size = new Size(608, 80), Font = new Font("Consolas", 9f), ForeColor = TextCol, BackColor = Color.Transparent };
        b4.Controls.Add(lblRefTable);
        Controls.Add(b4);

        lblBottomStatus = Lbl("Tip: after applying here, click APPLY CONFIG TO GAME (or LAUNCH APEX) to write it to Apex.", 16, 620, 500, 52, 8.5f, Muted, false);
        Controls.Add(lblBottomStatus);
        Controls.Add(Btn("Close", 524, 626, 124, 38, Accent2, true, (s, e) => Close()));

        txtDpi.TextChanged += (s, e) => Recalc();
        txtCurrentSens.TextChanged += (s, e) => Recalc();
        txtTargetCm.TextChanged += (s, e) => Recalc();
        txtMeasuredCm.TextChanged += (s, e) => Recalc();

        Recalc();
    }

    private Panel Box(int x, int y, int w, int h, string title)
    {
        var p = new Panel { Location = new Point(x, y), Size = new Size(w, h), BackColor = Panel };
        p.Paint += (s, e) => { using var pen = new Pen(Line); e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1); };
        p.Controls.Add(Lbl(title, 12, 7, w - 24, 24, 10f, Accent, true));
        return p;
    }

    private Label Lbl(string text, int x, int y, int w, int h, float size, Color col, bool bold)
        => new() { Text = text, Location = new Point(x, y), Size = new Size(w, h), Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular), ForeColor = col, BackColor = Color.Transparent, UseMnemonic = false };

    private TextBox BoxIn(Panel parent, string text, int x, int y, int w)
    {
        var t = new TextBox { Text = text, Location = new Point(x, y), Size = new Size(w, 26), BackColor = SideInput, ForeColor = TextCol, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 10f) };
        parent.Controls.Add(t);
        return t;
    }

    private Button Btn(string text, int x, int y, int w, int h, Color bg, bool bold, EventHandler click)
    {
        var b = new Button { Text = text, Location = new Point(x, y), Size = new Size(w, h), FlatStyle = FlatStyle.Flat, BackColor = bg, ForeColor = Color.White, Font = new Font("Segoe UI", 9.5f, bold ? FontStyle.Bold : FontStyle.Regular), Cursor = Cursors.Hand, UseVisualStyleBackColor = false };
        b.FlatAppearance.BorderColor = Line;
        b.Click += click;
        return b;
    }

    private void Recalc()
    {
        double.TryParse(Norm(txtDpi.Text), NumberStyles.Float, CultureInfo.InvariantCulture, out double dpi);
        double.TryParse(Norm(txtCurrentSens.Text), NumberStyles.Float, CultureInfo.InvariantCulture, out double sens);
        if (dpi <= 0) dpi = 800;

        if (sens > 0)
        {
            double cm360 = (360.0 * 2.54) / (sens * Yaw * dpi);
            double inches = cm360 / 2.54;
            lblCurrentCm.Text = $"eDPI: {dpi * sens:0.#}   |   Current distance per 360°: {cm360:0.00} cm ({inches:0.00} in)";
        }
        else lblCurrentCm.Text = "Enter your DPI and current sensitivity above to see cm/360.";

        if (TryCalcSensFromCm(txtTargetCm.Text, out double st, out _))
            lblTargetResult.Text = $"→ Sensitivity = {FormatSens(st)}";
        else lblTargetResult.Text = "→ Enter a positive target cm";

        if (TryCalcSensFromCm(txtMeasuredCm.Text, out double sm, out _))
        {
            string extra = "";
            if (sens > 0)
            {
                double cmCur = (360.0 * 2.54) / (sens * Yaw * dpi);
                if (double.TryParse(Norm(txtMeasuredCm.Text), NumberStyles.Float, CultureInfo.InvariantCulture, out double mcm) && mcm > 0)
                    extra = $"  ({(mcm / cmCur - 1) * 100:+0.0;-0.0;0.0}% vs current cm)";
            }
            lblMeasuredResult.Text = $"→ True sens = {FormatSens(sm)}{extra}";
        }
        else lblMeasuredResult.Text = "→ Enter measured cm moved";

        double[] refs = { 20, 25, 30, 40, 50 };
        string row1 = "cm/360:".PadRight(16);
        string row2 = "Sens:".PadRight(16);
        foreach (double r in refs)
        {
            row1 += (r + " cm").PadRight(16);
            row2 += FormatSens((360.0 * 2.54) / (r * Yaw * dpi)).PadRight(16);
        }
        lblRefTable.Text = $"At {dpi:0} DPI:\r\n" + row1 + "\r\n" + row2;
    }

    private bool TryCalcSensFromCm(string cmText, out double sens, out string msg)
    {
        sens = 0;
        double.TryParse(Norm(txtDpi.Text), NumberStyles.Float, CultureInfo.InvariantCulture, out double dpi);
        if (dpi <= 0)
        {
            msg = "Please enter a valid mouse DPI (for example 800 or 1600).";
            return false;
        }
        if (!double.TryParse(Norm(cmText), NumberStyles.Float, CultureInfo.InvariantCulture, out double cm) || cm <= 1 || cm > 1000)
        {
            msg = "Please enter a realistic cm/360 distance (between 2 and 200 cm, e.g. 30).";
            return false;
        }
        sens = (360.0 * 2.54) / (cm * dpi * Yaw);
        msg = "";
        return true;
    }

    private void ApplyValue(string sensStr)
    {
        onApply(sensStr);
        txtCurrentSens.Text = sensStr;
        lblBottomStatus.Text = $"Applied mouse_sensitivity = {sensStr} to the main window!\nClick APPLY CONFIG TO GAME (or LAUNCH APEX) to write it into settings.cfg.";
        Recalc();
    }

    private static string Norm(string s) => (s ?? "").Trim().Replace(',', '.');
    private static string FormatSens(double v) => v.ToString("0.####", CultureInfo.InvariantCulture);

    private static string CleanNum(string s, string def)
    {
        if (double.TryParse(Norm(s), NumberStyles.Float, CultureInfo.InvariantCulture, out double d) && d > 0)
            return d.ToString("0.####", CultureInfo.InvariantCulture);
        return def;
    }
}
