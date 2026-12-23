using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

internal static class VoiceWin32
{
    public const int CALLBACK_FUNCTION = 0x00030000;
    public const int WAVE_MAPPER = -1;
    public const int WAVE_FORMAT_PCM = 1;
    public const int WIM_DATA = 0x3C0;
    public const int WHDR_DONE = 0x00000001;
    public const uint PW_RENDERFULLCONTENT = 0x00000002;

    [StructLayout(LayoutKind.Sequential)]
    public struct WAVEFORMATEX
    {
        public ushort wFormatTag;
        public ushort nChannels;
        public uint nSamplesPerSec;
        public uint nAvgBytesPerSec;
        public ushort nBlockAlign;
        public ushort wBitsPerSample;
        public ushort cbSize;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct WAVEHDR
    {
        public IntPtr lpData;
        public uint dwBufferLength;
        public uint dwBytesRecorded;
        public IntPtr dwUser;
        public uint dwFlags;
        public uint dwLoops;
        public IntPtr lpNext;
        public IntPtr reserved;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    public delegate void WaveInProc(IntPtr hwi, uint uMsg, IntPtr dwInstance, IntPtr dwParam1, IntPtr dwParam2);
    public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("winmm.dll")]
    public static extern uint waveInGetNumDevs();

    [DllImport("winmm.dll")]
    public static extern uint waveOutGetNumDevs();

    [DllImport("winmm.dll")]
    public static extern int waveInOpen(out IntPtr phwi, int uDeviceID, ref WAVEFORMATEX pwfx, WaveInProc dwCallback, IntPtr dwInstance, int fdwOpen);

    [DllImport("winmm.dll")]
    public static extern int waveInPrepareHeader(IntPtr hwi, IntPtr pwh, int cbwh);

    [DllImport("winmm.dll")]
    public static extern int waveInUnprepareHeader(IntPtr hwi, IntPtr pwh, int cbwh);

    [DllImport("winmm.dll")]
    public static extern int waveInAddBuffer(IntPtr hwi, IntPtr pwh, int cbwh);

    [DllImport("winmm.dll")]
    public static extern int waveInStart(IntPtr hwi);

    [DllImport("winmm.dll")]
    public static extern int waveInStop(IntPtr hwi);

    [DllImport("winmm.dll")]
    public static extern int waveInReset(IntPtr hwi);

    [DllImport("winmm.dll")]
    public static extern int waveInClose(IntPtr hwi);

    [DllImport("winmm.dll")]
    public static extern int waveOutOpen(out IntPtr phwo, int uDeviceID, ref WAVEFORMATEX pwfx, IntPtr dwCallback, IntPtr dwInstance, int fdwOpen);

    [DllImport("winmm.dll")]
    public static extern int waveOutPrepareHeader(IntPtr hwo, IntPtr pwh, int cbwh);

    [DllImport("winmm.dll")]
    public static extern int waveOutUnprepareHeader(IntPtr hwo, IntPtr pwh, int cbwh);

    [DllImport("winmm.dll")]
    public static extern int waveOutWrite(IntPtr hwo, IntPtr pwh, int cbwh);

    [DllImport("winmm.dll")]
    public static extern int waveOutReset(IntPtr hwo);

    [DllImport("winmm.dll")]
    public static extern int waveOutClose(IntPtr hwo);

    [DllImport("user32.dll")]
    public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll")]
    public static extern bool IsWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int GetWindowTextLength(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll")]
    public static extern bool PrintWindow(IntPtr hwnd, IntPtr hdcBlt, uint nFlags);
}

internal enum ShareSourceKind
{
    None = 0,
    FullScreen = 1,
    Window = 2
}

internal sealed class ShareSourceOption
{
    public ShareSourceKind Kind { get; set; }
    public IntPtr Hwnd { get; set; }
    public string Title { get; set; }
    public string SubTitle { get; set; }
}

internal sealed class VoiceTranscriptEntry
{
    public string Time { get; set; }
    public string Role { get; set; }
    public string Text { get; set; }
}

internal sealed class VoiceIconButton : Control
{
    public string Kind { get; set; }
    public bool ActiveState { get; set; }
    public bool DangerState { get; set; }
    private bool _hover;

    public VoiceIconButton(string kind, bool activeState, bool dangerState)
    {
        Kind = kind ?? "";
        ActiveState = activeState;
        DangerState = dangerState;
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
        BackColor = Color.Transparent;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new RectangleF(1f, 1f, Width - 2f, Height - 2f);
        float rad = Math.Min(9f, rect.Height / 2f);

        Color fill;
        Color border;
        Color fg;

        if (DangerState)
        {
            fill = _hover ? Color.FromArgb(175, 0x99, 0x1B, 0x1B) : Color.FromArgb(90, 0x45, 0x12, 0x1B);
            border = _hover ? Color.FromArgb(230, 0xFB, 0x71, 0x85) : Color.FromArgb(145, 0xF4, 0x3F, 0x5E);
            fg = _hover ? Color.White : Color.FromArgb(0xFB, 0x71, 0x85);
        }
        else if (ActiveState)
        {
            fill = _hover ? Color.FromArgb(175, 0x0E, 0x74, 0x90) : Color.FromArgb(120, 0x16, 0x4E, 0x63);
            border = _hover ? Color.FromArgb(245, 0x67, 0xE8, 0xF9) : Color.FromArgb(205, 0x38, 0xBD, 0xF8);
            fg = Color.FromArgb(0xE0, 0xF2, 0xFE);
        }
        else
        {
            fill = _hover ? Color.FromArgb(155, 0x26, 0x35, 0x4E) : Color.FromArgb(95, 0x18, 0x22, 0x34);
            border = _hover ? Color.FromArgb(185, 0x7D, 0xD3, 0xFC) : Color.FromArgb(95, 0x47, 0x55, 0x69);
            fg = _hover ? Color.White : Color.FromArgb(0xCB, 0xD5, 0xE1);
        }

        using (var path = NeonGlassPainter.RoundRect(rect, rad))
        {
            using (var br = new SolidBrush(fill)) g.FillPath(br, path);
            using (var pen = new Pen(border, 1.1f)) g.DrawPath(pen, path);
        }

        float cx = Width / 2f;
        float cy = Height / 2f;

        if (Kind == "mic")
        {
            using (var pen = new Pen(ActiveState ? Color.FromArgb(0x34, 0xD3, 0x99) : fg, 1.55f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                using (var cap = NeonGlassPainter.RoundRect(new RectangleF(cx - 2.6f, cy - 6.2f, 5.2f, 8.0f), 2.5f))
                {
                    g.DrawPath(pen, cap);
                }
                g.DrawArc(pen, cx - 5.2f, cy - 3.6f, 10.4f, 8.2f, 12f, 156f);
                g.DrawLine(pen, cx, cy + 4.7f, cx, cy + 7.2f);
                g.DrawLine(pen, cx - 2.8f, cy + 7.2f, cx + 2.8f, cy + 7.2f);
            }
        }
        else if (Kind == "mic_muted")
        {
            // 方形静音标志（静音态）
            using (var sq = NeonGlassPainter.RoundRect(new RectangleF(cx - 4.6f, cy - 4.6f, 9.2f, 9.2f), 2.0f))
            using (var br = new SolidBrush(Color.FromArgb(220, 0xFB, 0x71, 0x85)))
            using (var pen = new Pen(Color.FromArgb(255, 0xFD, 0xA4, 0xAF), 1.1f))
            {
                g.FillPath(br, sq);
                g.DrawPath(pen, sq);
            }
        }
        else if (Kind == "screen")
        {
            using (var pen = new Pen(ActiveState ? Color.FromArgb(0x38, 0xBD, 0xF8) : fg, 1.5f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                using (var scr = NeonGlassPainter.RoundRect(new RectangleF(cx - 6.5f, cy - 5.4f, 13.0f, 8.6f), 1.8f))
                {
                    g.DrawPath(pen, scr);
                }
                g.DrawLine(pen, cx, cy + 3.4f, cx, cy + 6.0f);
                g.DrawLine(pen, cx - 3.4f, cy + 6.2f, cx + 3.4f, cy + 6.2f);
            }
        }
        else if (Kind == "history")
        {
            using (var pen = new Pen(fg, 1.45f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                using (var box = NeonGlassPainter.RoundRect(new RectangleF(cx - 5.6f, cy - 6.0f, 11.2f, 12.0f), 2.0f))
                {
                    g.DrawPath(pen, box);
                }
                g.DrawLine(pen, cx - 3.0f, cy - 2.4f, cx + 3.0f, cy - 2.4f);
                g.DrawLine(pen, cx - 3.0f, cy + 0.6f, cx + 3.0f, cy + 0.6f);
                g.DrawLine(pen, cx - 3.0f, cy + 3.4f, cx + 1.2f, cy + 3.4f);
            }
        }
        else if (Kind == "stop")
        {
            using (var sq = NeonGlassPainter.RoundRect(new RectangleF(cx - 4.4f, cy - 4.4f, 8.8f, 8.8f), 2.0f))
            using (var br = new SolidBrush(Color.FromArgb(245, 0xF4, 0x3F, 0x5E)))
            {
                g.FillPath(br, sq);
            }
        }
    }
}

internal sealed class VoiceTranscriptForm : Form
{
    private readonly RichTextBox _rtb = new RichTextBox();
    private readonly Label _countLbl = new Label();
    private readonly List<VoiceTranscriptEntry> _entriesRef;
    private int _renderedCount = 0;
    private Point _drag;

    public VoiceTranscriptForm(List<VoiceTranscriptEntry> entries)
    {
        _entriesRef = entries;
        Text = "Gemini 实时语音记录";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        BackColor = NeonGlassPainter.BgTop;
        ForeColor = NeonGlassPainter.TextPrimary;
        Opacity = 0.95;
        ClientSize = new Size(560, 420);

        MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) _drag = Point.Subtract(Cursor.Position, new Size(Location)); };
        MouseMove += (s, e) => { if (e.Button == MouseButtons.Left) Location = Point.Subtract(Cursor.Position, new Size(_drag)); };

        var titleLbl = new Label
        {
            Text = "实时语音完整对话记录",
            Left = 42,
            Top = 13,
            Width = 220,
            Height = 22,
            BackColor = Color.Transparent,
            ForeColor = NeonGlassPainter.TextPrimary,
            Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Bold)
        };
        titleLbl.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) _drag = Point.Subtract(Cursor.Position, new Size(Location)); };
        titleLbl.MouseMove += (s, e) => { if (e.Button == MouseButtons.Left) Location = Point.Subtract(Cursor.Position, new Size(_drag)); };

        _countLbl.SetBounds(252, 15, 118, 18);
        _countLbl.BackColor = Color.Transparent;
        _countLbl.ForeColor = NeonGlassPainter.TextSecondary;
        _countLbl.Font = new Font("Microsoft YaHei UI", 8.5f);

        var copyAllBtn = new NeonCapsuleButton("复制全部", "", false, false) { Left = Width - 160, Top = 10, Width = 78, Height = 26 };
        copyAllBtn.Click += (s, e) =>
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(_rtb.Text))
                {
                    Clipboard.SetText(_rtb.Text);
                    _countLbl.Text = "已复制全部文本";
                }
            }
            catch { }
        };

        var closeBtn = new NeonCapsuleButton("收起", "", false, true) { Left = Width - 74, Top = 10, Width = 58, Height = 26 };
        closeBtn.Click += (s, e) => Hide();

        _rtb.SetBounds(20, 56, Width - 40, Height - 74);
        _rtb.ReadOnly = true;
        _rtb.BorderStyle = BorderStyle.None;
        _rtb.BackColor = NeonGlassPainter.CardBg;
        _rtb.ForeColor = NeonGlassPainter.TextPrimary;
        _rtb.Font = new Font("Microsoft YaHei UI", 10f);
        _rtb.DetectUrls = false;
        _rtb.WordWrap = true;
        _rtb.ScrollBars = RichTextBoxScrollBars.Vertical;

        Controls.AddRange(new Control[] { titleLbl, _countLbl, copyAllBtn, closeBtn, _rtb });
        UpdateRoundRegion();
        SyncEntries();
    }

    public void SyncEntries()
    {
        if (IsDisposed || _entriesRef == null) return;
        if (_renderedCount > _entriesRef.Count)
        {
            _rtb.Clear();
            _renderedCount = 0;
        }
        bool added = false;
        while (_renderedCount < _entriesRef.Count)
        {
            VoiceTranscriptEntry item = _entriesRef[_renderedCount++];
            AppendFormatted(item);
            added = true;
        }
        _countLbl.Text = "共 " + _entriesRef.Count + " 条记录";
        if (added)
        {
            _rtb.SelectionStart = _rtb.TextLength;
            _rtb.ScrollToCaret();
        }
    }

    private void AppendFormatted(VoiceTranscriptEntry item)
    {
        if (item == null || string.IsNullOrWhiteSpace(item.Text)) return;
        bool isUser = string.Equals(item.Role, "user", StringComparison.OrdinalIgnoreCase);

        _rtb.SelectionStart = _rtb.TextLength;
        _rtb.SelectionLength = 0;
        _rtb.SelectionColor = Color.FromArgb(0x74, 0x89, 0xA6);
        _rtb.SelectionFont = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Regular);
        _rtb.AppendText("[" + (item.Time ?? "--:--:--") + "] ");

        _rtb.SelectionColor = isUser ? NeonGlassPainter.AccentBlue : NeonGlassPainter.AccentGreen;
        _rtb.SelectionFont = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
        _rtb.AppendText(isUser ? "你：" : "Gemini：");

        _rtb.SelectionColor = isUser ? Color.FromArgb(0xE2, 0xE8, 0xF0) : Color.White;
        _rtb.SelectionFont = new Font("Microsoft YaHei UI", 10f, FontStyle.Regular);
        _rtb.AppendText(item.Text.Trim() + Environment.NewLine + Environment.NewLine);
    }

    public static Bitmap CapturePreviewBitmap(VoiceTranscriptForm form)
    {
        var bmp = NeonGlassPainter.CaptureFormOffscreen(form);
        using (var g = Graphics.FromImage(bmp))
        {
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            var bodyArea = new RectangleF(24f, 60f, form.Width - 48f, form.Height - 80f);
            using (var bgBr = new SolidBrush(NeonGlassPainter.CardBg)) g.FillRectangle(bgBr, bodyArea);
            float y = 62f;
            foreach (var entry in form._entriesRef)
            {
                bool isUser = string.Equals(entry.Role, "user", StringComparison.OrdinalIgnoreCase);
                string header = "[" + entry.Time + "] " + (isUser ? "你：" : "Gemini：");
                Color hCol = isUser ? NeonGlassPainter.AccentBlue : NeonGlassPainter.AccentGreen;
                using (var hf = new Font("Microsoft YaHei UI", 9.2f, FontStyle.Bold))
                using (var tf = new Font("Microsoft YaHei UI", 9.6f, FontStyle.Regular))
                {
                    TextRenderer.DrawText(g, header, hf, new Rectangle(24, (int)y, form.Width - 48, 20), hCol, TextFormatFlags.Left | TextFormatFlags.NoPrefix);
                    y += 20f;
                    int th = TextRenderer.MeasureText(entry.Text, tf, new Size(form.Width - 56, 400), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height + 4;
                    TextRenderer.DrawText(g, entry.Text, tf, new Rectangle(28, (int)y, form.Width - 56, th), isUser ? Color.FromArgb(0xE2, 0xE8, 0xF0) : Color.White, TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                    y += th + 10f;
                }
                if (y > form.Height - 36f) break;
            }
        }
        return bmp;
    }

    private void UpdateRoundRegion()
    {
        using (var path = NeonGlassPainter.RoundRect(new RectangleF(0, 0, Width, Height), 16f))
        {
            var old = Region;
            Region = new Region(path);
            if (old != null) old.Dispose();
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateRoundRegion();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        NeonGlassPainter.PaintGlassSurface(e.Graphics, Width, Height, 16f);
        NeonGlassPainter.DrawMiniStar(e.Graphics, new RectangleF(16f, 13f, 18f, 18f));
        using (var sepBr = new LinearGradientBrush(new PointF(16, 44), new PointF(Width - 16, 44),
            Color.FromArgb(0, 0x94, 0xA3, 0xB8), Color.FromArgb(0, 0x94, 0xA3, 0xB8)))
        {
            var cb = new ColorBlend(4);
            cb.Colors = new[] { Color.FromArgb(0, 0x94, 0xA3, 0xB8), Color.FromArgb(65, 0x94, 0xA3, 0xB8), Color.FromArgb(65, 0x94, 0xA3, 0xB8), Color.FromArgb(0, 0x94, 0xA3, 0xB8) };
            cb.Positions = new[] { 0f, 0.2f, 0.8f, 1f };
            sepBr.InterpolationColors = cb;
            using (var pen = new Pen(sepBr, 1f)) e.Graphics.DrawLine(pen, 16, 44, Width - 16, 44);
        }
        using (var box = NeonGlassPainter.RoundRect(new RectangleF(14f, 50f, Width - 28f, Height - 62f), 10f))
        {
            using (var br = new SolidBrush(NeonGlassPainter.CardBg)) e.Graphics.FillPath(br, box);
            using (var pen = new Pen(Color.FromArgb(135, 0x38, 0x52, 0x7A), 1f)) e.Graphics.DrawPath(pen, box);
        }
    }
}

internal sealed class ShareSourcePickerDialog : Form
{
    private readonly ListBox _listBox = new ListBox();
    private readonly List<ShareSourceOption> _options = new List<ShareSourceOption>();
    private readonly IntPtr _excludeHwnd;
    private Point _drag;

    public ShareSourceOption SelectedOption { get; private set; }

    public ShareSourcePickerDialog(ShareSourceOption current, IntPtr excludeHwnd, bool previewMode)
    {
        _excludeHwnd = excludeHwnd;
        Text = "选择共享画面 - Gemini 实时语音";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        BackColor = NeonGlassPainter.BgTop;
        ForeColor = NeonGlassPainter.TextPrimary;
        Opacity = 0.97;
        ClientSize = new Size(490, 396);
        UpdateRoundRegion();

        MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) _drag = Point.Subtract(Cursor.Position, new Size(Location)); };
        MouseMove += (s, e) => { if (e.Button == MouseButtons.Left) Location = Point.Subtract(Cursor.Position, new Size(_drag)); };

        var titleLbl = new Label
        {
            Text = "选择实时语音共享画面",
            Left = 44,
            Top = 13,
            Width = 360,
            Height = 22,
            BackColor = Color.Transparent,
            ForeColor = NeonGlassPainter.TextPrimary,
            Font = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold)
        };
        var closeBtn = new NeonCapsuleButton("×", "", false, true)
        {
            Left = Width - 42,
            Top = 10,
            Width = 28,
            Height = 26,
            Font = new Font("Microsoft YaHei UI", 11f)
        };
        closeBtn.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

        var hintLbl = new Label
        {
            Text = "共享后将按每秒 1 帧缩放至 1024px 以内传给 Duplex 1，通话中可随时切换",
            Left = 20,
            Top = 52,
            Width = Width - 40,
            Height = 20,
            BackColor = Color.Transparent,
            ForeColor = NeonGlassPainter.TextSecondary,
            Font = new Font("Microsoft YaHei UI", 8.6f)
        };

        _listBox.SetBounds(22, 82, Width - 44, 246);
        _listBox.BorderStyle = BorderStyle.None;
        _listBox.BackColor = NeonGlassPainter.CardBg;
        _listBox.ForeColor = NeonGlassPainter.TextPrimary;
        _listBox.DrawMode = DrawMode.OwnerDrawFixed;
        _listBox.ItemHeight = 36;
        _listBox.IntegralHeight = false;
        _listBox.Font = new Font("Microsoft YaHei UI", 9.5f);
        _listBox.DrawItem += DrawOptionItem;
        _listBox.DoubleClick += (s, e) => ConfirmSelection();

        var rightSpacer = new Panel { Left = Width - 38, Top = 82, Width = 18, Height = 246, BackColor = NeonGlassPainter.CardBg };

        var refreshBtn = new NeonCapsuleButton("刷新窗口", "", false, false) { Left = 20, Top = 346, Width = 98, Height = 32 };
        refreshBtn.Click += (s, e) => ReloadOptions(current);

        var cancelBtn = new NeonCapsuleButton("取消", "", false, true) { Left = Width - 222, Top = 346, Width = 86, Height = 32 };
        cancelBtn.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

        var okBtn = new NeonCapsuleButton(previewMode ? "开始语音对话" : "进入实时语音", "", true, false) { Left = Width - 128, Top = 346, Width = 108, Height = 32 };
        okBtn.Click += (s, e) => ConfirmSelection();

        Controls.AddRange(new Control[] { titleLbl, closeBtn, hintLbl, _listBox, rightSpacer, refreshBtn, cancelBtn, okBtn });
        rightSpacer.BringToFront();
        ReloadOptions(current);
    }

    private void ReloadOptions(ShareSourceOption current)
    {
        _options.Clear();
        _listBox.Items.Clear();

        _options.Add(new ShareSourceOption
        {
            Kind = ShareSourceKind.None,
            Hwnd = IntPtr.Zero,
            Title = "仅实时语音对话（不共享画面）",
            SubTitle = "仅语音实时对话，通话中可随时打开画面"
        });
        _options.Add(new ShareSourceOption
        {
            Kind = ShareSourceKind.FullScreen,
            Hwnd = IntPtr.Zero,
            Title = "共享整个主屏幕",
            SubTitle = "自动缩放至 1024px 以内（适合全局看屏协作）"
        });

        List<ShareSourceOption> windows = LiveVoice.EnumerateShareableWindows(_excludeHwnd);
        foreach (ShareSourceOption win in windows)
        {
            _options.Add(win);
        }

        int selectIdx = 1;
        if (current != null)
        {
            for (int i = 0; i < _options.Count; i++)
            {
                if (_options[i].Kind == current.Kind &&
                    (current.Kind != ShareSourceKind.Window || _options[i].Hwnd == current.Hwnd))
                {
                    selectIdx = i;
                    break;
                }
            }
        }
        foreach (ShareSourceOption opt in _options)
        {
            _listBox.Items.Add(opt.Title);
        }
        if (selectIdx >= 0 && selectIdx < _listBox.Items.Count)
        {
            _listBox.SelectedIndex = selectIdx;
        }
    }

    private void DrawOptionItem(object sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= _options.Count) return;
        ShareSourceOption opt = _options[e.Index];
        bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
        Rectangle bounds = e.Bounds;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        using (var bgBrush = new SolidBrush(NeonGlassPainter.CardBg))
        {
            e.Graphics.FillRectangle(bgBrush, bounds);
        }

        var cardRect = new RectangleF(bounds.X + 4, bounds.Y + 3, bounds.Width - 8, bounds.Height - 6);
        using (var path = NeonGlassPainter.RoundRect(cardRect, 7f))
        {
            Color fill = selected ? Color.FromArgb(140, 0x1D, 0x4E, 0xD8) : Color.FromArgb(110, 0x1A, 0x24, 0x38);
            Color stroke = selected ? Color.FromArgb(225, 0x38, 0xBD, 0xF8) : Color.FromArgb(80, 0x33, 0x41, 0x55);
            using (var br = new SolidBrush(fill)) e.Graphics.FillPath(br, path);
            using (var pen = new Pen(stroke, 1.1f)) e.Graphics.DrawPath(pen, path);
        }

        string tag = opt.Kind == ShareSourceKind.None ? "语音" : (opt.Kind == ShareSourceKind.FullScreen ? "全屏" : "窗口");
        Color tagColor = opt.Kind == ShareSourceKind.None
            ? NeonGlassPainter.AccentGreen
            : (opt.Kind == ShareSourceKind.FullScreen ? NeonGlassPainter.AccentBlue : Color.FromArgb(0xA8, 0x55, 0xF7));
        var badgeRect = new RectangleF(bounds.X + 12, bounds.Y + 9, 36, bounds.Height - 18);
        using (var bp = NeonGlassPainter.RoundRect(badgeRect, 5f))
        using (var bBr = new SolidBrush(Color.FromArgb(55, tagColor.R, tagColor.G, tagColor.B)))
        using (var bPen = new Pen(Color.FromArgb(170, tagColor.R, tagColor.G, tagColor.B), 1f))
        {
            e.Graphics.FillPath(bBr, bp);
            e.Graphics.DrawPath(bPen, bp);
        }
        TextRenderer.DrawText(e.Graphics, tag, new Font("Microsoft YaHei UI", 7.8f, FontStyle.Bold),
            Rectangle.Round(badgeRect), tagColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

        var textRect = new Rectangle(bounds.X + 56, bounds.Y + 5, bounds.Width - 68, bounds.Height - 10);
        TextRenderer.DrawText(e.Graphics, opt.Title, _listBox.Font, textRect,
            selected ? Color.White : NeonGlassPainter.TextPrimary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    private void ConfirmSelection()
    {
        int idx = _listBox.SelectedIndex;
        if (idx >= 0 && idx < _options.Count)
        {
            SelectedOption = _options[idx];
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    private void UpdateRoundRegion()
    {
        using (var path = NeonGlassPainter.RoundRect(new RectangleF(0, 0, Width, Height), 16f))
        {
            var old = Region;
            Region = new Region(path);
            if (old != null) old.Dispose();
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateRoundRegion();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        NeonGlassPainter.PaintGlassSurface(e.Graphics, Width, Height, 16f);
        NeonGlassPainter.DrawMiniStar(e.Graphics, new RectangleF(18f, 14f, 18f, 18f));
        using (var sepBr = new LinearGradientBrush(new PointF(16, 44), new PointF(Width - 16, 44),
            Color.FromArgb(0, 0x94, 0xA3, 0xB8), Color.FromArgb(0, 0x94, 0xA3, 0xB8)))
        {
            var cb = new ColorBlend(4);
            cb.Colors = new[] { Color.FromArgb(0, 0x94, 0xA3, 0xB8), Color.FromArgb(65, 0x94, 0xA3, 0xB8), Color.FromArgb(65, 0x94, 0xA3, 0xB8), Color.FromArgb(0, 0x94, 0xA3, 0xB8) };
            cb.Positions = new[] { 0f, 0.2f, 0.8f, 1f };
            sepBr.InterpolationColors = cb;
            using (var pen = new Pen(sepBr, 1f)) e.Graphics.DrawLine(pen, 16, 44, Width - 16, 44);
        }
        using (var boxPath = NeonGlassPainter.RoundRect(new RectangleF(18f, 78f, Width - 36f, 254f), 10f))
        {
            using (var br = new SolidBrush(NeonGlassPainter.CardBg)) e.Graphics.FillPath(br, boxPath);
            using (var pen = new Pen(Color.FromArgb(145, 0x38, 0x52, 0x7A), 1.1f)) e.Graphics.DrawPath(pen, boxPath);
        }
    }
}

sealed class LiveVoice : Form
{
    private const string VoiceMutexName = @"Local\GeminiFloatingBallLiveVoice";
    private const string VoiceStopEventName = @"Local\GeminiFloatingBallLiveVoiceStop";
    private const string DefaultVoiceModel = "gemini-live-duplex-1";
    private const int InSampleRate = 16000;
    private const int OutSampleRate = 24000;
    private const int InChunkBytes = 3200; // 100ms 16kHz 16-bit mono PCM
    private const int InBufferCount = 6;
    private const int MaxOutQueuedPackets = 18;

    private static readonly string VoiceSettingsFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "GeminiFloatingBall", "voice-key.dat");
    private static readonly string CaptionsSettingsFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "GeminiFloatingBall", "captions-key.dat");

    private sealed class OutPacket
    {
        public GCHandle DataPin;
        public GCHandle HdrPin;
        public IntPtr HdrPtr;
    }

    private sealed class InBufferSlot
    {
        public byte[] Data;
        public GCHandle DataPin;
        public IntPtr HdrPtr;
        public GCHandle HdrPin;
    }

    private sealed class VoiceSettingsData
    {
        public string key { get; set; }
        public string model { get; set; }
        public bool askShare { get; set; }
    }

    private readonly Label _statusLbl = new Label();
    private readonly Label _timerLbl = new Label();
    private readonly Label _userLbl = new Label();
    private readonly Label _modelLbl = new Label();
    private readonly VoiceIconButton _micBtn;
    private readonly VoiceIconButton _screenBtn;
    private readonly VoiceIconButton _historyBtn;
    private readonly VoiceIconButton _stopBtn;
    private readonly ToolTip _toolTip = new ToolTip { InitialDelay = 250, AutoPopDelay = 4000 };

    private readonly List<VoiceTranscriptEntry> _historyEntries = new List<VoiceTranscriptEntry>();
    private VoiceTranscriptForm _transcriptForm;

    private RectangleF _userCardRect;
    private RectangleF _modelCardRect;
    private Point _drag;

    private readonly string _apiKey;
    private readonly string _modelName;
    private readonly ShareSourceOption _shareSource;

    private volatile bool _stopping = false;
    private volatile bool _workerReady = false;
    private volatile bool _micMuted = false;

    private Process _nodeProc;
    private StreamWriter _nodeStdin;
    private readonly object _stdinLock = new object();
    private readonly object _outLock = new object();
    private readonly object _shareLock = new object();

    private IntPtr _hWaveIn = IntPtr.Zero;
    private IntPtr _hWaveOut = IntPtr.Zero;
    private InBufferSlot[] _inSlots;
    private readonly List<OutPacket> _inFlightOut = new List<OutPacket>();
    private readonly ConcurrentQueue<int> _readyInIndices = new ConcurrentQueue<int>();
    private readonly AutoResetEvent _inEvent = new AutoResetEvent(false);
    private VoiceWin32.WaveInProc _waveInDelegate;

    private long _connectedAtMs = 0;
    private string _pendingUser = "";
    private string _pendingModel = "";

    private System.Windows.Forms.Timer _uiTimer;
    private EventWaitHandle _stopSignalHandle;

    public static bool IsRunning()
    {
        Mutex existing = null;
        try
        {
            if (Mutex.TryOpenExisting(VoiceMutexName, out existing))
            {
                existing.Dispose();
                return true;
            }
        }
        catch { }
        return false;
    }

    public static void SignalStop()
    {
        try
        {
            EventWaitHandle ev;
            if (EventWaitHandle.TryOpenExisting(VoiceStopEventName, out ev))
            {
                using (ev) { ev.Set(); }
            }
        }
        catch { }
    }

    private static string ResolveWorkerScript()
    {
        string baseDir = AppDomain.CurrentDomain.BaseDirectory;
        string[] candidates = new[]
        {
            Path.Combine(baseDir, "实时语音引擎", "voice-worker.mjs"),
            Path.Combine(baseDir, "voice-worker.mjs"),
            Path.Combine(baseDir, "语音原型验证", "voice-worker.mjs")
        };
        for (int i = 0; i < candidates.Length; i++)
        {
            if (File.Exists(candidates[i])) return candidates[i];
        }
        return null;
    }

    private static string ResolveNodeExe()
    {
        string p1 = @"C:\Program Files\nodejs\node.exe";
        if (File.Exists(p1)) return p1;
        return "node.exe";
    }

    private static string TryReadCaptionsKeyReadOnly()
    {
        try
        {
            if (!File.Exists(CaptionsSettingsFile)) return null;
            byte[] encrypted = File.ReadAllBytes(CaptionsSettingsFile);
            byte[] raw = ProtectedData.Unprotect(encrypted, null, DataProtectionScope.CurrentUser);
            try
            {
                string text = Encoding.UTF8.GetString(raw).Trim();
                string[] lines = text.Split(new[] { '\n' }, 2);
                if (lines.Length == 2) return lines[1].Trim();
                return string.IsNullOrWhiteSpace(text) ? null : text;
            }
            finally { Array.Clear(raw, 0, raw.Length); }
        }
        catch { return null; }
    }

    private static VoiceSettingsData LoadVoiceSettings()
    {
        try
        {
            if (!File.Exists(VoiceSettingsFile)) return null;
            byte[] encrypted = File.ReadAllBytes(VoiceSettingsFile);
            byte[] raw = ProtectedData.Unprotect(encrypted, null, DataProtectionScope.CurrentUser);
            try
            {
                string text = Encoding.UTF8.GetString(raw).Trim();
                if (string.IsNullOrEmpty(text)) return null;
                if (text.StartsWith("{"))
                {
                    var ser = new JavaScriptSerializer();
                    VoiceSettingsData data = ser.Deserialize<VoiceSettingsData>(text);
                    if (data != null && string.IsNullOrWhiteSpace(data.model)) data.model = DefaultVoiceModel;
                    return data;
                }
                return new VoiceSettingsData { key = text, model = DefaultVoiceModel, askShare = true };
            }
            finally { Array.Clear(raw, 0, raw.Length); }
        }
        catch { return null; }
    }

    private static void SaveVoiceSettings(VoiceSettingsData data)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(VoiceSettingsFile));
        if (string.IsNullOrWhiteSpace(data.model)) data.model = DefaultVoiceModel;
        string json = new JavaScriptSerializer().Serialize(data);
        byte[] raw = Encoding.UTF8.GetBytes(json);
        try
        {
            byte[] encrypted = ProtectedData.Protect(raw, null, DataProtectionScope.CurrentUser);
            string temp = VoiceSettingsFile + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllBytes(temp, encrypted);
                if (File.Exists(VoiceSettingsFile)) File.Replace(temp, VoiceSettingsFile, null);
                else File.Move(temp, VoiceSettingsFile);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
        finally { Array.Clear(raw, 0, raw.Length); }
    }

    private static NeonSettingsDialog CreateVoiceSettingsDialog(bool configureOnly, VoiceSettingsData saved, Action<VoiceSettingsData> onConfirm, Action onClear)
    {
        var prompt = new NeonSettingsDialog { Text = "Gemini 实时语音设置", ClientSize = new Size(468, 272) };
        var titleLbl = new Label
        {
            Text = "实时语音独立密钥 (Duplex 1)",
            Left = 44,
            Top = 14,
            Width = 350,
            Height = 22,
            BackColor = Color.Transparent,
            ForeColor = NeonGlassPainter.TextPrimary,
            Font = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold)
        };
        var closeBtn = new NeonCapsuleButton("×", "", false, true)
        {
            Left = prompt.Width - 44,
            Top = 11,
            Width = 28,
            Height = 26,
            Font = new Font("Microsoft YaHei UI", 11f)
        };
        closeBtn.Click += (s, e) => prompt.Close();

        string hasSaved = (saved != null && !string.IsNullOrWhiteSpace(saved.key))
            ? "已保存独立语音密钥（与划词翻译和字幕互不冲突）。输入新密钥可替换："
            : "输入实时语音专用 Gemini API Key（独立存储，绝不覆盖划词翻译密钥）：";
        var label = new Label
        {
            Text = hasSaved,
            Left = 20,
            Top = 54,
            Width = prompt.Width - 40,
            Height = 32,
            BackColor = Color.Transparent,
            ForeColor = NeonGlassPainter.TextSecondary,
            Font = new Font("Microsoft YaHei UI", 9f)
        };

        var keyBox = new TextBox
        {
            Left = 28,
            Top = 102,
            Width = prompt.Width - 56,
            Height = 22,
            BorderStyle = BorderStyle.None,
            BackColor = Color.FromArgb(0x14, 0x1D, 0x2E),
            ForeColor = NeonGlassPainter.TextPrimary,
            Font = new Font("Segoe UI", 10.5f),
            UseSystemPasswordChar = true
        };

        var tipLbl = new Label
        {
            Text = "当前模型：gemini-live-duplex-1（支持全双工语音、插话打断与共享画面）",
            Left = 20,
            Top = 142,
            Width = prompt.Width - 40,
            Height = 20,
            BackColor = Color.Transparent,
            ForeColor = Color.FromArgb(0x93, 0xC5, 0xFD),
            Font = new Font("Microsoft YaHei UI", 8.6f)
        };

        bool canImportCaptionKey = !string.IsNullOrWhiteSpace(TryReadCaptionsKeyReadOnly());
        var importBtn = new NeonCapsuleButton("导入字幕密钥副本", "", false, false)
        {
            Left = 20,
            Top = 176,
            Width = 142,
            Height = 30,
            Enabled = canImportCaptionKey
        };
        importBtn.Click += (s, e) =>
        {
            string copyKey = TryReadCaptionsKeyReadOnly();
            if (string.IsNullOrWhiteSpace(copyKey))
            {
                MessageBox.Show(prompt, "未找到已保存的字幕/划词密钥，请手动输入 API Key。", "Gemini");
                return;
            }
            keyBox.Text = copyKey;
            MessageBox.Show(prompt, "已把字幕密钥的只读副本填入输入框（不会修改原字幕密钥），点击右侧确认即可独立保存。", "Gemini");
        };

        var clearBtn = new NeonCapsuleButton("清除密钥", "", false, true)
        {
            Left = prompt.Width - 208,
            Top = 218,
            Width = 88,
            Height = 32,
            Enabled = (saved != null && !string.IsNullOrWhiteSpace(saved.key)) || File.Exists(VoiceSettingsFile)
        };
        var okBtn = new NeonCapsuleButton(configureOnly ? "保存设置" : "下一步", "", true, false)
        {
            Left = prompt.Width - 112,
            Top = 218,
            Width = 92,
            Height = 32
        };

        Action submit = () =>
        {
            string val = string.IsNullOrWhiteSpace(keyBox.Text) ? (saved != null ? saved.key : null) : keyBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(val))
            {
                MessageBox.Show(prompt, "请先输入或导入实时语音 API Key。", "Gemini");
                return;
            }
            var result = new VoiceSettingsData { key = val, model = DefaultVoiceModel, askShare = true };
            keyBox.Clear();
            if (onConfirm != null) onConfirm(result);
        };

        clearBtn.Click += (s, e) => { if (onClear != null) onClear(); };
        okBtn.Click += (s, e) => submit();
        keyBox.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; submit(); }
            else if (e.KeyCode == Keys.Escape) { prompt.Close(); }
        };

        prompt.Controls.AddRange(new Control[] { titleLbl, closeBtn, label, keyBox, tipLbl, importBtn, clearBtn, okBtn });
        return prompt;
    }

    public static void RunStandalone(bool configureOnly)
    {
        if (!configureOnly && IsRunning())
        {
            SignalStop();
            return;
        }

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        VoiceSettingsData settings = LoadVoiceSettings();
        if (configureOnly || settings == null || string.IsNullOrWhiteSpace(settings.key))
        {
            VoiceSettingsData savedResult = null;
            using (var dlg = CreateVoiceSettingsDialog(configureOnly, settings,
                (data) =>
                {
                    try { SaveVoiceSettings(data); savedResult = data; }
                    catch (Exception ex) { MessageBox.Show("保存实时语音密钥失败：" + ex.Message, "Gemini"); return; }
                },
                () =>
                {
                    if (MessageBox.Show("确定清除本机保存的实时语音独立密钥？（不会影响划词翻译与字幕密钥）", "Gemini", MessageBoxButtons.OKCancel) != DialogResult.OK) return;
                    try { if (File.Exists(VoiceSettingsFile)) File.Delete(VoiceSettingsFile); settings = null; }
                    catch (Exception ex) { MessageBox.Show("清除失败：" + ex.Message, "Gemini"); }
                }))
            {
                bool confirmed = false;
                foreach (var b in dlg.Controls.OfType<NeonCapsuleButton>().ToArray())
                {
                    if (b.Text == "保存设置" || b.Text == "下一步")
                        b.Click += (s, e) => { if (savedResult != null) { confirmed = true; dlg.DialogResult = DialogResult.OK; dlg.Close(); } };
                    if (b.Text == "清除密钥")
                        b.Click += (s, e) => { if (!File.Exists(VoiceSettingsFile)) { dlg.Close(); } };
                }
                dlg.ShowDialog();
                if (!confirmed && savedResult == null) return;
                settings = savedResult;
            }
            if (configureOnly) return;
        }

        if (settings == null || string.IsNullOrWhiteSpace(settings.key)) return;

        bool first;
        using (var instance = new Mutex(true, VoiceMutexName, out first))
        {
            if (!first) { SignalStop(); return; }

            ShareSourceOption chosenSource = null;
            using (var picker = new ShareSourcePickerDialog(null, IntPtr.Zero, false))
            {
                if (picker.ShowDialog() != DialogResult.OK || picker.SelectedOption == null) return;
                chosenSource = picker.SelectedOption;
            }

            using (var view = new LiveVoice(settings.key, settings.model ?? DefaultVoiceModel, chosenSource, false))
            {
                Application.Run(view);
            }
        }
    }

    public static List<ShareSourceOption> EnumerateShareableWindows(IntPtr excludeHwnd)
    {
        var list = new List<ShareSourceOption>();
        uint selfPid = (uint)Process.GetCurrentProcess().Id;
        VoiceWin32.EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
        {
            if (hWnd == IntPtr.Zero || hWnd == excludeHwnd) return true;
            if (!VoiceWin32.IsWindowVisible(hWnd) || VoiceWin32.IsIconic(hWnd)) return true;

            uint pid;
            VoiceWin32.GetWindowThreadProcessId(hWnd, out pid);
            if (pid == selfPid) return true;

            int len = VoiceWin32.GetWindowTextLength(hWnd);
            if (len <= 0) return true;
            var sb = new StringBuilder(len + 2);
            VoiceWin32.GetWindowText(hWnd, sb, sb.Capacity);
            string title = sb.ToString().Trim();
            if (string.IsNullOrWhiteSpace(title)) return true;
            if (string.Equals(title, "Program Manager", StringComparison.OrdinalIgnoreCase)) return true;
            if (string.Equals(title, "Settings", StringComparison.OrdinalIgnoreCase)) return true;

            VoiceWin32.RECT rc;
            if (!VoiceWin32.GetWindowRect(hWnd, out rc)) return true;
            int w = rc.Right - rc.Left;
            int h = rc.Bottom - rc.Top;
            if (w < 140 || h < 100) return true;

            list.Add(new ShareSourceOption { Kind = ShareSourceKind.Window, Hwnd = hWnd, Title = title, SubTitle = w + "x" + h });
            return true;
        }, IntPtr.Zero);
        return list;
    }

    private static ImageCodecInfo GetJpegEncoder()
    {
        ImageCodecInfo[] codecs = ImageCodecInfo.GetImageEncoders();
        for (int i = 0; i < codecs.Length; i++)
        {
            if (codecs[i].FormatID == ImageFormat.Jpeg.Guid) return codecs[i];
        }
        return null;
    }

    public static byte[] CaptureScaledJpeg(ShareSourceOption source, out int outW, out int outH, out string failureReason)
    {
        outW = 0; outH = 0; failureReason = null;
        if (source == null || source.Kind == ShareSourceKind.None) { failureReason = "none"; return null; }

        Bitmap rawBmp = null;
        try
        {
            if (source.Kind == ShareSourceKind.FullScreen)
            {
                Rectangle bounds = Screen.PrimaryScreen.Bounds;
                if (bounds.Width <= 0 || bounds.Height <= 0) { failureReason = "empty_screen"; return null; }
                rawBmp = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format24bppRgb);
                using (Graphics g = Graphics.FromImage(rawBmp))
                    g.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, bounds.Size, CopyPixelOperation.SourceCopy);
            }
            else if (source.Kind == ShareSourceKind.Window)
            {
                if (source.Hwnd == IntPtr.Zero || !VoiceWin32.IsWindow(source.Hwnd)) { failureReason = "window_closed"; return null; }
                if (VoiceWin32.IsIconic(source.Hwnd)) { failureReason = "window_minimized"; return null; }
                VoiceWin32.RECT rc;
                if (!VoiceWin32.GetWindowRect(source.Hwnd, out rc)) { failureReason = "rect_failed"; return null; }
                int w = rc.Right - rc.Left, h = rc.Bottom - rc.Top;
                if (w < 60 || h < 60) { failureReason = "window_too_small"; return null; }

                rawBmp = new Bitmap(w, h, PixelFormat.Format24bppRgb);
                bool captured = false;
                using (Graphics g = Graphics.FromImage(rawBmp))
                {
                    IntPtr hdc = g.GetHdc();
                    try
                    {
                        captured = VoiceWin32.PrintWindow(source.Hwnd, hdc, VoiceWin32.PW_RENDERFULLCONTENT);
                        if (!captured) captured = VoiceWin32.PrintWindow(source.Hwnd, hdc, 0);
                    }
                    finally { g.ReleaseHdc(hdc); }
                    if (!captured) g.CopyFromScreen(rc.Left, rc.Top, 0, 0, new Size(w, h), CopyPixelOperation.SourceCopy);
                }
            }

            if (rawBmp == null) { failureReason = "capture_null"; return null; }

            const int maxEdge = 1024;
            int srcW = rawBmp.Width, srcH = rawBmp.Height;
            double scale = Math.Max(srcW, srcH) > maxEdge ? (double)maxEdge / Math.Max(srcW, srcH) : 1.0;
            outW = Math.Max(1, (int)Math.Round(srcW * scale));
            outH = Math.Max(1, (int)Math.Round(srcH * scale));

            using (Bitmap scaled = new Bitmap(outW, outH, PixelFormat.Format24bppRgb))
            {
                using (Graphics sg = Graphics.FromImage(scaled))
                {
                    sg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    sg.CompositingQuality = CompositingQuality.HighQuality;
                    sg.SmoothingMode = SmoothingMode.HighQuality;
                    sg.DrawImage(rawBmp, 0, 0, outW, outH);
                }
                using (var ms = new MemoryStream())
                {
                    ImageCodecInfo jpgCodec = GetJpegEncoder();
                    if (jpgCodec != null)
                    {
                        using (var ep = new EncoderParameters(1))
                        {
                            ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 72L);
                            scaled.Save(ms, jpgCodec, ep);
                        }
                    }
                    else scaled.Save(ms, ImageFormat.Jpeg);
                    return ms.ToArray();
                }
            }
        }
        finally { if (rawBmp != null) rawBmp.Dispose(); }
    }

    public static int RunSelfTest()
    {
        Application.EnableVisualStyles();
        string worker = ResolveWorkerScript();
        if (string.IsNullOrEmpty(worker)) return 2;
        var windows = EnumerateShareableWindows(IntPtr.Zero);
        int w, h;
        string fail;
        byte[] jpg = CaptureScaledJpeg(new ShareSourceOption { Kind = ShareSourceKind.FullScreen, Title = "PrimaryScreen" }, out w, out h, out fail);
        if (jpg == null || jpg.Length < 1000 || Math.Max(w, h) > 1024) return 3;
        using (var v = new LiveVoice("", DefaultVoiceModel, new ShareSourceOption { Kind = ShareSourceKind.FullScreen, Title = "共享整个主屏幕" }, true))
        {
            if (v.Width < 400 || v.Height > 120) return 4;
            using (var tf = new VoiceTranscriptForm(v._historyEntries))
            {
                if (tf.Width < 400 || tf.Height < 300) return 5;
            }
        }
        return windows != null ? 0 : 6;
    }

    public static int RunSmokeVideo(string logFile)
    {
        var logSb = new StringBuilder();
        Action<string> writeLog = (s) =>
        {
            logSb.AppendLine(s);
            if (!string.IsNullOrEmpty(logFile))
            {
                try { File.WriteAllText(logFile, logSb.ToString(), new UTF8Encoding(false)); } catch { }
            }
        };

        string workerScript = ResolveWorkerScript();
        if (string.IsNullOrEmpty(workerScript)) { writeLog("MISSING_WORKER"); return 2; }
        VoiceSettingsData vs = LoadVoiceSettings();
        string apiKey = (vs != null && !string.IsNullOrWhiteSpace(vs.key)) ? vs.key : TryReadCaptionsKeyReadOnly();
        if (string.IsNullOrWhiteSpace(apiKey)) { writeLog("MISSING_KEY"); return 2; }

        int w, h;
        string fail;
        byte[] jpg = CaptureScaledJpeg(new ShareSourceOption { Kind = ShareSourceKind.FullScreen, Title = "PrimaryScreen" }, out w, out h, out fail);
        if (jpg == null || jpg.Length == 0 || Math.Max(w, h) > 1024) { writeLog("CAPTURE_FAIL=" + (fail ?? "null")); return 3; }

        writeLog("SMOKE_SCREEN_CAPTURED " + w + "x" + h + " bytes=" + jpg.Length);

        var psi = new ProcessStartInfo
        {
            FileName = ResolveNodeExe(),
            Arguments = "\"" + workerScript + "\"",
            WorkingDirectory = Path.GetDirectoryName(workerScript),
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        using (var proc = Process.Start(psi))
        {
            var utf8NoBom = new UTF8Encoding(false);
            var stdin = new StreamWriter(proc.StandardInput.BaseStream, utf8NoBom) { AutoFlush = true };
            var ser = new JavaScriptSerializer { MaxJsonLength = 8 * 1024 * 1024 };
            bool gotSummary = false;
            int audioBytes = 0;
            int videoFrames = 0;
            string errMsg = null;

            new Thread(delegate()
            {
                try { string l; while ((l = proc.StandardError.ReadLine()) != null) if (!string.IsNullOrWhiteSpace(l)) writeLog("[NODE] " + l); }
                catch { }
            }) { IsBackground = true }.Start();

            bool sentVideo = false;
            string line;
            var readThread = new Thread(delegate()
            {
                try
                {
                    while ((line = proc.StandardOutput.ReadLine()) != null)
                    {
                        if (string.IsNullOrWhiteSpace(line)) continue;
                        var msg = ser.Deserialize<Dictionary<string, object>>(line);
                        if (msg == null || !msg.ContainsKey("type")) continue;
                        string t = Convert.ToString(msg["type"]);
                        if (t == "ready" && !sentVideo)
                        {
                            sentVideo = true;
                            stdin.WriteLine(ser.Serialize(new { type = "video", mimeType = "image/jpeg", data = Convert.ToBase64String(jpg) }));
                        }
                        else if (t == "status") writeLog("[STATUS] " + Convert.ToString(msg["message"]));
                        else if (t == "error") { errMsg = Convert.ToString(msg["message"]); writeLog("[ERROR] " + errMsg); }
                        else if (t == "summary")
                        {
                            gotSummary = true;
                            audioBytes = Convert.ToInt32(msg["audioOutBytes"]);
                            videoFrames = Convert.ToInt32(msg["videoFramesSent"]);
                            writeLog("[SUMMARY] durationSec=" + Convert.ToString(msg["durationSec"]) + " audioOutBytes=" + audioBytes + " videoFramesSent=" + videoFrames);
                        }
                    }
                }
                catch { }
            });
            readThread.IsBackground = true;
            readThread.Start();

            stdin.WriteLine(ser.Serialize(new { type = "init", apiKey = apiKey, model = DefaultVoiceModel, smokeTest = true, smokeVideo = true, maxDurationSec = 12 }));

            if (!proc.WaitForExit(24000))
            {
                try { stdin.WriteLine("{\"type\":\"stop\"}"); } catch { }
                if (!proc.WaitForExit(2500)) { try { proc.Kill(); } catch { } writeLog("TIMEOUT_KILLED"); return 6; }
            }
            readThread.Join(1500);
            if (errMsg != null || !gotSummary || audioBytes <= 0 || videoFrames < 1) return 5;
            return 0;
        }
    }

    public static int RenderUiPreview(string outPath)
    {
        Application.EnableVisualStyles();
        using (var voice = new LiveVoice("", DefaultVoiceModel, new ShareSourceOption { Kind = ShareSourceKind.FullScreen, Title = "共享整个主屏幕" }, true))
        {
            voice._statusLbl.Text = "共享整屏";
            voice._timerLbl.Text = "01:28";
            voice._historyEntries.Add(new VoiceTranscriptEntry { Time = "15:26:10", Role = "user", Text = "你看一下我屏幕右边这个窗口为什么一直报参数错？" });
            voice._historyEntries.Add(new VoiceTranscriptEntry { Time = "15:26:13", Role = "model", Text = "我看到了，你的配置文件里少填了编码字段，补上一行就能正常启动。" });
            voice._historyEntries.Add(new VoiceTranscriptEntry { Time = "15:26:35", Role = "user", Text = "好，另外把右下角那个状态文案也顺便改短一点。" });
            voice._historyEntries.Add(new VoiceTranscriptEntry { Time = "15:26:38", Role = "model", Text = "没问题，已经精简成简短图标和双行字幕条，不会遮挡页面。" });
            voice._userLbl.Text = "你：好，另外把右下角那个状态文案也顺便改短一点。";
            voice._modelLbl.Text = "Gemini：没问题，已经精简成简短图标和双行字幕条，不会遮挡页面。";

            using (var transcript = new VoiceTranscriptForm(voice._historyEntries))
            using (var bmpBar = NeonGlassPainter.CaptureFormOffscreen(voice))
            using (var bmpHist = VoiceTranscriptForm.CapturePreviewBitmap(transcript))
            {
                int outW = Math.Max(bmpBar.Width, bmpHist.Width) + 56;
                int outH = bmpHist.Height + bmpBar.Height + 68;
                using (var canvas = new Bitmap(outW, outH))
                using (var g = Graphics.FromImage(canvas))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (var bg = new LinearGradientBrush(new Point(0, 0), new Point(outW, outH), Color.FromArgb(0x09, 0x0D, 0x18), Color.FromArgb(0x11, 0x1A, 0x2E)))
                    {
                        g.FillRectangle(bg, 0, 0, outW, outH);
                    }
                    int xHist = (outW - bmpHist.Width) / 2;
                    using (var c1 = NeonGlassPainter.RoundRect(new RectangleF(xHist, 20, bmpHist.Width, bmpHist.Height), 16f))
                    {
                        g.SetClip(c1); g.DrawImageUnscaled(bmpHist, xHist, 20); g.ResetClip();
                    }
                    int xBar = (outW - bmpBar.Width) / 2;
                    int yBar = 20 + bmpHist.Height + 22;
                    using (var c2 = NeonGlassPainter.RoundRect(new RectangleF(xBar, yBar, bmpBar.Width, bmpBar.Height), 14f))
                    {
                        g.SetClip(c2); g.DrawImageUnscaled(bmpBar, xBar, yBar); g.ResetClip();
                    }
                    string dir = Path.GetDirectoryName(outPath);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    canvas.Save(outPath, ImageFormat.Png);
                }
            }
        }
        return 0;
    }

    private LiveVoice(string apiKey, string modelName, ShareSourceOption shareSource, bool previewOnly)
    {
        _apiKey = apiKey ?? "";
        _modelName = string.IsNullOrWhiteSpace(modelName) ? DefaultVoiceModel : modelName;
        _shareSource = shareSource ?? new ShareSourceOption { Kind = ShareSourceKind.None, Title = "仅实时语音对话" };

        Text = "Gemini 实时语音";
        TopMost = true;
        ShowInTaskbar = true;
        FormBorderStyle = FormBorderStyle.None;
        DoubleBuffered = true;
        BackColor = NeonGlassPainter.BgTop;
        ForeColor = NeonGlassPainter.TextPrimary;
        Opacity = 0.82;
        ClientSize = new Size(560, 98);

        Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
        Location = new Point(area.Left + Math.Max(12, (area.Width - Width) / 2), Math.Max(area.Top + 12, area.Bottom - Height - 16));

        _statusLbl.SetBounds(38, 8, 128, 18);
        _statusLbl.Text = "连接中";
        _statusLbl.ForeColor = Color.FromArgb(0x7D, 0xD3, 0xFC);
        _statusLbl.BackColor = Color.Transparent;
        _statusLbl.Font = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Bold);

        _timerLbl.SetBounds(168, 8, 66, 18);
        _timerLbl.Text = "00:00";
        _timerLbl.ForeColor = NeonGlassPainter.TextSecondary;
        _timerLbl.BackColor = Color.Transparent;
        _timerLbl.Font = new Font("Segoe UI Semibold", 8.8f);

        int btnY = 5;
        _micBtn = new VoiceIconButton("mic", true, false) { Left = Width - 154, Top = btnY, Width = 32, Height = 24 };
        _screenBtn = new VoiceIconButton("screen", _shareSource.Kind != ShareSourceKind.None, false) { Left = Width - 116, Top = btnY, Width = 32, Height = 24 };
        _historyBtn = new VoiceIconButton("history", false, false) { Left = Width - 78, Top = btnY, Width = 32, Height = 24 };
        _stopBtn = new VoiceIconButton("stop", false, true) { Left = Width - 40, Top = btnY, Width = 32, Height = 24 };

        _toolTip.SetToolTip(_micBtn, "点击静音或恢复麦克风");
        _toolTip.SetToolTip(_screenBtn, "切换或开启屏幕/窗口共享");
        _toolTip.SetToolTip(_historyBtn, "拉出完整对话记录（支持复制）");
        _toolTip.SetToolTip(_stopBtn, "停止并结束实时通话");

        _micBtn.Click += (s, e) =>
        {
            _micMuted = !_micMuted;
            _micBtn.Kind = _micMuted ? "mic_muted" : "mic";
            _micBtn.ActiveState = !_micMuted;
            _micBtn.Invalidate();
            RefreshStatusText();
        };
        _screenBtn.Click += (s, e) => SwitchShareSource();
        _historyBtn.Click += (s, e) => ToggleTranscriptWindow();
        _stopBtn.Click += (s, e) => Close();

        _userCardRect = new RectangleF(12, 34, Width - 24, 24);
        _modelCardRect = new RectangleF(12, 63, Width - 24, 24);

        _userLbl.SetBounds(28, 37, Width - 48, 18);
        _userLbl.Text = "你：等待说话...";
        _userLbl.ForeColor = Color.FromArgb(0xCB, 0xD5, 0xE1);
        _userLbl.BackColor = NeonGlassPainter.CardBg;
        _userLbl.Font = new Font("Microsoft YaHei UI", 8.8f);
        _userLbl.AutoEllipsis = true;
        _userLbl.UseMnemonic = false;

        _modelLbl.SetBounds(28, 66, Width - 48, 18);
        _modelLbl.Text = "Gemini：连接就绪后直接对话，随时可插话";
        _modelLbl.ForeColor = Color.White;
        _modelLbl.BackColor = NeonGlassPainter.CardBg;
        _modelLbl.Font = new Font("Microsoft YaHei UI", 8.8f, FontStyle.Bold);
        _modelLbl.AutoEllipsis = true;
        _modelLbl.UseMnemonic = false;

        Controls.AddRange(new Control[]
        {
            _statusLbl, _timerLbl, _micBtn, _screenBtn, _historyBtn, _stopBtn,
            _userLbl, _modelLbl
        });

        foreach (Control c in new Control[] { this, _statusLbl, _timerLbl, _userLbl, _modelLbl })
        {
            c.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) _drag = Point.Subtract(Cursor.Position, new Size(Location)); };
            c.MouseMove += (s, e) => { if (e.Button == MouseButtons.Left) Location = Point.Subtract(Cursor.Position, new Size(_drag)); };
        }

        UpdateRoundRegion();
        RefreshShareVisuals();

        if (!previewOnly)
        {
            Shown += (s, e) => StartLivePipeline();
            FormClosing += (s, e) => ShutdownPipeline();
        }
    }

    private void RefreshStatusText()
    {
        if (!_workerReady)
        {
            _statusLbl.Text = "连接中";
            return;
        }
        if (_micMuted)
        {
            _statusLbl.Text = "已静音";
            return;
        }
        ShareSourceOption cur;
        lock (_shareLock) { cur = _shareSource; }
        if (cur == null || cur.Kind == ShareSourceKind.None) _statusLbl.Text = "语音通话中";
        else if (cur.Kind == ShareSourceKind.FullScreen) _statusLbl.Text = "共享整屏";
        else _statusLbl.Text = "共享窗口";
    }

    private void RefreshShareVisuals()
    {
        ShareSourceOption cur;
        lock (_shareLock) { cur = _shareSource; }
        bool hasScreen = cur != null && cur.Kind != ShareSourceKind.None;
        _screenBtn.ActiveState = hasScreen;
        _screenBtn.Invalidate();
        _toolTip.SetToolTip(_screenBtn, hasScreen ? ("当前共享：" + cur.Title + "（点击切换）") : "点击选择共享屏幕或窗口");
        RefreshStatusText();
    }

    private void ToggleTranscriptWindow()
    {
        if (_transcriptForm == null || _transcriptForm.IsDisposed)
        {
            _transcriptForm = new VoiceTranscriptForm(_historyEntries);
        }
        if (_transcriptForm.Visible)
        {
            _transcriptForm.Hide();
            _historyBtn.ActiveState = false;
            _historyBtn.Invalidate();
            return;
        }
        _transcriptForm.SyncEntries();
        Rectangle area = Screen.FromPoint(new Point(Left + Width / 2, Top + Height / 2)).WorkingArea;
        int tx = Math.Max(area.Left + 8, Math.Min(area.Right - _transcriptForm.Width - 8, Left));
        int ty = Top - _transcriptForm.Height - 10;
        if (ty < area.Top + 8) ty = Bottom + 10;
        _transcriptForm.Location = new Point(tx, ty);
        _transcriptForm.Show(this);
        _historyBtn.ActiveState = true;
        _historyBtn.Invalidate();
    }

    private void SwitchShareSource()
    {
        ShareSourceOption cur;
        lock (_shareLock)
        {
            cur = new ShareSourceOption { Kind = _shareSource.Kind, Hwnd = _shareSource.Hwnd, Title = _shareSource.Title };
        }
        using (var picker = new ShareSourcePickerDialog(cur, Handle, false))
        {
            if (picker.ShowDialog(this) == DialogResult.OK && picker.SelectedOption != null)
            {
                lock (_shareLock)
                {
                    _shareSource.Kind = picker.SelectedOption.Kind;
                    _shareSource.Hwnd = picker.SelectedOption.Hwnd;
                    _shareSource.Title = picker.SelectedOption.Title;
                }
                RefreshShareVisuals();
            }
        }
    }

    private void UpdateRoundRegion()
    {
        using (var path = NeonGlassPainter.RoundRect(new RectangleF(0, 0, Width, Height), 14f))
        {
            var old = Region;
            Region = new Region(path);
            if (old != null) old.Dispose();
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateRoundRegion();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        NeonGlassPainter.PaintGlassSurface(e.Graphics, Width, Height, 14f);
        NeonGlassPainter.DrawMiniStar(e.Graphics, new RectangleF(13f, 9f, 16f, 16f));
        NeonGlassPainter.DrawRowCard(e.Graphics, _userCardRect, NeonGlassPainter.AccentBlue);
        NeonGlassPainter.DrawRowCard(e.Graphics, _modelCardRect, NeonGlassPainter.AccentGreen);
    }

    private void StartLivePipeline()
    {
        try
        {
            _stopSignalHandle = new EventWaitHandle(false, EventResetMode.ManualReset, VoiceStopEventName);
            _stopSignalHandle.Reset();
        }
        catch { }

        string workerScript = ResolveWorkerScript();
        if (string.IsNullOrEmpty(workerScript)) { _statusLbl.Text = "缺少引擎"; return; }

        if (!InitWaveOut()) { /* 无扬声器仍展示文本 */ }
        if (!InitWaveIn()) { _statusLbl.Text = "无麦克风"; return; }

        var psi = new ProcessStartInfo
        {
            FileName = ResolveNodeExe(),
            Arguments = "\"" + workerScript + "\"",
            WorkingDirectory = Path.GetDirectoryName(workerScript),
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        try
        {
            _nodeProc = Process.Start(psi);
            _nodeStdin = new StreamWriter(_nodeProc.StandardInput.BaseStream, new UTF8Encoding(false)) { AutoFlush = true };
        }
        catch
        {
            _statusLbl.Text = "启动失败";
            return;
        }

        var ser = new JavaScriptSerializer { MaxJsonLength = 8 * 1024 * 1024 };

        new Thread(delegate()
        {
            try
            {
                string line;
                while ((line = _nodeProc.StandardOutput.ReadLine()) != null)
                {
                    if (_stopping || IsDisposed) break;
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    Dictionary<string, object> msg;
                    try { msg = ser.Deserialize<Dictionary<string, object>>(line); }
                    catch { continue; }
                    if (msg == null || !msg.ContainsKey("type")) continue;
                    HandleWorkerMessage(msg);
                }
            }
            catch { }
        }) { IsBackground = true }.Start();

        new Thread(delegate()
        {
            try { string line; while ((line = _nodeProc.StandardError.ReadLine()) != null) { } }
            catch { }
        }) { IsBackground = true }.Start();

        new Thread(RunWaveInPump) { IsBackground = true }.Start();
        new Thread(RunVideoCapturePump) { IsBackground = true }.Start();

        _uiTimer = new System.Windows.Forms.Timer { Interval = 180 };
        _uiTimer.Tick += (s, e) =>
        {
            if (_stopSignalHandle != null && _stopSignalHandle.WaitOne(0))
            {
                Close();
                return;
            }
            bool mouseInside = Bounds.Contains(Cursor.Position);
            double targetOpacity = mouseInside ? 0.94 : 0.80;
            if (Math.Abs(Opacity - targetOpacity) > 0.02) Opacity = targetOpacity;

            if (_connectedAtMs > 0 && !_stopping)
            {
                double sec = Math.Max(0, (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - _connectedAtMs) / 1000.0);
                int m = (int)(sec / 60);
                int r = (int)(sec % 60);
                _timerLbl.Text = string.Format("{0:D2}:{1:D2}", m, r);
            }
        };
        _uiTimer.Start();

        SendJsonLine(new { type = "init", apiKey = _apiKey, model = _modelName, smokeTest = false, maxDurationSec = 1800 });
    }

    private void RecordTranscriptEntry(string role, string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        _historyEntries.Add(new VoiceTranscriptEntry
        {
            Time = DateTime.Now.ToString("HH:mm:ss"),
            Role = role,
            Text = text.Trim()
        });
        if (_transcriptForm != null && !_transcriptForm.IsDisposed && _transcriptForm.Visible)
        {
            _transcriptForm.SyncEntries();
        }
    }

    private void HandleWorkerMessage(Dictionary<string, object> msg)
    {
        string t = Convert.ToString(msg["type"]);
        if (t == "audio")
        {
            string b64 = msg.ContainsKey("data") ? Convert.ToString(msg["data"]) : null;
            if (!string.IsNullOrEmpty(b64))
            {
                try { PlayPcm24k(Convert.FromBase64String(b64)); } catch { }
            }
            return;
        }

        if (_stopping || IsDisposed) return;
        try
        {
            BeginInvoke((Action)(() =>
            {
                if (_stopping || IsDisposed) return;
                if (t == "ready")
                {
                    _workerReady = true;
                    _connectedAtMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    RefreshStatusText();
                }
                else if (t == "transcript_delta")
                {
                    string role = msg.ContainsKey("role") ? Convert.ToString(msg["role"]) : "model";
                    string text = msg.ContainsKey("text") ? Convert.ToString(msg["text"]) : "";
                    if (role == "user")
                    {
                        _pendingUser += text;
                        string s = _pendingUser.Trim();
                        _userLbl.Text = "你：" + (s.Length > 52 ? "…" + s.Substring(s.Length - 52) : s);
                    }
                    else
                    {
                        _pendingModel += text;
                        string s = _pendingModel.Trim();
                        _modelLbl.Text = "Gemini：" + (s.Length > 56 ? "…" + s.Substring(s.Length - 56) : s);
                    }
                }
                else if (t == "transcript_done")
                {
                    string role = msg.ContainsKey("role") ? Convert.ToString(msg["role"]) : "model";
                    string fullText = msg.ContainsKey("text") ? Convert.ToString(msg["text"]) : "";
                    if (role == "user")
                    {
                        _pendingUser = "";
                        if (!string.IsNullOrWhiteSpace(fullText))
                        {
                            string s = fullText.Trim();
                            _userLbl.Text = "你：" + (s.Length > 52 ? s.Substring(0, 52) + "…" : s);
                            RecordTranscriptEntry("user", s);
                        }
                    }
                    else
                    {
                        _pendingModel = "";
                        if (!string.IsNullOrWhiteSpace(fullText))
                        {
                            string s = fullText.Trim();
                            _modelLbl.Text = "Gemini：" + (s.Length > 56 ? s.Substring(0, 56) + "…" : s);
                            RecordTranscriptEntry("model", s);
                        }
                    }
                }
                else if (t == "interrupted")
                {
                    if (!string.IsNullOrWhiteSpace(_pendingModel))
                    {
                        RecordTranscriptEntry("model", _pendingModel.Trim() + "（已打断）");
                    }
                    _pendingModel = "";
                    ClearOutQueue();
                }
                else if (t == "error")
                {
                    _statusLbl.Text = "连接异常";
                    _modelLbl.Text = "Gemini：" + Convert.ToString(msg["message"]);
                }
            }));
        }
        catch { }
    }

    private void SendJsonLine(object obj)
    {
        if (_nodeStdin == null) return;
        string json = new JavaScriptSerializer { MaxJsonLength = 8 * 1024 * 1024 }.Serialize(obj);
        lock (_stdinLock)
        {
            try { _nodeStdin.WriteLine(json); _nodeStdin.Flush(); }
            catch { }
        }
    }

    private void OnWaveInCallback(IntPtr hwi, uint uMsg, IntPtr dwInstance, IntPtr dwParam1, IntPtr dwParam2)
    {
        if (uMsg == VoiceWin32.WIM_DATA && !_stopping && dwParam1 != IntPtr.Zero)
        {
            var hdr = (VoiceWin32.WAVEHDR)Marshal.PtrToStructure(dwParam1, typeof(VoiceWin32.WAVEHDR));
            int idx = hdr.dwUser.ToInt32();
            if (idx >= 0 && idx < InBufferCount)
            {
                _readyInIndices.Enqueue(idx);
                _inEvent.Set();
            }
        }
    }

    private bool InitWaveOut()
    {
        if (VoiceWin32.waveOutGetNumDevs() == 0) return false;
        var fmt = new VoiceWin32.WAVEFORMATEX
        {
            wFormatTag = VoiceWin32.WAVE_FORMAT_PCM,
            nChannels = 1,
            nSamplesPerSec = OutSampleRate,
            wBitsPerSample = 16,
            nBlockAlign = 2,
            nAvgBytesPerSec = OutSampleRate * 2,
            cbSize = 0
        };
        return VoiceWin32.waveOutOpen(out _hWaveOut, VoiceWin32.WAVE_MAPPER, ref fmt, IntPtr.Zero, IntPtr.Zero, 0) == 0 && _hWaveOut != IntPtr.Zero;
    }

    private void ReclaimCompletedOutPackets(bool forceAll)
    {
        for (int i = _inFlightOut.Count - 1; i >= 0; i--)
        {
            OutPacket pkt = _inFlightOut[i];
            var hdr = (VoiceWin32.WAVEHDR)Marshal.PtrToStructure(pkt.HdrPtr, typeof(VoiceWin32.WAVEHDR));
            if (forceAll || (hdr.dwFlags & VoiceWin32.WHDR_DONE) != 0)
            {
                try { if (_hWaveOut != IntPtr.Zero) VoiceWin32.waveOutUnprepareHeader(_hWaveOut, pkt.HdrPtr, Marshal.SizeOf(typeof(VoiceWin32.WAVEHDR))); }
                catch { }
                if (pkt.HdrPin.IsAllocated) pkt.HdrPin.Free();
                if (pkt.DataPin.IsAllocated) pkt.DataPin.Free();
                _inFlightOut.RemoveAt(i);
            }
        }
    }

    private void ClearOutQueue()
    {
        if (_hWaveOut == IntPtr.Zero) return;
        lock (_outLock)
        {
            try { VoiceWin32.waveOutReset(_hWaveOut); } catch { }
            ReclaimCompletedOutPackets(true);
        }
    }

    private void PlayPcm24k(byte[] pcm)
    {
        if (_hWaveOut == IntPtr.Zero || pcm == null || pcm.Length == 0 || _stopping) return;
        lock (_outLock)
        {
            ReclaimCompletedOutPackets(false);
            if (_inFlightOut.Count > MaxOutQueuedPackets)
            {
                try { VoiceWin32.waveOutReset(_hWaveOut); } catch { }
                ReclaimCompletedOutPackets(true);
            }
            GCHandle dataPin = GCHandle.Alloc(pcm, GCHandleType.Pinned);
            var hdrBox = new VoiceWin32.WAVEHDR[1];
            hdrBox[0] = new VoiceWin32.WAVEHDR { lpData = dataPin.AddrOfPinnedObject(), dwBufferLength = (uint)pcm.Length, dwFlags = 0, dwLoops = 0 };
            GCHandle hdrPin = GCHandle.Alloc(hdrBox, GCHandleType.Pinned);
            IntPtr hdrPtr = hdrPin.AddrOfPinnedObject();
            int hdrSize = Marshal.SizeOf(typeof(VoiceWin32.WAVEHDR));

            if (VoiceWin32.waveOutPrepareHeader(_hWaveOut, hdrPtr, hdrSize) != 0) { hdrPin.Free(); dataPin.Free(); return; }
            if (VoiceWin32.waveOutWrite(_hWaveOut, hdrPtr, hdrSize) != 0)
            {
                VoiceWin32.waveOutUnprepareHeader(_hWaveOut, hdrPtr, hdrSize);
                hdrPin.Free(); dataPin.Free(); return;
            }
            _inFlightOut.Add(new OutPacket { DataPin = dataPin, HdrPin = hdrPin, HdrPtr = hdrPtr });
        }
    }

    private bool InitWaveIn()
    {
        if (VoiceWin32.waveInGetNumDevs() == 0) return false;
        _waveInDelegate = OnWaveInCallback;
        var fmt = new VoiceWin32.WAVEFORMATEX
        {
            wFormatTag = VoiceWin32.WAVE_FORMAT_PCM,
            nChannels = 1,
            nSamplesPerSec = InSampleRate,
            wBitsPerSample = 16,
            nBlockAlign = 2,
            nAvgBytesPerSec = InSampleRate * 2,
            cbSize = 0
        };
        if (VoiceWin32.waveInOpen(out _hWaveIn, VoiceWin32.WAVE_MAPPER, ref fmt, _waveInDelegate, IntPtr.Zero, VoiceWin32.CALLBACK_FUNCTION) != 0 || _hWaveIn == IntPtr.Zero)
            return false;

        int hdrSize = Marshal.SizeOf(typeof(VoiceWin32.WAVEHDR));
        _inSlots = new InBufferSlot[InBufferCount];
        for (int i = 0; i < InBufferCount; i++)
        {
            byte[] buf = new byte[InChunkBytes];
            GCHandle dPin = GCHandle.Alloc(buf, GCHandleType.Pinned);
            var hdrBox = new VoiceWin32.WAVEHDR[1];
            hdrBox[0] = new VoiceWin32.WAVEHDR { lpData = dPin.AddrOfPinnedObject(), dwBufferLength = InChunkBytes, dwUser = new IntPtr(i), dwFlags = 0 };
            GCHandle hPin = GCHandle.Alloc(hdrBox, GCHandleType.Pinned);
            IntPtr hPtr = hPin.AddrOfPinnedObject();
            VoiceWin32.waveInPrepareHeader(_hWaveIn, hPtr, hdrSize);
            VoiceWin32.waveInAddBuffer(_hWaveIn, hPtr, hdrSize);
            _inSlots[i] = new InBufferSlot { Data = buf, DataPin = dPin, HdrPtr = hPtr, HdrPin = hPin };
        }
        return VoiceWin32.waveInStart(_hWaveIn) == 0;
    }

    private void RunWaveInPump()
    {
        int hdrSize = Marshal.SizeOf(typeof(VoiceWin32.WAVEHDR));
        while (!_stopping)
        {
            _inEvent.WaitOne(120);
            int idx;
            while (!_stopping && _readyInIndices.TryDequeue(out idx))
            {
                InBufferSlot slot = _inSlots[idx];
                var hdr = (VoiceWin32.WAVEHDR)Marshal.PtrToStructure(slot.HdrPtr, typeof(VoiceWin32.WAVEHDR));
                int recorded = (int)hdr.dwBytesRecorded;
                if (recorded > 0 && _workerReady && !_micMuted && !_stopping)
                {
                    SendJsonLine(new { type = "audio", data = Convert.ToBase64String(slot.Data, 0, Math.Min(recorded, slot.Data.Length)) });
                }
                if (!_stopping && _hWaveIn != IntPtr.Zero) VoiceWin32.waveInAddBuffer(_hWaveIn, slot.HdrPtr, hdrSize);
            }
        }
    }

    private void RunVideoCapturePump()
    {
        while (!_stopping)
        {
            Thread.Sleep(1000);
            if (_stopping || !_workerReady) continue;

            ShareSourceOption srcCopy;
            lock (_shareLock)
            {
                srcCopy = new ShareSourceOption { Kind = _shareSource.Kind, Hwnd = _shareSource.Hwnd, Title = _shareSource.Title };
            }
            if (srcCopy.Kind == ShareSourceKind.None) continue;

            int outW, outH;
            string fail;
            byte[] jpg = CaptureScaledJpeg(srcCopy, out outW, out outH, out fail);
            if (jpg != null && jpg.Length > 0 && !_stopping)
            {
                SendJsonLine(new { type = "video", mimeType = "image/jpeg", data = Convert.ToBase64String(jpg) });
            }
            else if ((fail == "window_minimized" || fail == "window_closed") && !_stopping)
            {
                try { BeginInvoke((Action)(() => { if (!_stopping && !IsDisposed) _statusLbl.Text = fail == "window_minimized" ? "窗口最小化" : "窗口已关闭"; })); }
                catch { }
            }
        }
    }

    private void ShutdownPipeline()
    {
        if (_stopping) return;
        _stopping = true;
        _inEvent.Set();

        if (_transcriptForm != null && !_transcriptForm.IsDisposed)
        {
            try { _transcriptForm.Close(); _transcriptForm.Dispose(); } catch { }
            _transcriptForm = null;
        }
        if (_uiTimer != null)
        {
            try { _uiTimer.Stop(); _uiTimer.Dispose(); } catch { }
            _uiTimer = null;
        }
        try { SendJsonLine(new { type = "stop" }); } catch { }

        if (_nodeProc != null)
        {
            try { _nodeProc.WaitForExit(3500); } catch { }
            try { if (!_nodeProc.HasExited) _nodeProc.Kill(); } catch { }
            try { _nodeProc.Dispose(); } catch { }
            _nodeProc = null;
        }

        if (_hWaveIn != IntPtr.Zero)
        {
            try { VoiceWin32.waveInStop(_hWaveIn); } catch { }
            try { VoiceWin32.waveInReset(_hWaveIn); } catch { }
            if (_inSlots != null)
            {
                int hdrSize = Marshal.SizeOf(typeof(VoiceWin32.WAVEHDR));
                for (int i = 0; i < _inSlots.Length; i++)
                {
                    if (_inSlots[i] == null) continue;
                    try { VoiceWin32.waveInUnprepareHeader(_hWaveIn, _inSlots[i].HdrPtr, hdrSize); } catch { }
                    if (_inSlots[i].HdrPin.IsAllocated) _inSlots[i].HdrPin.Free();
                    if (_inSlots[i].DataPin.IsAllocated) _inSlots[i].DataPin.Free();
                }
            }
            try { VoiceWin32.waveInClose(_hWaveIn); } catch { }
            _hWaveIn = IntPtr.Zero;
        }

        ClearOutQueue();
        if (_hWaveOut != IntPtr.Zero)
        {
            try { VoiceWin32.waveOutClose(_hWaveOut); } catch { }
            _hWaveOut = IntPtr.Zero;
        }

        if (_stopSignalHandle != null)
        {
            try { _stopSignalHandle.Dispose(); } catch { }
            _stopSignalHandle = null;
        }
    }
}
