using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Web.Script.Serialization;

internal static class NeonGlassPainter {
    public static readonly Color BgTop = Color.FromArgb(0x0E, 0x14, 0x22);
    public static readonly Color BgMid = Color.FromArgb(0x13, 0x1C, 0x2F);
    public static readonly Color BgBot = Color.FromArgb(0x0F, 0x16, 0x25);
    public static readonly Color CardBg = Color.FromArgb(0x13, 0x1B, 0x2C);
    public static readonly Color CardBorder = Color.FromArgb(0x27, 0x36, 0x50);
    public static readonly Color TextPrimary = Color.FromArgb(0xF1, 0xF5, 0xF9);
    public static readonly Color TextSecondary = Color.FromArgb(0xB8, 0xC7, 0xDC);
    public static readonly Color AccentBlue = Color.FromArgb(0x38, 0xBD, 0xF8);
    public static readonly Color AccentGreen = Color.FromArgb(0x22, 0xC5, 0x5E);
    public static readonly Color DangerRed = Color.FromArgb(0xF4, 0x3F, 0x5E);

    public static GraphicsPath RoundRect(RectangleF r, float rad) {
        var p = new GraphicsPath();
        float d = Math.Min(rad * 2f, Math.Min(r.Width, r.Height));
        if (d <= 1f) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static LinearGradientBrush CreateRainbowBrush(RectangleF rect, int alpha) {
        var br = new LinearGradientBrush(new PointF(rect.Left, rect.Top), new PointF(rect.Right, rect.Bottom),
            Color.FromArgb(alpha, 0xFF, 0x4D, 0x6D), Color.FromArgb(alpha, 0xEC, 0x48, 0x99));
        var cb = new ColorBlend(6);
        cb.Colors = new[] {
            Color.FromArgb(alpha, 0xFF, 0x4D, 0x6D),
            Color.FromArgb(alpha, 0xFF, 0xB8, 0x30),
            Color.FromArgb(alpha, 0x34, 0xD3, 0x99),
            Color.FromArgb(alpha, 0x38, 0xBD, 0xF8),
            Color.FromArgb(alpha, 0xA8, 0x55, 0xF7),
            Color.FromArgb(alpha, 0xEC, 0x48, 0x99)
        };
        cb.Positions = new[] { 0f, 0.22f, 0.44f, 0.68f, 0.86f, 1f };
        br.InterpolationColors = cb;
        return br;
    }

    public static void PaintGlassSurface(Graphics g, int w, int h, float rad) {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var full = new RectangleF(0.5f, 0.5f, w - 1f, h - 1f);
        using (var path = RoundRect(full, rad)) {
            using (var bg = new LinearGradientBrush(new PointF(0, 0), new PointF(w, h), BgTop, BgBot)) {
                var cb = new ColorBlend(3);
                cb.Colors = new[] { BgTop, BgMid, BgBot };
                cb.Positions = new[] { 0f, 0.52f, 1f };
                bg.InterpolationColors = cb;
                g.FillPath(bg, path);
            }
            var oldClip = g.Clip;
            g.SetClip(path, CombineMode.Intersect);
            // Subtle bottom-right ambient cyan-blue aura like the reference UI
            using (var auraPath = new GraphicsPath()) {
                auraPath.AddEllipse(w * 0.48f, h * 0.30f, w * 0.65f, h * 1.15f);
                using (var pgb = new PathGradientBrush(auraPath)) {
                    pgb.CenterColor = Color.FromArgb(42, 0x38, 0xBD, 0xF8);
                    pgb.SurroundColors = new[] { Color.FromArgb(0, 0x13, 0x1C, 0x2F) };
                    g.FillPath(pgb, auraPath);
                }
            }
            using (var auraPath2 = new GraphicsPath()) {
                auraPath2.AddEllipse(-w * 0.12f, -h * 0.28f, w * 0.55f, h * 0.72f);
                using (var pgb = new PathGradientBrush(auraPath2)) {
                    pgb.CenterColor = Color.FromArgb(26, 0xFF, 0x5B, 0x79);
                    pgb.SurroundColors = new[] { Color.FromArgb(0, 0x0E, 0x14, 0x22) };
                    g.FillPath(pgb, auraPath2);
                }
            }
            g.Clip = oldClip;

            // Soft inner rainbow bloom + crisp rainbow border
            using (var outerBr = CreateRainbowBrush(full, 85))
            using (var outerPen = new Pen(outerBr, 3.6f)) {
                g.DrawPath(outerPen, path);
            }
            using (var mainBr = CreateRainbowBrush(full, 240))
            using (var mainPen = new Pen(mainBr, 1.55f)) {
                g.DrawPath(mainPen, path);
            }
            var innerRect = new RectangleF(2.0f, 2.0f, w - 4f, h - 4f);
            using (var innerPath = RoundRect(innerRect, Math.Max(2f, rad - 1.5f)))
            using (var hiPen = new Pen(Color.FromArgb(26, 255, 255, 255), 1f)) {
                g.DrawPath(hiPen, innerPath);
            }
        }
    }

    public static void DrawMiniStar(Graphics g, RectangleF r) {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f;
        float k = 0.22f;
        using (var path = new GraphicsPath()) {
            path.AddBezier(cx, r.Top, cx, cy - r.Height * k, cx + r.Width * k, cy, r.Right, cy);
            path.AddBezier(r.Right, cy, cx + r.Width * k, cy, cx, cy + r.Height * k, cx, r.Bottom);
            path.AddBezier(cx, r.Bottom, cx, cy + r.Height * k, cx - r.Width * k, cy, r.Left, cy);
            path.AddBezier(r.Left, cy, cx - r.Width * k, cy, cx, cy - r.Height * k, cx, r.Top);
            path.CloseFigure();
            using (var br = new LinearGradientBrush(new PointF(r.Left, r.Top), new PointF(r.Right, r.Bottom),
                Color.FromArgb(0xFF, 0x4B, 0x6E), Color.FromArgb(0x38, 0xBD, 0xF8))) {
                var cb = new ColorBlend(4);
                cb.Colors = new[] {
                    Color.FromArgb(0xFF, 0x4B, 0x6E),
                    Color.FromArgb(0xFF, 0xD4, 0x26),
                    Color.FromArgb(0x22, 0xE5, 0x6B),
                    Color.FromArgb(0x38, 0xBD, 0xF8)
                };
                cb.Positions = new[] { 0f, 0.34f, 0.67f, 1f };
                br.InterpolationColors = cb;
                g.FillPath(br, path);
            }
        }
    }

    public static void DrawRowCard(Graphics g, RectangleF rect, Color barColor) {
        if (rect.Width <= 4 || rect.Height <= 4) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var path = RoundRect(rect, 9f)) {
            using (var br = new SolidBrush(Color.FromArgb(195, CardBg.R, CardBg.G, CardBg.B))) g.FillPath(br, path);
            using (var pen = new Pen(Color.FromArgb(150, CardBorder.R, CardBorder.G, CardBorder.B), 1f)) g.DrawPath(pen, path);
        }
        var bar = new RectangleF(rect.X + 10f, rect.Y + 8f, 3.2f, Math.Max(14f, rect.Height - 16f));
        using (var barPath = RoundRect(bar, 1.6f))
        using (var barBr = new SolidBrush(barColor)) {
            g.FillPath(barBr, barPath);
        }
    }

    public static Bitmap CaptureFormOffscreen(Form form) {
        var prevStart = form.StartPosition;
        var prevOpacity = form.Opacity;
        var prevTaskbar = form.ShowInTaskbar;
        var prevTop = form.TopMost;
        form.StartPosition = FormStartPosition.Manual;
        form.ShowInTaskbar = false;
        form.TopMost = false;
        form.Opacity = 1.0;
        form.Location = new Point(-20000, -20000);
        form.Show();
        form.PerformLayout();
        form.Refresh();
        Application.DoEvents();
        var bmp = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(bmp, new Rectangle(0, 0, form.Width, form.Height));
        form.Hide();
        form.StartPosition = prevStart;
        form.Opacity = prevOpacity;
        form.ShowInTaskbar = prevTaskbar;
        form.TopMost = prevTop;
        return bmp;
    }
}

sealed class NeonCapsuleButton : Control {
    public string IconKind { get; set; }
    public bool Highlighted { get; set; }
    public bool DangerHover { get; set; }
    bool _hover;

    public NeonCapsuleButton(string text, string iconKind, bool highlighted, bool dangerHover) {
        Text = text;
        IconKind = iconKind ?? "";
        Highlighted = highlighted;
        DangerHover = dangerHover;
        Font = new Font("Microsoft YaHei UI", 9f);
        ForeColor = NeonGlassPainter.TextPrimary;
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
        BackColor = Color.Transparent;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new RectangleF(1f, 1f, Width - 2f, Height - 2f);
        float rad = r.Height / 2f;

        Color fill;
        Color stroke;
        if (!Enabled) {
            fill = Color.FromArgb(70, 0x1E, 0x29, 0x3B);
            stroke = Color.FromArgb(60, 0x47, 0x55, 0x69);
        } else if (Highlighted) {
            fill = _hover ? Color.FromArgb(165, 0x1D, 0x4E, 0xD8) : Color.FromArgb(118, 0x1E, 0x3A, 0x5F);
            stroke = _hover ? Color.FromArgb(245, 0x7D, 0xD3, 0xFC) : Color.FromArgb(215, 0x38, 0xBD, 0xF8);
        } else if (DangerHover && _hover) {
            fill = Color.FromArgb(145, 0x7F, 0x1D, 0x1D);
            stroke = Color.FromArgb(200, 0xF8, 0x71, 0x71);
        } else {
            fill = _hover ? Color.FromArgb(150, 0x26, 0x33, 0x4A) : Color.FromArgb(115, 0x1B, 0x25, 0x38);
            stroke = _hover ? Color.FromArgb(170, 0x64, 0x74, 0x8B) : Color.FromArgb(105, 0x47, 0x55, 0x69);
        }

        using (var path = NeonGlassPainter.RoundRect(r, rad)) {
            if (Highlighted && Enabled) {
                using (var glowPen = new Pen(Color.FromArgb(65, 0x38, 0xBD, 0xF8), 3f)) g.DrawPath(glowPen, path);
            }
            using (var br = new SolidBrush(fill)) g.FillPath(br, path);
            using (var pen = new Pen(stroke, 1.2f)) g.DrawPath(pen, path);
        }

        Color fg = Enabled ? (Highlighted ? Color.White : NeonGlassPainter.TextPrimary) : Color.FromArgb(120, 0x94, 0xA3, 0xB8);
        int textLeft = 0;
        int textRight = Width;
        float midY = Height / 2f;

        if (IconKind == "expand") {
            float ix = 12f, iy = midY - 5.5f;
            using (var pen = new Pen(Color.FromArgb(0x7D, 0xD3, 0xFC), 1.4f))
            using (var ip = NeonGlassPainter.RoundRect(new RectangleF(ix, iy, 12f, 11f), 2.5f)) {
                g.DrawPath(pen, ip);
                g.DrawLine(pen, ix + 3f, iy + 5.5f, ix + 9f, iy + 5.5f);
                g.DrawLine(pen, ix + 3f, iy + 8f, ix + 7f, iy + 8f);
            }
            textLeft = 22;
        } else if (IconKind == "eye") {
            float ix = 12f, iy = midY - 4.5f;
            using (var pen = new Pen(Color.FromArgb(0xB8, 0xC7, 0xDC), 1.35f)) {
                g.DrawArc(pen, ix, iy, 12f, 9f, 0, 360);
                g.DrawEllipse(pen, ix + 4.3f, iy + 2.8f, 3.4f, 3.4f);
                g.DrawLine(pen, ix + 1f, iy + 8.5f, ix + 11f, iy + 0.5f);
            }
            textLeft = 22;
        } else if (IconKind == "stop") {
            float ix = 14f, iy = midY - 4.8f;
            using (var p = NeonGlassPainter.RoundRect(new RectangleF(ix, iy, 9.5f, 9.5f), 2.2f))
            using (var br = new SolidBrush(NeonGlassPainter.DangerRed)) {
                g.FillPath(br, p);
            }
            textLeft = 20;
        } else if (IconKind == "font") {
            float ax = Width - 16f, ay = midY - 1.5f;
            using (var pen = new Pen(Color.FromArgb(0xB8, 0xC7, 0xDC), 1.4f)) {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                g.DrawLine(pen, ax, ay, ax + 3.5f, ay + 3.5f);
                g.DrawLine(pen, ax + 3.5f, ay + 3.5f, ax + 7f, ay);
            }
            textRight = Width - 14;
        }

        var textRect = new Rectangle(textLeft, 0, Math.Max(10, textRight - textLeft), Height);
        TextRenderer.DrawText(g, Text, Font, textRect, fg,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
    }
}

sealed class NeonSettingsDialog : Form {
    Point _drag;
    public NeonSettingsDialog() {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ShowInTaskbar = true;
        TopMost = true;
        DoubleBuffered = true;
        BackColor = NeonGlassPainter.BgTop;
        ForeColor = NeonGlassPainter.TextPrimary;
        Opacity = 0.97;
        ClientSize = new Size(I18n.IsEnglish ? 476 : 452, 248);
        UpdateRoundRegion();
        MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) _drag = Point.Subtract(Cursor.Position, new Size(Location)); };
        MouseMove += (s, e) => { if (e.Button == MouseButtons.Left) Location = Point.Subtract(Cursor.Position, new Size(_drag)); };
    }
    void UpdateRoundRegion() {
        using (var path = NeonGlassPainter.RoundRect(new RectangleF(0, 0, Width, Height), 16f)) {
            var old = Region;
            Region = new Region(path);
            if (old != null) old.Dispose();
        }
    }
    protected override void OnResize(EventArgs e) { base.OnResize(e); UpdateRoundRegion(); Invalidate(); }
    protected override void OnPaint(PaintEventArgs e) {
        NeonGlassPainter.PaintGlassSurface(e.Graphics, Width, Height, 16f);
        NeonGlassPainter.DrawMiniStar(e.Graphics, new RectangleF(18f, 15f, 18f, 18f));
        using (var sepBr = new LinearGradientBrush(new PointF(16, 46), new PointF(Width - 16, 46),
            Color.FromArgb(0, 0x94, 0xA3, 0xB8), Color.FromArgb(0, 0x94, 0xA3, 0xB8))) {
            var cb = new ColorBlend(4);
            cb.Colors = new[] { Color.FromArgb(0, 0x94, 0xA3, 0xB8), Color.FromArgb(70, 0x94, 0xA3, 0xB8), Color.FromArgb(70, 0x94, 0xA3, 0xB8), Color.FromArgb(0, 0x94, 0xA3, 0xB8) };
            cb.Positions = new[] { 0f, 0.2f, 0.8f, 1f };
            sepBr.InterpolationColors = cb;
            using (var pen = new Pen(sepBr, 1f)) e.Graphics.DrawLine(pen, 16, 46, Width - 16, 46);
        }
        // Dark rounded input box frame
        using (var inpPath = NeonGlassPainter.RoundRect(new RectangleF(18f, 94f, Width - 36f, 36f), 9f)) {
            using (var br = new SolidBrush(Color.FromArgb(0x14, 0x1D, 0x2E))) e.Graphics.FillPath(br, inpPath);
            using (var pen = new Pen(Color.FromArgb(145, 0x38, 0x52, 0x7A), 1.1f)) e.Graphics.DrawPath(pen, inpPath);
        }
    }
}

sealed class LiveCaptions : Form {
    readonly Label original = new Label(), translation = new Label(), status = new Label();
    readonly Label sourceName = new Label(), targetName = new Label();
    readonly Queue<string> sourceLines = new Queue<string>(), targetLines = new Queue<string>();
    string sourcePending = "", targetPending = "", pairedSource = "", pairedTarget = "";
    readonly StringBuilder transcript = new StringBuilder();
    Form history;
    RichTextBox historyText;
    RectangleF sourceCardRect, targetCardRect;
    static readonly Regex sentenceEnd = new Regex(@"[。！？!?…]+[”’""')»]*|(?<!\d)\.(?=\s|$)[”’""')»]*");
    int fontSize=14;
    bool showSource=true;
    Process worker;
    volatile bool stopped;
    Point drag;
    static LiveCaptions current;
    static readonly string settingsFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "GeminiFloatingBall", "captions-key.dat");
    public static void RunStandalone(bool configure) {
        bool first;
        using(var instance = new Mutex(true, "Local\\GeminiFloatingBallLiveCaptions", out first)) {
            if(!first) {
                MessageBox.Show(I18n.T("实时双语字幕已经打开。", "Live Bilingual Captions are already open."), "Gemini");
                return;
            }
            Application.EnableVisualStyles();
            Open(configure);
            if(current!=null&&!current.IsDisposed)Application.Run(current);
        }
    }
    public static void CloseCurrent(){if(current!=null&&!current.IsDisposed)current.Close();}
    public static void Open() { Open(false); }
    static NeonSettingsDialog CreateSettingsDialog(bool configure, string savedKey, string savedTarget, Action<string, string, bool> onConfirm, Action onClear) {
        var prompt = new NeonSettingsDialog { Text = I18n.T("Gemini 字幕设置", "Gemini Settings") };
        var titleLbl = new Label {
            Text = I18n.T("Gemini 字幕密钥与语言", "Gemini API Key & Language"),
            UseMnemonic = false,
            Left = 44, Top = 14, Width = prompt.Width - 70, Height = 22,
            BackColor = Color.Transparent, ForeColor = NeonGlassPainter.TextPrimary,
            Font = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold)
        };
        var closeBtn = new NeonCapsuleButton("×", "", false, true) {
            Left = prompt.Width - 44, Top = 11, Width = 28, Height = 26,
            Font = new Font("Microsoft YaHei UI", 11f)
        };
        closeBtn.Click += (s, e) => prompt.Close();

        var label = new Label {
            Text = savedKey == null
                ? I18n.T("输入免费项目的 Gemini API Key。开启后会采集电脑声音。", "Enter a Gemini API Key. Captures system audio when Live Captions start.")
                : I18n.T("已保存密钥。留空使用原密钥，输入新密钥可更换。", "Saved key found. Leave blank to keep it, or enter a new key."),
            UseMnemonic = false,
            Left = 20, Top = 54, Width = prompt.Width - 40, Height = 34,
            BackColor = Color.Transparent, ForeColor = NeonGlassPainter.TextSecondary,
            Font = new Font("Microsoft YaHei UI", 9f)
        };
        var key = new TextBox {
            Left = 28, Top = 102, Width = prompt.Width - 56, Height = 22,
            BorderStyle = BorderStyle.None,
            BackColor = Color.FromArgb(0x14, 0x1D, 0x2E),
            ForeColor = NeonGlassPainter.TextPrimary,
            Font = new Font("Segoe UI", 10.5f),
            UseSystemPasswordChar = true
        };
        var remember = new CheckBox {
            Left = 20, Top = 140, Width = prompt.Width - 40, Height = 24,
            Text = I18n.T("记住密钥（仅当前 Windows 用户）", "Remember key (encrypted for current Windows user)"),
            Checked = savedKey != null,
            BackColor = Color.Transparent,
            ForeColor = NeonGlassPainter.TextSecondary,
            Font = new Font("Microsoft YaHei UI", 9f)
        };
        if (configure) { remember.Checked = true; remember.Enabled = false; }

        string selectedLang = savedTarget == "en" ? "en" : "zh";
        int langW = I18n.IsEnglish ? 96 : 86;
        int actW = I18n.IsEnglish ? 96 : 88;
        var langZh = new NeonCapsuleButton(I18n.T("译为中文", "To Chinese"), "", selectedLang == "zh", false) { Left = 20, Top = 190, Width = langW, Height = 32 };
        var langEn = new NeonCapsuleButton(I18n.T("译为英文", "To English"), "", selectedLang == "en", false) { Left = 20 + langW + 6, Top = 190, Width = langW, Height = 32 };
        langZh.Click += (s, e) => { selectedLang = "zh"; langZh.Highlighted = true; langEn.Highlighted = false; langZh.Invalidate(); langEn.Invalidate(); };
        langEn.Click += (s, e) => { selectedLang = "en"; langZh.Highlighted = false; langEn.Highlighted = true; langZh.Invalidate(); langEn.Invalidate(); };

        int goLeft = prompt.Width - actW - 18;
        int clearLeft = goLeft - actW - 8;
        var clear = new NeonCapsuleButton(I18n.T("清除密钥", "Clear Key"), "", false, true) { Left = clearLeft, Top = 190, Width = actW, Height = 32, Enabled = savedKey != null || File.Exists(settingsFile) };
        var go = new NeonCapsuleButton(configure ? I18n.T("保存设置", "Save") : I18n.T("开始字幕", "Start"), "", true, false) { Left = goLeft, Top = 190, Width = actW, Height = 32 };

        clear.Click += (s, e) => { if (onClear != null) onClear(); };
        go.Click += (s, e) => {
            string value = string.IsNullOrWhiteSpace(key.Text) ? savedKey : key.Text.Trim();
            if (string.IsNullOrWhiteSpace(value)) { MessageBox.Show(prompt, I18n.T("请输入 API Key。", "Please enter an API Key."), "Gemini"); return; }
            if (onConfirm != null) onConfirm(value, selectedLang, remember.Checked);
            key.Clear();
        };
        key.KeyDown += (s, e) => {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; go.Focus(); string value = string.IsNullOrWhiteSpace(key.Text) ? savedKey : key.Text.Trim(); if (!string.IsNullOrWhiteSpace(value) && onConfirm != null) { onConfirm(value, selectedLang, remember.Checked); key.Clear(); } }
            else if (e.KeyCode == Keys.Escape) { prompt.Close(); }
        };

        prompt.Controls.AddRange(new Control[] { titleLbl, closeBtn, label, key, remember, langZh, langEn, clear, go });
        return prompt;
    }

    public static void Open(bool configure) {
        if(current!=null&&!current.IsDisposed){current.Activate();return;}
        string savedKey = null, savedTarget = I18n.DefaultCaptionTargetLang();
        try {
            if(File.Exists(settingsFile)) {
                var raw=System.Security.Cryptography.ProtectedData.Unprotect(File.ReadAllBytes(settingsFile),null,
                    System.Security.Cryptography.DataProtectionScope.CurrentUser);
                try {
                    var fields=Encoding.UTF8.GetString(raw).Split(new[]{'\n'},2);
                    if(fields.Length==2&&(fields[0]=="zh"||fields[0]=="en")) {
                        savedTarget=fields[0];savedKey=fields[1];
                    }
                } finally { Array.Clear(raw,0,raw.Length); }
            }
        } catch (Exception) {
            MessageBox.Show(I18n.T("读取已保存的字幕密钥失败，请重新输入。", "Failed to read the saved API key. Please re-enter it."), "Gemini");
        }
        if(!configure&&!string.IsNullOrWhiteSpace(savedKey)) { Start(savedKey,savedTarget); return; }
        NeonSettingsDialog prompt = null;
        prompt = CreateSettingsDialog(configure, savedKey, savedTarget,
            (value, language, shouldRemember) => {
                try {
                    if(shouldRemember) SaveSettings(value,language);
                    else if(savedKey!=null && File.Exists(settingsFile)) File.Delete(settingsFile);
                } catch(Exception) {
                    MessageBox.Show(prompt, I18n.T("未能更新本机密钥设置，请检查存储权限。", "Failed to update key settings. Check write permissions."), "Gemini");
                    return;
                }
                prompt.DialogResult=DialogResult.OK;
                prompt.Close();
                if(!configure)Start(value,language);
            },
            () => {
                if(MessageBox.Show(prompt, I18n.T("清除这台电脑保存的字幕密钥？", "Remove the saved API key from this computer?"), "Gemini", MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
                try{File.Delete(settingsFile);prompt.Close();}
                catch(Exception){MessageBox.Show(prompt, I18n.T("清除失败，请检查存储权限。", "Failed to remove key. Check file permissions."), "Gemini");}
            });
        using (prompt) {
            prompt.ShowDialog();
        }
    }
    static void SaveSettings(string key,string language) {
        Directory.CreateDirectory(Path.GetDirectoryName(settingsFile));
        byte[] raw=Encoding.UTF8.GetBytes(language+"\n"+key);
        try {
            byte[] encrypted=System.Security.Cryptography.ProtectedData.Protect(raw,null,
                System.Security.Cryptography.DataProtectionScope.CurrentUser);
            string temp=settingsFile+"."+Guid.NewGuid().ToString("N")+".tmp";
            try {
                File.WriteAllBytes(temp,encrypted);
                if(File.Exists(settingsFile))File.Replace(temp,settingsFile,null);
                else File.Move(temp,settingsFile);
            } finally { if(File.Exists(temp))File.Delete(temp); }
        } finally { Array.Clear(raw,0,raw.Length); }
    }
    static void Start(string key,string target) {
        var view = new LiveCaptions();
        current=view;
        view.Show();
        view.Connect(key,target);
    }
    public static int RenderUiPreview(string outPath) {
        Application.EnableVisualStyles();
        using (var cap = new LiveCaptions())
        using (var dlg = CreateSettingsDialog(true, "preview-saved", I18n.DefaultCaptionTargetLang(), null, null)) {
            cap.status.Text = I18n.T("正在监听电脑声音", "Listening to system audio");
            cap.original.Text = I18n.T(
                "Welcome to the Gemini live bilingual caption experience.",
                "本次更新增加了实时语音转写与双语对照浮窗功能。");
            cap.translation.Text = I18n.T(
                "欢迎体验 Gemini 实时双语字幕与霓虹玻璃界面。",
                "This update adds live speech transcription and bilingual captions.");
            cap.LayoutCaptions();

            using (var bmpCap = NeonGlassPainter.CaptureFormOffscreen(cap))
            using (var bmpDlg = NeonGlassPainter.CaptureFormOffscreen(dlg)) {
                int outW = Math.Max(bmpCap.Width, bmpDlg.Width) + 56;
                int outH = bmpCap.Height + bmpDlg.Height + 76;
                using (var canvas = new Bitmap(outW, outH))
                using (var g = Graphics.FromImage(canvas)) {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (var bg = new LinearGradientBrush(new Point(0, 0), new Point(outW, outH), Color.FromArgb(0x09, 0x0D, 0x18), Color.FromArgb(0x11, 0x1A, 0x2E))) {
                        g.FillRectangle(bg, 0, 0, outW, outH);
                    }
                    int cx1 = (outW - bmpCap.Width) / 2, cy1 = 24;
                    using (var clip1 = NeonGlassPainter.RoundRect(new RectangleF(cx1, cy1, bmpCap.Width, bmpCap.Height), 16f)) {
                        g.SetClip(clip1); g.DrawImageUnscaled(bmpCap, cx1, cy1); g.ResetClip();
                    }
                    int cx2 = (outW - bmpDlg.Width) / 2, cy2 = bmpCap.Height + 52;
                    using (var clip2 = NeonGlassPainter.RoundRect(new RectangleF(cx2, cy2, bmpDlg.Width, bmpDlg.Height), 16f)) {
                        g.SetClip(clip2); g.DrawImageUnscaled(bmpDlg, cx2, cy2); g.ResetClip();
                    }
                    canvas.Save(outPath, System.Drawing.Imaging.ImageFormat.Png);
                }
            }
        }
        return 0;
    }
    LiveCaptions() {
        Text=I18n.T("Gemini 实时双语字幕", "Gemini Live Captions");
        TopMost=true; ShowInTaskbar=false; FormBorderStyle=FormBorderStyle.None;
        DoubleBuffered=true;
        BackColor=NeonGlassPainter.BgTop; ForeColor=NeonGlassPainter.TextPrimary;
        ClientSize=new Size(I18n.IsEnglish ? 784 : 740, 168);
        Opacity=0.96;
        var area=Screen.FromPoint(Cursor.Position).WorkingArea;
        Width=Math.Min(Width,area.Width-24);
        Location=new Point(area.Left+(area.Width-Width)/2,area.Bottom-Height-32);
        int closeW = I18n.IsEnglish ? 72 : 68;
        int sizeW = I18n.IsEnglish ? 102 : 96;
        int toggleW = I18n.IsEnglish ? 116 : 92;
        int expandW = I18n.IsEnglish ? 88 : 92;
        int closeLeft = Width - closeW - 16;
        int sizeLeft = closeLeft - sizeW - 8;
        int toggleLeft = sizeLeft - toggleW - 8;
        int expandLeft = toggleLeft - expandW - 8;
        status.SetBounds(46, 11, Math.Max(140, expandLeft - 56), 24);
        status.UseMnemonic = false;
        status.Text=I18n.T("正在连接 Gemini…", "Connecting to Gemini..."); status.ForeColor=NeonGlassPainter.TextPrimary;
        status.BackColor=Color.Transparent;
        status.Font=new Font("Microsoft YaHei UI",10f);
        var expand=new NeonCapsuleButton(I18n.T("展开字幕", "History"),"expand",true,false){Top=9,Left=expandLeft,Width=expandW,Height=28};
        expand.Click+=(s,e)=>ShowHistory();
        var toggle=new NeonCapsuleButton(I18n.T("隐藏原文", "Hide Source"),"eye",false,false){Top=9,Left=toggleLeft,Width=toggleW,Height=28};
        toggle.Click+=(s,e)=>{showSource=!showSource;toggle.Text=showSource?I18n.T("隐藏原文","Hide Source"):I18n.T("显示原文","Show Source");toggle.Invalidate();LayoutCaptions();};
        var size=new NeonCapsuleButton(I18n.T("Aa 字号 中", "Aa Size M"),"font",false,false){Top=9,Left=sizeLeft,Width=sizeW,Height=28};
        size.Click+=(s,e)=>{
            fontSize=fontSize==14?17:fontSize==17?11:14;
            size.Text=fontSize==17?I18n.T("Aa 字号 大","Aa Size L"):fontSize==11?I18n.T("Aa 字号 小","Aa Size S"):I18n.T("Aa 字号 中","Aa Size M");
            size.Invalidate();
            SetFonts();
            LayoutCaptions();
        };
        var close=new NeonCapsuleButton(I18n.T("停止", "Stop"),"stop",false,true){Top=9,Left=closeLeft,Width=closeW,Height=28};
        close.Click+=(s,e)=>Close();
        sourceName.Text=I18n.T("原文", "Src");targetName.Text=I18n.T("译文", "Trn");
        sourceName.ForeColor=Color.FromArgb(0xC8,0xD8,0xEC);
        targetName.ForeColor=Color.FromArgb(0xC8,0xD8,0xEC);
        sourceName.BackColor=targetName.BackColor=NeonGlassPainter.CardBg;
        original.BackColor=translation.BackColor=NeonGlassPainter.CardBg;
        sourceName.Font=targetName.Font=new Font("Microsoft YaHei UI",9.5f);
        original.ForeColor=Color.FromArgb(0xD8,0xE3,0xF0);
        translation.ForeColor=Color.FromArgb(0xF8,0xFA,0xFC);
        original.UseMnemonic=translation.UseMnemonic=false;
        original.AutoEllipsis=translation.AutoEllipsis=true;
        SetFonts();
        Controls.AddRange(new Control[]{status,expand,toggle,size,close,sourceName,targetName,original,translation});
        foreach(Control control in new Control[]{this,status,sourceName,targetName,original,translation}) {
            control.MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Left)drag=Point.Subtract(Cursor.Position,new Size(Location));};
            control.MouseMove+=(s,e)=>{if(e.Button==MouseButtons.Left)Location=Point.Subtract(Cursor.Position,new Size(drag));};
        }
        FormClosed+=(s,e)=>{Stop();if(history!=null&&!history.IsDisposed)history.Close();};
        LayoutCaptions();
    }
    void UpdateRoundRegion() {
        using (var path = NeonGlassPainter.RoundRect(new RectangleF(0, 0, Width, Height), 16f)) {
            var old = Region;
            Region = new Region(path);
            if (old != null) old.Dispose();
        }
    }
    protected override void OnResize(EventArgs e) {
        base.OnResize(e);
        UpdateRoundRegion();
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e) {
        NeonGlassPainter.PaintGlassSurface(e.Graphics, Width, Height, 16f);
        NeonGlassPainter.DrawMiniStar(e.Graphics, new RectangleF(18f, 13f, 20f, 20f));
        using (var sepBr = new LinearGradientBrush(new PointF(16, 46), new PointF(Width - 16, 46),
            Color.FromArgb(0, 0x94, 0xA3, 0xB8), Color.FromArgb(0, 0x94, 0xA3, 0xB8))) {
            var cb = new ColorBlend(4);
            cb.Colors = new[] { Color.FromArgb(0, 0x94, 0xA3, 0xB8), Color.FromArgb(65, 0x94, 0xA3, 0xB8), Color.FromArgb(65, 0x94, 0xA3, 0xB8), Color.FromArgb(0, 0x94, 0xA3, 0xB8) };
            cb.Positions = new[] { 0f, 0.18f, 0.82f, 1f };
            sepBr.InterpolationColors = cb;
            using (var pen = new Pen(sepBr, 1f)) e.Graphics.DrawLine(pen, 16, 46, Width - 16, 46);
        }
        if (showSource && sourceCardRect.Height > 4) {
            NeonGlassPainter.DrawRowCard(e.Graphics, sourceCardRect, NeonGlassPainter.AccentBlue);
        }
        if (targetCardRect.Height > 4) {
            NeonGlassPainter.DrawRowCard(e.Graphics, targetCardRect, NeonGlassPainter.AccentGreen);
        }
    }
    void ShowHistory(){
        if(history!=null&&!history.IsDisposed){history.Activate();return;}
        history=new Form{Text=I18n.T("Gemini 字幕记录", "Gemini Caption History"),ClientSize=new Size(660,460),StartPosition=FormStartPosition.CenterScreen,
            BackColor=NeonGlassPainter.BgTop,ForeColor=NeonGlassPainter.TextPrimary,ShowInTaskbar=false};
        var accentTop=new Panel{Dock=DockStyle.Top,Height=2};
        accentTop.Paint+=(s,pe)=>{using(var br=NeonGlassPainter.CreateRainbowBrush(new RectangleF(0,0,accentTop.Width,2),235))pe.Graphics.FillRectangle(br,0,0,accentTop.Width,2);};
        historyText=new RichTextBox{Dock=DockStyle.Fill,ReadOnly=true,BackColor=NeonGlassPainter.BgTop,ForeColor=NeonGlassPainter.TextPrimary,
            Font=new Font("Microsoft YaHei UI",11.5f),BorderStyle=BorderStyle.None,DetectUrls=false,Text=transcript.ToString()};
        var pad=new Panel{Dock=DockStyle.Fill,Padding=new Padding(14),BackColor=NeonGlassPainter.BgTop};
        pad.Controls.Add(historyText);
        history.Controls.Add(pad);
        history.Controls.Add(accentTop);
        history.Show(this);
        historyText.SelectionStart=historyText.TextLength;
        historyText.ScrollToCaret();
    }
    void Remember(string source,string target){
        string pair=source+Environment.NewLine+target+Environment.NewLine+Environment.NewLine;
        transcript.Append(pair);
        if(historyText!=null&&!historyText.IsDisposed){
            int selection=historyText.SelectionStart,length=historyText.SelectionLength;
            bool following=selection==historyText.TextLength;
            historyText.AppendText(pair);
            if(following)historyText.ScrollToCaret();
            else historyText.Select(selection,length);
        }
    }
    Font sourceFont, targetFont;
    void SetFonts(){
        var oldSource=sourceFont;var oldTarget=targetFont;
        sourceFont=new Font("Microsoft YaHei UI",fontSize-2);
        targetFont=new Font("Microsoft YaHei UI",fontSize,FontStyle.Bold);
        original.Font=sourceFont;translation.Font=targetFont;
        if(oldSource!=null)oldSource.Dispose();
        if(oldTarget!=null)oldTarget.Dispose();
    }
    void LayoutCaptions(){
        original.Visible=sourceName.Visible=showSource;
        int cardLeft=16, cardWidth=Width-32;
        int textWidth=cardWidth-76, y=56;
        if(showSource){
            int cardH=PlaceLineCard(sourceName,original,cardLeft,y,cardWidth,textWidth);
            sourceCardRect=new RectangleF(cardLeft,y,cardWidth,cardH);
            y+=cardH+8;
        }else{
            sourceCardRect=RectangleF.Empty;
        }
        int targetH=PlaceLineCard(targetName,translation,cardLeft,y,cardWidth,textWidth);
        targetCardRect=new RectangleF(cardLeft,y,cardWidth,targetH);
        int bottom=y+targetH+16;
        var area=Screen.FromPoint(new Point(Left+Width/2,Top+Height/2)).WorkingArea;
        int wanted=Math.Min(bottom,area.Height);
        if(wanted!=Height){int oldBottom=Bottom;Height=wanted;Top=Math.Max(area.Top,Math.Min(oldBottom-wanted,area.Bottom-wanted));}
        UpdateRoundRegion();
        Invalidate();
    }
    static int PlaceLineCard(Label name,Label line,int cardLeft,int y,int cardWidth,int textWidth){
        int textH=TextRenderer.MeasureText(line.Text.Length==0?"Ag":line.Text,line.Font,
            new Size(textWidth,1000),TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix).Height+4;
        textH=Math.Min(textH,Math.Max(26,line.Font.Height*3+4));
        int cardH=Math.Max(36,textH+14);
        name.SetBounds(cardLeft+20,y+(cardH-20)/2,40,20);
        line.SetBounds(cardLeft+64,y+(cardH-textH)/2,textWidth,textH);
        return cardH;
    }
    static string ResolveNodeExe() {
        string[] candidates = new[] {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "nodejs", "node.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "nodejs", "node.exe")
        };
        foreach (string p in candidates) {
            if (!string.IsNullOrEmpty(p) && File.Exists(p)) return p;
        }
        return "node";
    }
    void Connect(string key,string target) {
        try {
            string directory=AppDomain.CurrentDomain.BaseDirectory;
            if(!File.Exists(Path.Combine(directory,"实时字幕.cjs")))
                directory=Path.Combine(directory,"划词翻译体验版");
            if(!File.Exists(Path.Combine(directory,"实时字幕.cjs")))
                throw new FileNotFoundException();
            var info=new ProcessStartInfo(ResolveNodeExe(),"实时字幕.cjs"){
                WorkingDirectory=directory,UseShellExecute=false,CreateNoWindow=true,
                RedirectStandardInput=true,RedirectStandardOutput=true,StandardOutputEncoding=Encoding.UTF8
            };
            worker=Process.Start(info);
            {
                byte[] config=Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(new{key=key,target=target})+"\n");
                worker.StandardInput.BaseStream.Write(config,0,config.Length);
                worker.StandardInput.BaseStream.Flush();
            }
            worker.OutputDataReceived+=(s,e)=>{
                if(stopped||IsDisposed)return;
                try{BeginInvoke((Action)(()=>Receive(e.Data)));}catch(InvalidOperationException){}
            };
            worker.BeginOutputReadLine();
        } catch { status.Text=I18n.T("字幕服务启动失败", "Failed to start caption service"); Stop(); }
    }
    void Receive(string line) {
        if(stopped)return;
        if(line==null){status.Text=I18n.T("字幕已断开，请停止后重新开启", "Captions disconnected. Click Stop and restart.");Stop();return;}
        var eventData=new JavaScriptSerializer().Deserialize<CaptionEvent>(line);
        if(eventData.kind=="ready"){
            status.Text=eventData.text;
            new Thread(ReadAudio){IsBackground=true}.Start();
        } else if(eventData.kind=="source"||eventData.kind=="target") AddCaption(eventData);
        else if(eventData.kind=="error"){status.Text=eventData.text;Stop();}
        else status.Text=eventData.text;
    }
    void AddCaption(CaptionEvent part){
        if(part.kind=="source")Collect(ref sourcePending,sourceLines,part.text,part.finished);
        else Collect(ref targetPending,targetLines,part.text,part.finished);
        while(sourceLines.Count>0&&targetLines.Count>0){
            pairedSource=sourceLines.Dequeue();
            pairedTarget=targetLines.Dequeue();
            Remember(pairedSource,pairedTarget);
        }
        string nextSource=sourceLines.Count>0?sourceLines.Peek():sourcePending.Trim();
        string nextTarget=targetLines.Count>0?targetLines.Peek():targetPending.Trim();
        if(nextSource.Length>0&&(nextTarget.Length>0||pairedSource.Length==0)){
            original.Text=nextSource;
            translation.Text=nextTarget.Length==0?"…":nextTarget;
        }else{
            original.Text=pairedSource;
            translation.Text=pairedTarget;
        }
        LayoutCaptions();
    }
    static void Collect(ref string pending,Queue<string> lines,string tail,bool finished){
        pending+=tail;
        var match=sentenceEnd.Match(pending);
        while(match.Success){
            int end=match.Index+match.Length;
            lines.Enqueue(pending.Substring(0,end).Trim());
            pending=pending.Substring(end);
            match=sentenceEnd.Match(pending);
        }
        if(finished&&!string.IsNullOrWhiteSpace(pending)){lines.Enqueue(pending.Trim());pending="";}
        if(lines.Count>8)lines.Dequeue();
        if(pending.Length>6000)pending="";
    }
    void ReadAudio(){
        try{
            Stream pipe=worker.StandardInput.BaseStream;
            Loopback.Run(()=>stopped,audio=>{
                byte[] packet=Encoding.ASCII.GetBytes("{\"audio\":\""+Convert.ToBase64String(audio)+"\"}\n");
                pipe.Write(packet,0,packet.Length);pipe.Flush();
            });
        }catch{
            if(!stopped)try{BeginInvoke((Action)(()=>{status.Text=I18n.T("无法读取电脑声音或连接已断开", "Cannot capture audio or connection lost");Stop();}));}catch(InvalidOperationException){}
        }
    }
    void Stop(){
        stopped=true;
        if(worker!=null)try{worker.StandardInput.Close();}catch{}
    }
    sealed class CaptionEvent{public string kind{get;set;}public string text{get;set;}public bool finished{get;set;}}
}

static class Loopback {
    [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerator {}
    [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IEnum {
        void Unused();
        void GetDefaultAudioEndpoint(int flow,int role,out IDevice device);
    }
    [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDevice {
        void Activate(ref Guid iid,int context,IntPtr paramsPtr,[MarshalAs(UnmanagedType.IUnknown)]out object obj);
    }
    [ComImport,Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudio {
        void Initialize(int mode,int flags,long duration,long period,IntPtr format,IntPtr session);
        void GetBufferSize(out uint size);
        void GetStreamLatency(out long latency);
        void GetCurrentPadding(out uint size);
        void IsFormatSupported(int mode,IntPtr format,out IntPtr closest);
        void GetMixFormat(out IntPtr format);
        void GetDevicePeriod(out long normal,out long minimum);
        void Start();
        void Stop();
        void Reset();
        void SetEventHandle(IntPtr handle);
        void GetService(ref Guid iid,[MarshalAs(UnmanagedType.IUnknown)]out object service);
    }
    [ComImport,Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ICapture {
        void GetBuffer(out IntPtr data,out uint frames,out int flags,out ulong position,out ulong timestamp);
        void ReleaseBuffer(uint frames);
        void GetNextPacketSize(out uint frames);
    }
    static void Release(object o){if(o!=null)Marshal.ReleaseComObject(o);}
    public static void Run(Func<bool> stopping,Action<byte[]> send) {
        IEnum enumerator=null; IDevice device=null; IAudio client=null; ICapture capture=null;
        IntPtr format=IntPtr.Zero;bool running=false;
        try {
            enumerator=(IEnum)new Enumerator();
            enumerator.GetDefaultAudioEndpoint(0,1,out device);
            Guid audio=typeof(IAudio).GUID;
            object instance;
            device.Activate(ref audio,23,IntPtr.Zero,out instance);
            client=(IAudio)instance;
            client.GetMixFormat(out format);
            int tag=Marshal.ReadInt16(format),channels=Marshal.ReadInt16(format,2),rate=Marshal.ReadInt32(format,4);
            int align=Marshal.ReadInt16(format,12),bits=Marshal.ReadInt16(format,14);
            if(tag==65534||tag==-2)tag=Marshal.ReadInt32(format,24);
            bool ieee=tag==3&&bits==32;
            if(!ieee&&(tag!=1||(bits!=16&&bits!=24&&bits!=32)))throw new NotSupportedException();
            client.Initialize(0,0x20000,1000000,0,format,IntPtr.Zero);
            Guid stream=typeof(ICapture).GUID;
            client.GetService(ref stream,out instance);capture=(ICapture)instance;
            client.Start();running=true;
            byte[] output=new byte[3200];
            int count=0,phase=0,points=0;
            double sum=0;
            while(!stopping()){
                uint frames;
                capture.GetNextPacketSize(out frames);
                if(frames==0){Thread.Sleep(15);continue;}
                IntPtr buffer; int flags; ulong pos,time;
                capture.GetBuffer(out buffer,out frames,out flags,out pos,out time);
                byte[] block=new byte[checked((int)frames*align)];
                try{if((flags&2)==0)Marshal.Copy(buffer,block,0,block.Length);}
                finally{capture.ReleaseBuffer(frames);}
                for(int i=0;i<block.Length&&!stopping();i+=align){
                    double average=0;
                    for(int c=0;c<channels;c++){
                        int at=i+c*bits/8;
                        if(ieee)average+=BitConverter.ToSingle(block,at);
                        else if(bits==16)average+=BitConverter.ToInt16(block,at)/32768.0;
                        else if(bits==24)average+=((block[at]|block[at+1]<<8|(sbyte)block[at+2]<<16)/8388608.0);
                        else average+=BitConverter.ToInt32(block,at)/2147483648.0;
                    }
                    sum+=average/channels;points++;phase+=16000;
                    if(phase>=rate){
                        phase-=rate;
                        short sample=(short)(Math.Max(-1,Math.Min(1,sum/points))*32767);
                        sum=0;points=0;output[count++]=(byte)sample;output[count++]=(byte)(sample>>8);
                        if(count==output.Length){send(output);count=0;}
                    }
                }
            }
        } finally {
            if(running)try{client.Stop();}catch{}
            if(format!=IntPtr.Zero)Marshal.FreeCoTaskMem(format);
            Release(capture);Release(client);Release(device);Release(enumerator);
        }
    }
}
