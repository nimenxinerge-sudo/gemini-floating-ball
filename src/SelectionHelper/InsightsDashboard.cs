using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows.Forms;

internal sealed class UsageChartPanel : Control
{
    public List<DailyUsageSummary> Days = new List<DailyUsageSummary>();

    public UsageChartPanel()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
        BackColor = Color.Transparent;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        string todayKey = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        DailyUsageSummary today = null;
        int allCalls = 0, allTokens = 0;
        var actionTotals = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var modelTotals = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < Days.Count; i++)
        {
            var d = Days[i];
            if (string.Equals(d.Date, todayKey, StringComparison.Ordinal)) today = d;
            allCalls += d.Calls;
            allTokens += d.TotalTokens;
            if (d.Actions != null)
            {
                foreach (var kv in d.Actions)
                {
                    int cur; actionTotals.TryGetValue(kv.Key, out cur);
                    actionTotals[kv.Key] = cur + kv.Value;
                }
            }
            if (d.Models != null)
            {
                foreach (var kv in d.Models)
                {
                    int cur; modelTotals.TryGetValue(kv.Key, out cur);
                    modelTotals[kv.Key] = cur + kv.Value;
                }
            }
        }
        if (today == null && Days.Count > 0) today = Days[Days.Count - 1];

        int todayCalls = today != null ? today.Calls : 0;
        int todayPrompt = today != null ? today.PromptTokens : 0;
        int todayOut = today != null ? today.OutputTokens : 0;
        int todayTotal = today != null ? today.TotalTokens : 0;

        string[] kpiTitles = new[] { "今日调用", "输入 Token", "输出 Token", "今日总计" };
        string[] kpiVals = new[]
        {
            todayCalls.ToString("N0", CultureInfo.InvariantCulture),
            todayPrompt.ToString("N0", CultureInfo.InvariantCulture),
            todayOut.ToString("N0", CultureInfo.InvariantCulture),
            todayTotal.ToString("N0", CultureInfo.InvariantCulture)
        };
        Color[] kpiBars = new[]
        {
            NeonGlassPainter.AccentBlue,
            Color.FromArgb(0xA8, 0x55, 0xF7),
            NeonGlassPainter.AccentGreen,
            Color.FromArgb(0xF5, 0x9E, 0x0B)
        };

        int cardGap = 12;
        int cardW = (Width - cardGap * 3) / 4;
        using (var fTitle = new Font("Microsoft YaHei UI", 8.5f))
        using (var fVal = new Font("Microsoft YaHei UI", 16f, FontStyle.Bold))
        {
            for (int i = 0; i < 4; i++)
            {
                var r = new RectangleF(i * (cardW + cardGap), 2, cardW, 68);
                NeonGlassPainter.DrawRowCard(g, r, kpiBars[i]);
                TextRenderer.DrawText(g, kpiTitles[i], fTitle, new Rectangle((int)r.X + 20, (int)r.Y + 10, (int)r.Width - 26, 18),
                    NeonGlassPainter.TextSecondary, TextFormatFlags.Left | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                TextRenderer.DrawText(g, kpiVals[i], fVal, new Rectangle((int)r.X + 20, (int)r.Y + 30, (int)r.Width - 26, 32),
                    NeonGlassPainter.TextPrimary, TextFormatFlags.Left | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            }
        }

        var chartRect = new RectangleF(0, 82, Width, 194);
        NeonGlassPainter.DrawRowCard(g, chartRect, NeonGlassPainter.AccentBlue);
        using (var fHead = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold))
        using (var fSub = new Font("Microsoft YaHei UI", 8.5f))
        using (var fAxis = new Font("Microsoft YaHei UI", 8f))
        {
            TextRenderer.DrawText(g, "近 7 日 Token 用量", fHead, new Rectangle(22, 92, 220, 22),
                NeonGlassPainter.TextPrimary, TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, string.Format(CultureInfo.InvariantCulture, "累计：{0:N0} 次调用 / {1:N0} Tokens", allCalls, allTokens),
                fSub, new Rectangle(240, 93, Width - 258, 20),
                NeonGlassPainter.TextSecondary, TextFormatFlags.Right | TextFormatFlags.NoPrefix);

            var slice = new List<DailyUsageSummary>();
            for (int offset = 6; offset >= 0; offset--)
            {
                string dKey = DateTime.Now.AddDays(-offset).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                DailyUsageSummary found = null;
                for (int j = 0; j < Days.Count; j++)
                {
                    if (string.Equals(Days[j].Date, dKey, StringComparison.Ordinal)) { found = Days[j]; break; }
                }
                slice.Add(found ?? new DailyUsageSummary { Date = dKey });
            }

            int maxTok = 100;
            for (int i = 0; i < slice.Count; i++) if (slice[i].TotalTokens > maxTok) maxTok = slice[i].TotalTokens;

            int plotLeft = 28, plotRight = Width - 22, plotTop = 124, plotH = 116;
            int colSlot = (plotRight - plotLeft) / 7;
            int barW = Math.Min(42, colSlot - 18);

            for (int i = 0; i < slice.Count; i++)
            {
                var d = slice[i];
                int cx = plotLeft + i * colSlot + colSlot / 2;
                int bh = d.TotalTokens > 0 ? Math.Max(8, (int)Math.Round((double)d.TotalTokens / maxTok * (plotH - 20))) : 4;
                int bx = cx - barW / 2;
                int by = plotTop + plotH - bh;

                var barRect = new RectangleF(bx, by, barW, bh);
                using (var bp = NeonGlassPainter.RoundRect(barRect, 5f))
                {
                    if (d.TotalTokens > 0)
                    {
                        using (var br = new LinearGradientBrush(new PointF(bx, by), new PointF(bx, by + bh),
                            NeonGlassPainter.AccentBlue, Color.FromArgb(0x81, 0x8C, 0xF8)))
                        {
                            g.FillPath(br, bp);
                        }
                    }
                    else
                    {
                        using (var br = new SolidBrush(NeonGlassPainter.CardBorder)) g.FillPath(br, bp);
                    }
                }

                if (d.TotalTokens > 0)
                {
                    TextRenderer.DrawText(g, d.TotalTokens.ToString("N0", CultureInfo.InvariantCulture), fAxis,
                        new Rectangle(cx - 32, by - 18, 64, 16), NeonGlassPainter.TextPrimary,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                }

                string shortDate = d.Date != null && d.Date.Length >= 10 ? d.Date.Substring(5) : (d.Date ?? "");
                TextRenderer.DrawText(g, shortDate, fAxis,
                    new Rectangle(cx - 28, plotTop + plotH + 6, 56, 18), NeonGlassPainter.TextSecondary,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            }
        }

        var brRect = new RectangleF(0, 286, Width, 74);
        NeonGlassPainter.DrawRowCard(g, brRect, NeonGlassPainter.AccentGreen);
        using (var fHead = new Font("Microsoft YaHei UI", 9.2f, FontStyle.Bold))
        using (var fBody = new Font("Microsoft YaHei UI", 8.8f))
        {
            TextRenderer.DrawText(g, "功能与模型分布", fHead, new Rectangle(22, 295, 240, 20),
                NeonGlassPainter.TextPrimary, TextFormatFlags.Left | TextFormatFlags.NoPrefix);

            string actLine = FormatTopMap(actionTotals, "暂无 API 调用记录");
            string modLine = FormatTopMap(modelTotals, "当前默认：" + AppConfig.ApiProvider + " (" + AppConfig.ApiModel + ")");
            TextRenderer.DrawText(g, "功能：" + actLine, fBody, new Rectangle(22, 316, Width - 36, 19),
                NeonGlassPainter.TextSecondary, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, "模型：" + modLine, fBody, new Rectangle(22, 336, Width - 36, 19),
                NeonGlassPainter.TextSecondary, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    static string FormatTopMap(Dictionary<string, int> map, string emptyFallback)
    {
        if (map == null || map.Count == 0) return emptyFallback;
        var list = new List<KeyValuePair<string, int>>(map);
        list.Sort((a, b) => b.Value.CompareTo(a.Value));
        var parts = new List<string>();
        for (int i = 0; i < Math.Min(list.Count, 5); i++)
        {
            parts.Add(string.Format(CultureInfo.InvariantCulture, "{0} ({1})", list[i].Key, list[i].Value));
        }
        return string.Join("   |   ", parts.ToArray());
    }
}

sealed class InsightsDashboard : Form
{
    Point _drag;
    string _activeTab = "usage";
    readonly List<NeonCapsuleButton> _tabButtons = new List<NeonCapsuleButton>();
    readonly Panel _contentHost = new Panel();
    readonly Label _titleLbl = new Label();
    readonly Label _subLbl = new Label();

    UsageChartPanel _usageChart;
    ListBox _historyList;
    TextBox _historyDetail;
    List<HistoryRecord> _historyItems = new List<HistoryRecord>();

    CheckBox _p1Check, _p2Check;
    TextBox _p1Label, _p2Label, _p1Inst, _p2Inst;
    Label _promptSavedLbl, _appearanceSavedLbl;

    string _editTheme, _editSize;
    int _editOpacity;
    bool _editAutoHide;

    public static void RunStandalone(string initialTab)
    {
        bool first;
        using (var m = new Mutex(true, "Local\\GeminiBallZhDashboard", out first))
        {
            if (!first)
            {
                MessageBox.Show("工作台窗口已经打开。", "Gemini 悬浮球");
                return;
            }
            Application.EnableVisualStyles();
            using (var form = new InsightsDashboard(initialTab, false))
            {
                Application.Run(form);
            }
        }
    }

    public static int RenderUiPreview(string outPath)
    {
        Application.EnableVisualStyles();
        using (var form = new InsightsDashboard("usage", true))
        using (var bmp = NeonGlassPainter.CaptureFormOffscreen(form))
        {
            int pad = 28;
            using (var canvas = new Bitmap(bmp.Width + pad * 2, bmp.Height + pad * 2))
            using (var g = Graphics.FromImage(canvas))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Color c1 = NeonGlassPainter.IsLightTheme ? Color.FromArgb(0xDF, 0xE7, 0xF2) : Color.FromArgb(0x09, 0x0D, 0x18);
                Color c2 = NeonGlassPainter.IsLightTheme ? Color.FromArgb(0xED, 0xF2, 0xF9) : Color.FromArgb(0x11, 0x1A, 0x2E);
                using (var bg = new LinearGradientBrush(new Point(0, 0), new Point(canvas.Width, canvas.Height), c1, c2))
                {
                    g.FillRectangle(bg, 0, 0, canvas.Width, canvas.Height);
                }
                using (var clip = NeonGlassPainter.RoundRect(new RectangleF(pad, pad, bmp.Width, bmp.Height), 16f))
                {
                    g.SetClip(clip); g.DrawImageUnscaled(bmp, pad, pad); g.ResetClip();
                }
                string dir = Path.GetDirectoryName(outPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                canvas.Save(outPath, System.Drawing.Imaging.ImageFormat.Png);
            }
        }
        return 0;
    }

    public InsightsDashboard(string initialTab, bool previewSample)
    {
        Text = "Gemini 悬浮球工作台";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        TopMost = true;
        DoubleBuffered = true;
        BackColor = NeonGlassPainter.BgTop;
        ForeColor = NeonGlassPainter.TextPrimary;
        Opacity = 0.97;
        ClientSize = new Size(700, 520);
        UpdateRoundRegion();

        MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) _drag = Point.Subtract(Cursor.Position, new Size(Location)); };
        MouseMove += (s, e) => { if (e.Button == MouseButtons.Left) Location = Point.Subtract(Cursor.Position, new Size(_drag)); };

        _titleLbl.SetBounds(44, 13, 300, 24);
        _titleLbl.Text = "Gemini 悬浮球工作台";
        _titleLbl.UseMnemonic = false;
        _titleLbl.BackColor = Color.Transparent;
        _titleLbl.Font = new Font("Microsoft YaHei UI", 11f, FontStyle.Bold);

        _subLbl.SetBounds(348, 15, 296, 20);
        _subLbl.TextAlign = ContentAlignment.MiddleRight;
        _subLbl.UseMnemonic = false;
        _subLbl.BackColor = Color.Transparent;
        _subLbl.Font = new Font("Microsoft YaHei UI", 8.5f);

        var closeBtn = new NeonCapsuleButton("x", "", false, true)
        {
            Left = Width - 44, Top = 11, Width = 28, Height = 26,
            Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Bold)
        };
        closeBtn.Click += (s, e) => Close();

        string[] tabIds = new[] { "usage", "history", "prompts", "appearance" };
        string[] tabNames = new[] { "Token 用量", "划词历史", "自定义指令", "外观风格" };
        int[] tabWidths = new[] { 108, 100, 112, 100 };
        int tx = 20;
        for (int i = 0; i < tabIds.Length; i++)
        {
            string tid = tabIds[i];
            int w = tabWidths[i];
            var tb = new NeonCapsuleButton(tabNames[i], "", false, false)
            {
                Left = tx, Top = 56, Width = w, Height = 30,
                Tag = tid,
                Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold)
            };
            tb.Click += (s, e) => SelectTab(tid, previewSample);
            _tabButtons.Add(tb);
            Controls.Add(tb);
            tx += w + 8;
        }

        _contentHost.SetBounds(20, 100, Width - 40, Height - 116);
        _contentHost.BackColor = Color.Transparent;

        Controls.Add(_titleLbl);
        Controls.Add(_subLbl);
        Controls.Add(closeBtn);
        Controls.Add(_contentHost);

        ApplyThemeColors();
        SelectTab(string.IsNullOrEmpty(initialTab) ? "usage" : initialTab, previewSample);
    }

    void ApplyThemeColors()
    {
        BackColor = NeonGlassPainter.BgTop;
        ForeColor = NeonGlassPainter.TextPrimary;
        _titleLbl.ForeColor = NeonGlassPainter.TextPrimary;
        _subLbl.ForeColor = NeonGlassPainter.TextSecondary;
        _subLbl.Text = string.Format(CultureInfo.InvariantCulture, "主题：{0}  |  目标语种：{1}",
            AppConfig.GetThemeDisplayName(), AppConfig.GetTargetDisplayName(AppConfig.TargetLang));
        Invalidate(true);
    }

    void UpdateRoundRegion()
    {
        using (var path = NeonGlassPainter.RoundRect(new RectangleF(0, 0, Width, Height), 16f))
        {
            var old = Region;
            Region = new Region(path);
            if (old != null) old.Dispose();
        }
    }

    protected override void OnResize(EventArgs e) { base.OnResize(e); UpdateRoundRegion(); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        NeonGlassPainter.PaintGlassSurface(e.Graphics, Width, Height, 16f);
        NeonGlassPainter.DrawMiniStar(e.Graphics, new RectangleF(18f, 14f, 19f, 19f));
        NeonGlassPainter.DrawDivider(e.Graphics, 16f, 46f, Width - 16f);
    }

    void SelectTab(string tabId, bool previewSample)
    {
        _activeTab = tabId;
        for (int i = 0; i < _tabButtons.Count; i++)
        {
            _tabButtons[i].Highlighted = string.Equals((string)_tabButtons[i].Tag, tabId, StringComparison.OrdinalIgnoreCase);
            _tabButtons[i].Invalidate();
        }
        while (_contentHost.Controls.Count > 0) _contentHost.Controls[0].Dispose();

        if (tabId == "history") BuildHistoryTab();
        else if (tabId == "prompts") BuildPromptsTab();
        else if (tabId == "appearance") BuildAppearanceTab();
        else BuildUsageTab(previewSample);
    }

    void BuildUsageTab(bool previewSample)
    {
        var days = AppConfig.LoadUsageDays();
        if (previewSample && days.Count == 0)
        {
            int[] sampleTok = new[] { 420, 780, 540, 1180, 910, 650, 1420 };
            int[] sampleCalls = new[] { 4, 7, 5, 11, 8, 6, 12 };
            for (int i = 0; i < 7; i++)
            {
                string dKey = DateTime.Now.AddDays(i - 6).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                int pt = (int)(sampleTok[i] * 0.42);
                int ot = sampleTok[i] - pt;
                days.Add(new DailyUsageSummary
                {
                    Date = dKey,
                    Calls = sampleCalls[i],
                    PromptTokens = pt,
                    OutputTokens = ot,
                    TotalTokens = sampleTok[i],
                    Actions = new Dictionary<string, int> { { "翻译", sampleCalls[i] / 2 }, { "解释", 2 }, { "纠错", 2 } },
                    Models = new Dictionary<string, int> { { AppConfig.ApiModel, sampleCalls[i] } }
                });
            }
        }

        _usageChart = new UsageChartPanel { Left = 0, Top = 0, Width = _contentHost.Width, Height = 366, Days = days };
        var hintLbl = new Label { Left = 2, Top = 374, Width = _contentHost.Width - 110, Height = 22, Text = "统计数据仅保存在程序同目录的 usage-stats.json 中。", UseMnemonic = false, BackColor = Color.Transparent, ForeColor = NeonGlassPainter.TextSecondary, Font = new Font("Microsoft YaHei UI", 8.2f) };
        var refreshBtn = new NeonCapsuleButton("刷新", "", false, false) { Left = _contentHost.Width - 94, Top = 370, Width = 94, Height = 28 };
        refreshBtn.Click += (s, e) => { _usageChart.Days = AppConfig.LoadUsageDays(); _usageChart.Invalidate(); };
        _contentHost.Controls.Add(_usageChart);
        _contentHost.Controls.Add(hintLbl);
        _contentHost.Controls.Add(refreshBtn);
    }

    void BuildHistoryTab()
    {
        _historyItems = AppConfig.LoadHistory();
        _historyList = new ListBox
        {
            Left = 0, Top = 0, Width = _contentHost.Width, Height = 220,
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = 32,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = NeonGlassPainter.CardBg,
            ForeColor = NeonGlassPainter.TextPrimary,
            Font = new Font("Microsoft YaHei UI", 9f)
        };
        _historyList.DrawItem += (s, e) =>
        {
            if (e.Index < 0 || e.Index >= _historyItems.Count) return;
            var rec = _historyItems[e.Index];
            bool sel = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Color bg = sel ? NeonGlassPainter.HighlightFill : NeonGlassPainter.CardBg;
            Color fg = sel ? Color.White : NeonGlassPainter.TextPrimary;
            using (var br = new SolidBrush(bg)) e.Graphics.FillRectangle(br, e.Bounds);
            string line = string.Format(CultureInfo.InvariantCulture, "[{0}]  {1}  -  {2}",
                rec.Action, rec.Timestamp, (rec.Source ?? "").Replace("\r", " ").Replace("\n", " "));
            TextRenderer.DrawText(e.Graphics, line, _historyList.Font, new Rectangle(e.Bounds.X + 8, e.Bounds.Y + 6, e.Bounds.Width - 16, 20),
                fg, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        };
        for (int i = 0; i < _historyItems.Count; i++) _historyList.Items.Add(_historyItems[i].Source ?? "");

        _historyDetail = new TextBox
        {
            Left = 0, Top = 230, Width = _contentHost.Width, Height = 128,
            Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = NeonGlassPainter.InputBg,
            ForeColor = NeonGlassPainter.TextPrimary,
            Font = new Font("Microsoft YaHei UI", 9.5f),
            Text = _historyItems.Count == 0 ? "暂无划词历史记录。划选网页或文档中的文本并点击翻译、解释、总结、润色或自定义指令后将显示在这里。" : ""
        };
        _historyList.SelectedIndexChanged += (s, e) =>
        {
            int idx = _historyList.SelectedIndex;
            if (idx >= 0 && idx < _historyItems.Count)
            {
                var r = _historyItems[idx];
                _historyDetail.Text = string.Format(CultureInfo.InvariantCulture, "原文：\r\n{0}\r\n\r\n处理结果（{1}）：\r\n{2}", r.Source, r.Action, r.Result);
            }
        };
        if (_historyItems.Count > 0) _historyList.SelectedIndex = 0;

        var copyBtn = new NeonCapsuleButton("复制结果", "", true, false) { Left = _contentHost.Width - 116, Top = 368, Width = 116, Height = 30 };
        copyBtn.Click += (s, e) =>
        {
            int idx = _historyList.SelectedIndex;
            if (idx >= 0 && idx < _historyItems.Count)
            {
                try { Clipboard.SetText(_historyItems[idx].Result ?? ""); copyBtn.Text = "已复制"; copyBtn.Invalidate(); } catch { }
            }
        };
        var clearBtn = new NeonCapsuleButton("清空记录", "", false, true) { Left = 0, Top = 368, Width = 114, Height = 30 };
        clearBtn.Click += (s, e) =>
        {
            AppConfig.ClearHistory();
            _historyItems.Clear();
            _historyList.Items.Clear();
            _historyDetail.Text = "历史记录已清空。";
        };
        _contentHost.Controls.AddRange(new Control[] { _historyList, _historyDetail, copyBtn, clearBtn });
    }

    void BuildPromptsTab()
    {
        var prompts = AppConfig.LoadCustomPrompts();
        var info = new Label
        {
            Left = 0, Top = 0, Width = _contentHost.Width, Height = 20,
            Text = "已启用的自定义指令将直接显示在划词浮条右侧（翻译 / 解释 / 总结 / 润色旁）。",
            UseMnemonic = false, BackColor = Color.Transparent, ForeColor = NeonGlassPainter.TextSecondary, Font = new Font("Microsoft YaHei UI", 8.8f)
        };

        _p1Check = new CheckBox { Left = 0, Top = 30, Width = 140, Height = 22, Text = "启用槽位 1", Checked = prompts[0].Enabled, BackColor = Color.Transparent, ForeColor = NeonGlassPainter.TextPrimary, Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold) };
        _p1Label = new TextBox { Left = 148, Top = 30, Width = 180, Height = 22, MaxLength = 14, BackColor = NeonGlassPainter.InputBg, ForeColor = NeonGlassPainter.TextPrimary, BorderStyle = BorderStyle.FixedSingle, Text = prompts[0].Label, Font = new Font("Microsoft YaHei UI", 9f) };
        _p1Inst = new TextBox { Left = 0, Top = 58, Width = _contentHost.Width, Height = 96, Multiline = true, ScrollBars = ScrollBars.Vertical, BackColor = NeonGlassPainter.InputBg, ForeColor = NeonGlassPainter.TextPrimary, BorderStyle = BorderStyle.FixedSingle, Text = prompts[0].Instruction, Font = new Font("Microsoft YaHei UI", 9f) };

        _p2Check = new CheckBox { Left = 0, Top = 172, Width = 140, Height = 22, Text = "启用槽位 2", Checked = prompts[1].Enabled, BackColor = Color.Transparent, ForeColor = NeonGlassPainter.TextPrimary, Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold) };
        _p2Label = new TextBox { Left = 148, Top = 172, Width = 180, Height = 22, MaxLength = 14, BackColor = NeonGlassPainter.InputBg, ForeColor = NeonGlassPainter.TextPrimary, BorderStyle = BorderStyle.FixedSingle, Text = prompts[1].Label, Font = new Font("Microsoft YaHei UI", 9f) };
        _p2Inst = new TextBox { Left = 0, Top = 200, Width = _contentHost.Width, Height = 96, Multiline = true, ScrollBars = ScrollBars.Vertical, BackColor = NeonGlassPainter.InputBg, ForeColor = NeonGlassPainter.TextPrimary, BorderStyle = BorderStyle.FixedSingle, Text = prompts[1].Instruction, Font = new Font("Microsoft YaHei UI", 9f) };

        _promptSavedLbl = new Label { Left = 140, Top = 368, Width = 280, Height = 28, TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.Transparent, ForeColor = NeonGlassPainter.AccentGreen, Font = new Font("Microsoft YaHei UI", 9f) };

        var resetBtn = new NeonCapsuleButton("恢复默认", "", false, false) { Left = 0, Top = 364, Width = 122, Height = 32 };
        resetBtn.Click += (s, e) =>
        {
            var defs = AppConfig.GetDefaultCustomPrompts();
            _p1Check.Checked = defs[0].Enabled; _p1Label.Text = defs[0].Label; _p1Inst.Text = defs[0].Instruction;
            _p2Check.Checked = defs[1].Enabled; _p2Label.Text = defs[1].Label; _p2Inst.Text = defs[1].Instruction;
            AppConfig.SaveCustomPrompts(defs);
            _promptSavedLbl.Text = "已恢复默认指令。";
        };

        var saveBtn = new NeonCapsuleButton("保存指令", "", true, false) { Left = _contentHost.Width - 130, Top = 364, Width = 130, Height = 32 };
        saveBtn.Click += (s, e) =>
        {
            var items = new List<CustomPromptItem>
            {
                new CustomPromptItem { Id = "custom_1", Label = string.IsNullOrWhiteSpace(_p1Label.Text) ? "指令 1" : _p1Label.Text.Trim(), Instruction = _p1Inst.Text.Trim(), Enabled = _p1Check.Checked },
                new CustomPromptItem { Id = "custom_2", Label = string.IsNullOrWhiteSpace(_p2Label.Text) ? "指令 2" : _p2Label.Text.Trim(), Instruction = _p2Inst.Text.Trim(), Enabled = _p2Check.Checked }
            };
            AppConfig.SaveCustomPrompts(items);
            _promptSavedLbl.Text = "已保存，下次划词立即生效。";
        };

        _contentHost.Controls.AddRange(new Control[] { info, _p1Check, _p1Label, _p1Inst, _p2Check, _p2Label, _p2Inst, _promptSavedLbl, resetBtn, saveBtn });
    }

    void BuildAppearanceTab()
    {
        AppConfig.Reload();
        _editTheme = AppConfig.ThemeId;
        _editSize = AppConfig.OrbSize;
        _editOpacity = AppConfig.IdleOpacity;
        _editAutoHide = AppConfig.EdgeAutoHide;

        var lbl1 = new Label { Left = 0, Top = 4, Width = 300, Height = 20, Text = "外观主题", BackColor = Color.Transparent, ForeColor = NeonGlassPainter.TextSecondary, Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold) };
        string[] tIds = new[] { "rainbow", "glacier", "obsidian", "light" };
        string[] tNames = new[] { "彩虹霓虹", "冰川蓝", "曜石极简", "浅色磨砂" };
        var tBtns = new NeonCapsuleButton[4];
        int tx = 0;
        for (int i = 0; i < 4; i++)
        {
            int idx = i;
            int w = 122;
            var b = new NeonCapsuleButton(tNames[i], "", tIds[i] == _editTheme, false) { Left = tx, Top = 30, Width = w, Height = 34, Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold) };
            b.Click += (s, e) => { _editTheme = tIds[idx]; for (int j = 0; j < 4; j++) { tBtns[j].Highlighted = (j == idx); tBtns[j].Invalidate(); } };
            tBtns[i] = b; _contentHost.Controls.Add(b); tx += w + 12;
        }

        var lbl2 = new Label { Left = 0, Top = 84, Width = 300, Height = 20, Text = "悬浮球尺寸", BackColor = Color.Transparent, ForeColor = NeonGlassPainter.TextSecondary, Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold) };
        string[] sIds = new[] { "small", "medium", "large" };
        string[] sNames = new[] { "小号 (56px)", "中号 (68px)", "大号 (82px)" };
        var sBtns = new NeonCapsuleButton[3];
        int sx = 0;
        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            var b = new NeonCapsuleButton(sNames[i], "", sIds[i] == _editSize, false) { Left = sx, Top = 110, Width = 136, Height = 34, Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold) };
            b.Click += (s, e) => { _editSize = sIds[idx]; for (int j = 0; j < 3; j++) { sBtns[j].Highlighted = (j == idx); sBtns[j].Invalidate(); } };
            sBtns[i] = b; _contentHost.Controls.Add(b); sx += 146;
        }

        var lbl3 = new Label { Left = 0, Top = 164, Width = 300, Height = 20, Text = "空闲透明度", BackColor = Color.Transparent, ForeColor = NeonGlassPainter.TextSecondary, Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold) };
        int[] oVals = new[] { 60, 80, 100 };
        string[] oNames = new[] { "60% 轻透", "80% 均衡", "100% 清晰" };
        var oBtns = new NeonCapsuleButton[3];
        int ox = 0;
        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            var b = new NeonCapsuleButton(oNames[i], "", oVals[i] == _editOpacity, false) { Left = ox, Top = 190, Width = 136, Height = 34, Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold) };
            b.Click += (s, e) => { _editOpacity = oVals[idx]; for (int j = 0; j < 3; j++) { oBtns[j].Highlighted = (j == idx); oBtns[j].Invalidate(); } };
            oBtns[i] = b; _contentHost.Controls.Add(b); ox += 146;
        }

        var lbl4 = new Label { Left = 0, Top = 244, Width = 460, Height = 20, Text = "屏幕边缘吸附与自动半隐藏（鼠标移入滑出）", BackColor = Color.Transparent, ForeColor = NeonGlassPainter.TextSecondary, Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold) };
        var ahOff = new NeonCapsuleButton("保持常显", "", !_editAutoHide, false) { Left = 0, Top = 270, Width = 150, Height = 34, Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold) };
        var ahOn = new NeonCapsuleButton("靠边自动半隐藏", "", _editAutoHide, false) { Left = 162, Top = 270, Width = 180, Height = 34, Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold) };
        ahOff.Click += (s, e) => { _editAutoHide = false; ahOff.Highlighted = true; ahOn.Highlighted = false; ahOff.Invalidate(); ahOn.Invalidate(); };
        ahOn.Click += (s, e) => { _editAutoHide = true; ahOff.Highlighted = false; ahOn.Highlighted = true; ahOff.Invalidate(); ahOn.Invalidate(); };

        _appearanceSavedLbl = new Label { Left = 0, Top = 368, Width = 380, Height = 28, TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.Transparent, ForeColor = NeonGlassPainter.AccentGreen, Font = new Font("Microsoft YaHei UI", 9f) };
        var applyBtn = new NeonCapsuleButton("保存并应用", "", true, false) { Left = _contentHost.Width - 134, Top = 364, Width = 134, Height = 32 };
        applyBtn.Click += (s, e) =>
        {
            AppConfig.SetTheme(_editTheme);
            AppConfig.SetOrbSize(_editSize);
            AppConfig.SetIdleOpacity(_editOpacity);
            AppConfig.SetEdgeAutoHide(_editAutoHide);
            AppConfig.SaveSettings(null, null, null);
            ApplyThemeColors();
            SelectTab("appearance", false);
            _appearanceSavedLbl.Text = "已应用！悬浮球与弹窗风格已实时同步。";
        };

        _contentHost.Controls.AddRange(new Control[] { lbl1, lbl2, lbl3, lbl4, ahOff, ahOn, _appearanceSavedLbl, applyBtn });
    }
}
