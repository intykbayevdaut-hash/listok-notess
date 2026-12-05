using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

public static class TypingSoundEngine
{
    [DllImport("winmm.dll", SetLastError = true)]
    static extern bool PlaySound(IntPtr pszSound, IntPtr hmod, uint fdwSound);

    const uint SND_ASYNC = 0x0001;
    const uint SND_NODEFAULT = 0x0002;
    const uint SND_MEMORY = 0x0004;

    static readonly object Sync = new object();
    static bool initialized;
    static GCHandle hSoftKey, hSoftEnter, hTypeKey, hTypeEnter, hPop;
    static byte[] bSoftKey, bSoftEnter, bTypeKey, bTypeEnter, bPop;

    static void EnsureInit()
    {
        if (initialized) return;
        lock (Sync)
        {
            if (initialized) return;
            bSoftKey = BuildSoftKey(false);
            bSoftEnter = BuildSoftKey(true);
            bTypeKey = BuildTypewriterKey();
            bTypeEnter = BuildTypewriterReturn();
            bPop = BuildPop();

            hSoftKey = GCHandle.Alloc(bSoftKey, GCHandleType.Pinned);
            hSoftEnter = GCHandle.Alloc(bSoftEnter, GCHandleType.Pinned);
            hTypeKey = GCHandle.Alloc(bTypeKey, GCHandleType.Pinned);
            hTypeEnter = GCHandle.Alloc(bTypeEnter, GCHandleType.Pinned);
            hPop = GCHandle.Alloc(bPop, GCHandleType.Pinned);
            initialized = true;
        }
    }

    public static void PlayKey(string mode, bool isEnter)
    {
        if (string.IsNullOrEmpty(mode) || mode == "off") return;
        try
        {
            EnsureInit();
            IntPtr ptr;
            if (mode == "typewriter")
                ptr = isEnter ? hTypeEnter.AddrOfPinnedObject() : hTypeKey.AddrOfPinnedObject();
            else
                ptr = isEnter ? hSoftEnter.AddrOfPinnedObject() : hSoftKey.AddrOfPinnedObject();
            PlaySound(ptr, IntPtr.Zero, SND_MEMORY | SND_ASYNC | SND_NODEFAULT);
        }
        catch { }
    }

    public static void PlayPop(string mode)
    {
        if (string.IsNullOrEmpty(mode) || mode == "off") return;
        try
        {
            EnsureInit();
            PlaySound(hPop.AddrOfPinnedObject(), IntPtr.Zero, SND_MEMORY | SND_ASYNC | SND_NODEFAULT);
        }
        catch { }
    }

    public static int GetBufferBytes(string kind)
    {
        EnsureInit();
        if (kind == "soft") return bSoftKey.Length;
        if (kind == "typewriter") return bTypeKey.Length;
        if (kind == "typewriter-enter") return bTypeEnter.Length;
        if (kind == "pop") return bPop.Length;
        return bSoftEnter.Length;
    }

    static byte[] BuildSoftKey(bool enter)
    {
        int rate = 44100;
        int samples = enter ? (int)(rate * 0.028) : (int)(rate * 0.018);
        short[] pcm = new short[samples];
        double f0 = enter ? 145.0 : 210.0;
        double f1 = enter ? 82.0 : 120.0;
        uint rng = 2463534242u;
        for (int i = 0; i < samples; i++)
        {
            double t = (double)i / rate;
            double env = Math.Exp(-t * (enter ? 140.0 : 210.0));
            double attack = Math.Min(1.0, i / 12.0);
            double freq = f1 + (f0 - f1) * Math.Exp(-t * 180.0);
            double body = Math.Sin(2.0 * Math.PI * freq * t);
            rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
            double noise = ((rng & 0xFFFF) / 32768.0 - 1.0) * Math.Exp(-t * 520.0) * 0.25;
            double val = (body * 0.72 + noise) * env * attack * 0.38;
            pcm[i] = (short)Math.Max(-32767, Math.Min(32767, (int)(val * 32767.0)));
        }
        return WrapWav(pcm, rate);
    }

    static byte[] BuildTypewriterKey()
    {
        int rate = 44100;
        int samples = (int)(rate * 0.025);
        short[] pcm = new short[samples];
        uint rng = 1357924681u;
        for (int i = 0; i < samples; i++)
        {
            double t = (double)i / rate;
            double clickEnv = Math.Exp(-t * 420.0);
            double thumpEnv = Math.Exp(-t * 170.0);
            rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
            double noise = ((rng & 0xFFFF) / 32768.0 - 1.0) * clickEnv * 0.55;
            double strike = Math.Sin(2.0 * Math.PI * 1650.0 * t) * Math.Exp(-t * 480.0) * 0.35;
            double thump = Math.Sin(2.0 * Math.PI * 190.0 * t) * thumpEnv * 0.50;
            double val = (noise + strike + thump) * 0.42;
            pcm[i] = (short)Math.Max(-32767, Math.Min(32767, (int)(val * 32767.0)));
        }
        return WrapWav(pcm, rate);
    }

    static byte[] BuildTypewriterReturn()
    {
        int rate = 44100;
        int samples = (int)(rate * 0.140);
        short[] pcm = new short[samples];
        for (int i = 0; i < samples; i++)
        {
            double t = (double)i / rate;
            double attack = Math.Min(1.0, i / 20.0);
            double bell = Math.Sin(2.0 * Math.PI * 1980.0 * t) * Math.Exp(-t * 24.0) * 0.40
                        + Math.Sin(2.0 * Math.PI * 2970.0 * t) * Math.Exp(-t * 36.0) * 0.16;
            double mech = Math.Sin(2.0 * Math.PI * 160.0 * t) * Math.Exp(-t * 140.0) * 0.35;
            double val = (bell + mech) * attack * 0.42;
            pcm[i] = (short)Math.Max(-32767, Math.Min(32767, (int)(val * 32767.0)));
        }
        return WrapWav(pcm, rate);
    }

    static byte[] BuildPop()
    {
        int rate = 44100;
        int samples = (int)(rate * 0.022);
        short[] pcm = new short[samples];
        for (int i = 0; i < samples; i++)
        {
            double t = (double)i / rate;
            double env = Math.Exp(-t * 200.0) * Math.Min(1.0, i / 10.0);
            double freq = 520.0 + 380.0 * Math.Exp(-t * 240.0);
            double val = Math.Sin(2.0 * Math.PI * freq * t) * env * 0.32;
            pcm[i] = (short)Math.Max(-32767, Math.Min(32767, (int)(val * 32767.0)));
        }
        return WrapWav(pcm, rate);
    }

    static byte[] WrapWav(short[] pcm, int sampleRate)
    {
        int dataBytes = pcm.Length * 2;
        byte[] wav = new byte[44 + dataBytes];
        using (var ms = new MemoryStream(wav))
        using (var bw = new BinaryWriter(ms))
        {
            bw.Write(Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + dataBytes);
            bw.Write(Encoding.ASCII.GetBytes("WAVE"));
            bw.Write(Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16);
            bw.Write((short)1);
            bw.Write((short)1);
            bw.Write(sampleRate);
            bw.Write(sampleRate * 2);
            bw.Write((short)2);
            bw.Write((short)16);
            bw.Write(Encoding.ASCII.GetBytes("data"));
            bw.Write(dataBytes);
            for (int i = 0; i < pcm.Length; i++) bw.Write(pcm[i]);
        }
        return wav;
    }
}

public static class MathEvaluator
{
    public static bool TryExtractAndEvaluate(string lineBeforeCaret, out string formattedResult, out bool needsLeadingSpace)
    {
        formattedResult = null;
        needsLeadingSpace = false;
        if (string.IsNullOrWhiteSpace(lineBeforeCaret)) return false;

        int end = lineBeforeCaret.Length;
        while (end > 0 && char.IsWhiteSpace(lineBeforeCaret[end - 1])) end--;
        if (end == 0) return false;
        needsLeadingSpace = end == lineBeforeCaret.Length;

        int start = end;
        bool hasDigit = false;
        bool hasBinaryOrPct = false;
        bool usesComma = false;

        while (start > 0)
        {
            char c = lineBeforeCaret[start - 1];
            if (c >= '0' && c <= '9') { hasDigit = true; start--; continue; }
            if (c == '.' || c == ',') { if (c == ',') usesComma = true; start--; continue; }
            if (c == '+' || c == '-' || c == '*' || c == '/' || c == '^' || c == '%' || c == '×' || c == '÷' || c == '−')
            {
                if (hasDigit || c == '%') hasBinaryOrPct = true;
                start--;
                continue;
            }
            if (c == '(' || c == ')' || c == ' ') { start--; continue; }
            break;
        }

        while (start < end && lineBeforeCaret[start] == ' ') start++;
        if (!hasDigit || !hasBinaryOrPct || start >= end) return false;
        if (start > 0 && char.IsLetter(lineBeforeCaret[start - 1])) return false;

        char first = lineBeforeCaret[start];
        if (first == '+' || first == '*' || first == '/' || first == '^' || first == '×' || first == '÷' || first == '%') return false;

        string expr = lineBeforeCaret.Substring(start, end - start);
        if (expr.Trim().Length == 0) return false;

        double value;
        if (!Evaluate(expr, out value)) return false;
        if (double.IsNaN(value) || double.IsInfinity(value)) return false;

        double rounded = Math.Round(value, 8);
        if (Math.Abs(rounded) < 1e-12) rounded = 0.0;
        string s = rounded.ToString("0.######", CultureInfo.InvariantCulture);
        if (usesComma) s = s.Replace('.', ',');
        formattedResult = s;
        return true;
    }

    static bool Evaluate(string raw, out double result)
    {
        result = 0;
        string s = raw.Replace('×', '*').Replace('÷', '/').Replace('−', '-').Replace(',', '.');
        int pos = 0;
        bool isPct;
        if (!ParseExpr(s, ref pos, out result, out isPct)) return false;
        SkipSpaces(s, ref pos);
        if (pos != s.Length) return false;
        if (isPct) result /= 100.0;
        return true;
    }

    static void SkipSpaces(string s, ref int pos)
    {
        while (pos < s.Length && s[pos] == ' ') pos++;
    }

    static bool ParseExpr(string s, ref int pos, out double val, out bool isPct)
    {
        if (!ParseTerm(s, ref pos, out val, out isPct)) return false;
        while (true)
        {
            SkipSpaces(s, ref pos);
            if (pos >= s.Length) break;
            char op = s[pos];
            if (op != '+' && op != '-') break;
            pos++;
            double right;
            bool rightPct;
            if (!ParseTerm(s, ref pos, out right, out rightPct)) return false;
            if (isPct) { val /= 100.0; isPct = false; }
            if (rightPct) right = val * (right / 100.0);
            val = op == '+' ? val + right : val - right;
        }
        return true;
    }

    static bool ParseTerm(string s, ref int pos, out double val, out bool isPct)
    {
        if (!ParsePower(s, ref pos, out val, out isPct)) return false;
        while (true)
        {
            SkipSpaces(s, ref pos);
            if (pos >= s.Length) break;
            char op = s[pos];
            if (op != '*' && op != '/') break;
            pos++;
            double right;
            bool rightPct;
            if (!ParsePower(s, ref pos, out right, out rightPct)) return false;
            if (isPct) { val /= 100.0; isPct = false; }
            if (rightPct) right /= 100.0;
            if (op == '*') val *= right;
            else
            {
                if (Math.Abs(right) < 1e-15) return false;
                val /= right;
            }
        }
        return true;
    }

    static bool ParsePower(string s, ref int pos, out double val, out bool isPct)
    {
        if (!ParseUnary(s, ref pos, out val, out isPct)) return false;
        SkipSpaces(s, ref pos);
        if (pos < s.Length && s[pos] == '^')
        {
            pos++;
            double exp;
            bool expPct;
            if (!ParsePower(s, ref pos, out exp, out expPct)) return false;
            if (isPct) { val /= 100.0; isPct = false; }
            if (expPct) exp /= 100.0;
            val = Math.Pow(val, exp);
        }
        return true;
    }

    static bool ParseUnary(string s, ref int pos, out double val, out bool isPct)
    {
        SkipSpaces(s, ref pos);
        if (pos < s.Length && (s[pos] == '+' || s[pos] == '-'))
        {
            bool neg = s[pos] == '-';
            pos++;
            if (!ParseUnary(s, ref pos, out val, out isPct)) return false;
            if (neg) val = -val;
            return true;
        }
        return ParsePrimary(s, ref pos, out val, out isPct);
    }

    static bool ParsePrimary(string s, ref int pos, out double val, out bool isPct)
    {
        val = 0;
        isPct = false;
        SkipSpaces(s, ref pos);
        if (pos >= s.Length) return false;

        if (s[pos] == '(')
        {
            pos++;
            bool innerPct;
            if (!ParseExpr(s, ref pos, out val, out innerPct)) return false;
            if (innerPct) val /= 100.0;
            SkipSpaces(s, ref pos);
            if (pos >= s.Length || s[pos] != ')') return false;
            pos++;
        }
        else
        {
            int start = pos;
            bool seenDot = false;
            bool seenDigit = false;
            while (pos < s.Length)
            {
                char c = s[pos];
                if (c >= '0' && c <= '9') { seenDigit = true; pos++; }
                else if (c == '.' && !seenDot) { seenDot = true; pos++; }
                else break;
            }
            if (!seenDigit) return false;
            if (!double.TryParse(s.Substring(start, pos - start), NumberStyles.Float, CultureInfo.InvariantCulture, out val))
                return false;
        }

        SkipSpaces(s, ref pos);
        if (pos < s.Length && s[pos] == '%')
        {
            pos++;
            isPct = true;
        }
        return true;
    }
}

public static class RtfTableBuilder
{
    public static string BuildTableRtf(int rows, int cols, int totalWidthTwips, bool withHeader, string fontFamily, float fontPt)
    {
        rows = Math.Max(1, Math.Min(20, rows));
        cols = Math.Max(1, Math.Min(8, cols));
        int colW = Math.Max(1100, totalWidthTwips / cols);
        int fsHalf = Math.Max(16, (int)Math.Round(fontPt * 2f));

        var sb = new StringBuilder();
        sb.Append(@"{\rtf1\ansi\ansicpg1251\deff0");
        sb.Append(@"{\fonttbl{\f0\fnil\fcharset204 ").Append(EscapeRtfAscii(fontFamily)).Append(";}}");
        sb.Append(@"{\colortbl ;\red132\green135\blue142;}");

        for (int r = 0; r < rows; r++)
        {
            sb.Append(@"\trowd\trgaph108\trleft0");
            for (int c = 1; c <= cols; c++)
            {
                sb.Append(@"\clbrdrt\brdrs\brdrw10\brdrcf1");
                sb.Append(@"\clbrdrl\brdrs\brdrw10\brdrcf1");
                sb.Append(@"\clbrdrb\brdrs\brdrw10\brdrcf1");
                sb.Append(@"\clbrdrr\brdrs\brdrw10\brdrcf1");
                sb.Append(@"\cellx").Append(c * colW);
            }
            for (int c = 0; c < cols; c++)
            {
                sb.Append(@"\pard\intbl\cf0\f0\fs").Append(fsHalf);
                if (withHeader && r == 0)
                {
                    sb.Append(@"\b ");
                    AppendRtfText(sb, "Колонка " + (c + 1));
                    sb.Append(@"\b0");
                }
                else
                {
                    sb.Append(" ");
                }
                sb.Append(@"\cell");
            }
            sb.Append(@"\row");
        }
        sb.Append(@"\pard\cf0\f0\fs").Append(fsHalf).Append(@"\par}");
        return sb.ToString();
    }

    static string EscapeRtfAscii(string s)
    {
        if (string.IsNullOrEmpty(s)) return "Segoe UI";
        return s.Replace(@"\", @"\\").Replace("{", @"\{").Replace("}", @"\}");
    }

    static void AppendRtfText(StringBuilder sb, string text)
    {
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c == '\\' || c == '{' || c == '}') sb.Append('\\').Append(c);
            else if (c >= 32 && c < 127) sb.Append(c);
            else sb.Append(@"\u").Append((int)c).Append('?');
        }
    }
}

public partial class LeafletNotesForm
{
    readonly Timer CopyFeedbackTimer = new Timer();
    Form QuickNoteForm;

    void CopyAllNote()
    {
        var n = CurrentNote();
        if (n == null || IsNoteCurrentlyLocked(n)) return;
        SaveBeforeSwitch();
        string full = (string.IsNullOrWhiteSpace(n.Title) ? "" : n.Title.Trim() + Environment.NewLine + Environment.NewLine) + (n.Body ?? "");
        if (string.IsNullOrEmpty(full)) full = DisplayTitle(n);
        try { Clipboard.SetText(full); }
        catch { return; }

        TypingSoundEngine.PlayPop(Data.SoundMode);
        SaveLabel.Text = "Вся заметка скопирована";
        if (CopyAllBtn != null)
        {
            CopyAllBtn.Icon = IconKind.Check;
            CopyAllBtn.Active = true;
            CopyAllBtn.Invalidate();
            CopyFeedbackTimer.Stop();
            CopyFeedbackTimer.Interval = 1400;
            CopyFeedbackTimer.Tick -= OnCopyFeedbackTick;
            CopyFeedbackTimer.Tick += OnCopyFeedbackTick;
            CopyFeedbackTimer.Start();
        }
    }

    void OnCopyFeedbackTick(object sender, EventArgs e)
    {
        CopyFeedbackTimer.Stop();
        if (CopyAllBtn != null && !IsDisposed)
        {
            CopyAllBtn.Icon = IconKind.Copy;
            CopyAllBtn.Active = false;
            CopyAllBtn.Invalidate();
        }
    }

    void ShowCopyMenu()
    {
        var n = CurrentNote();
        if (n == null || IsNoteCurrentlyLocked(n)) return;
        var menu = MakeMenu();
        AddMenuItem(menu.Items, "Скопировать всё (текст)   Ctrl+Shift+C", CopyAllNote);
        AddMenuItem(menu.Items, "Скопировать как Markdown", delegate { CopyNoteAsMarkdown(n); TypingSoundEngine.PlayPop(Data.SoundMode); });
        AddMenuItem(menu.Items, "Скопировать только текст (без заголовка)", delegate
        {
            SaveBeforeSwitch();
            try { Clipboard.SetText(n.Body ?? ""); } catch { return; }
            TypingSoundEngine.PlayPop(Data.SoundMode);
            SaveLabel.Text = "Текст заметки скопирован";
        });
        menu.Show(CopyAllBtn, new Point(CopyAllBtn.Width, CopyAllBtn.Height), ToolStripDropDownDirection.BelowLeft);
    }

    void ShowTableMenu()
    {
        if (BodyBox.ReadOnly) return;
        var menu = MakeMenu();
        AddMenuItem(menu.Items, "Таблица 2 × 3 (с заголовком)", delegate { InsertTable(3, 2, true); });
        AddMenuItem(menu.Items, "Таблица 3 × 3 (с заголовком)", delegate { InsertTable(3, 3, true); });
        AddMenuItem(menu.Items, "Таблица 4 × 4 (с заголовком)", delegate { InsertTable(4, 4, true); });
        menu.Items.Add(new ToolStripSeparator());
        AddMenuItem(menu.Items, "Простая сетка 3 × 3", delegate { InsertTable(3, 3, false); });
        AddMenuItem(menu.Items, "Свой размер…", PromptCustomTable);
        Control anchor = TableBtn != null && TableBtn.Visible ? (Control)TableBtn : (Control)FormatBtn;
        menu.Show(anchor, new Point(0, anchor.Height));
    }

    void InsertTable(int rows, int cols, bool withHeader)
    {
        if (BodyBox.ReadOnly) return;
        int twips = 9000;
        try
        {
            using (var g = BodyBox.CreateGraphics())
            {
                int usablePx = Math.Max(360, BodyBox.ClientSize.Width - 28);
                twips = (int)(usablePx * 1440.0 / Math.Max(96f, g.DpiX));
            }
        }
        catch { }
        float pt = 12f * Data.FontScale / 100f;
        string rtf = RtfTableBuilder.BuildTableRtf(rows, cols, twips, withHeader, AppFonts.BodyFamily(Data.FontChoice), pt);
        int pos = BodyBox.SelectionStart;
        if (pos > 0 && BodyBox.Text[pos - 1] != '\n')
        {
            BodyBox.SelectedText = "\n";
        }
        BodyBox.SelectedRtf = rtf;
        BodyBox.Focus();
        TypingSoundEngine.PlayPop(Data.SoundMode);
        ScheduleSave();
    }

    void PromptCustomTable()
    {
        using (var d = new Form
        {
            Text = "Вставить таблицу",
            FormBorderStyle = FormBorderStyle.FixedDialog,
            ClientSize = new Size(310, 175),
            StartPosition = FormStartPosition.CenterParent,
            MinimizeBox = false,
            MaximizeBox = false,
            ShowInTaskbar = false,
            BackColor = Palette.EditorBg,
            ForeColor = Palette.TextPrimary,
            Font = UiFont
        })
        {
            NativeWindowHelper.ApplyDarkTitleBar(d.Handle, Palette.Dark);
            var lRows = new Label { Text = "Строк:", Location = new Point(20, 22), Size = new Size(90, 22), ForeColor = Palette.TextSecondary };
            var nRows = new NumericUpDown { Minimum = 1, Maximum = 20, Value = 3, Location = new Point(120, 19), Size = new Size(70, 24), BackColor = Palette.InputBg, ForeColor = Palette.TextPrimary };
            var lCols = new Label { Text = "Столбцов:", Location = new Point(20, 56), Size = new Size(90, 22), ForeColor = Palette.TextSecondary };
            var nCols = new NumericUpDown { Minimum = 1, Maximum = 8, Value = 3, Location = new Point(120, 53), Size = new Size(70, 24), BackColor = Palette.InputBg, ForeColor = Palette.TextPrimary };
            var chkHeader = new CheckBox { Text = "Строка заголовка", Checked = true, Location = new Point(20, 90), Size = new Size(200, 22), ForeColor = Palette.TextPrimary };

            var ok = new IconButton
            {
                Text = "Вставить",
                Location = new Point(192, 126),
                Size = new Size(96, 32),
                Radius = 7,
                Font = UiSemiFont,
                DialogResult = DialogResult.OK,
                NormalBack = Palette.Accent,
                HoverBack = Palette.AccentHover,
                ForeColor = Palette.Dark ? Color.FromArgb(28, 24, 12) : Color.White,
                IconColor = Palette.Dark ? Color.FromArgb(28, 24, 12) : Color.White
            };
            var cancel = new IconButton
            {
                Text = "Отмена",
                Location = new Point(98, 126),
                Size = new Size(84, 32),
                Radius = 7,
                DialogResult = DialogResult.Cancel,
                NormalBack = Palette.CardBg,
                HoverBack = Palette.SidebarSelected,
                ForeColor = Palette.TextPrimary,
                IconColor = Palette.TextPrimary
            };

            d.Controls.AddRange(new Control[] { lRows, nRows, lCols, nCols, chkHeader, cancel, ok });
            d.AcceptButton = ok;
            d.CancelButton = cancel;
            if (d.ShowDialog(this) == DialogResult.OK)
                InsertTable((int)nRows.Value, (int)nCols.Value, chkHeader.Checked);
        }
    }

    void OpenQuickNoteWindow()
    {
        if (QuickNoteForm != null && !QuickNoteForm.IsDisposed)
        {
            if (QuickNoteForm.WindowState == FormWindowState.Minimized) QuickNoteForm.WindowState = FormWindowState.Normal;
            QuickNoteForm.Activate();
            NativeWindowHelper.SetForegroundWindow(QuickNoteForm.Handle);
            return;
        }

        var qf = new Form
        {
            Text = "Быстрая заметка — Листок",
            FormBorderStyle = FormBorderStyle.SizableToolWindow,
            MinimumSize = new Size(340, 260),
            Size = new Size(440, 320),
            StartPosition = FormStartPosition.Manual,
            TopMost = true,
            ShowInTaskbar = false,
            BackColor = Palette.EditorBg,
            ForeColor = Palette.TextPrimary,
            Font = UiFont
        };
        Rectangle wa = Screen.PrimaryScreen.WorkingArea;
        qf.Location = new Point(wa.Right - qf.Width - 24, wa.Bottom - qf.Height - 24);
        NativeWindowHelper.ApplyDarkTitleBar(qf.Handle, Palette.Dark);

        var qTitle = new TextBox
        {
            Location = new Point(16, 14),
            Size = new Size(qf.ClientSize.Width - 32, 28),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            BorderStyle = BorderStyle.None,
            BackColor = Palette.EditorBg,
            ForeColor = Palette.TextPrimary,
            Font = new Font(AppFonts.DisplaySemiboldFamily, 15f)
        };
        NativeWindowHelper.SetCueBanner(qTitle, "Заголовок быстрой заметки");

        var divider = new Panel
        {
            Location = new Point(16, 46),
            Size = new Size(qf.ClientSize.Width - 32, 1),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            BackColor = Palette.Divider
        };

        var qBody = new ModernRichTextBox
        {
            Location = new Point(16, 54),
            Size = new Size(qf.ClientSize.Width - 32, qf.ClientSize.Height - 108),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            BorderStyle = BorderStyle.None,
            BackColor = Palette.EditorBg,
            ForeColor = Palette.TextPrimary,
            Font = AppFonts.BodyFont(Data.FontChoice, 100, FontStyle.Regular),
            AcceptsTab = true,
            DetectUrls = true
        };
        qBody.KeyPress += delegate(object s, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) || e.KeyChar == '\r' || e.KeyChar == '\b')
                TypingSoundEngine.PlayKey(Data.SoundMode, e.KeyChar == '\r');
        };

        var folderPick = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Location = new Point(16, qf.ClientSize.Height - 40),
            Size = new Size(140, 26),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
            BackColor = Palette.InputBg,
            ForeColor = Palette.TextPrimary,
            Font = DetailFont
        };
        foreach (string f in Data.Folders) folderPick.Items.Add(f);
        if (folderPick.Items.Count > 0) folderPick.SelectedIndex = 0;

        var openMainBtn = new IconButton
        {
            Text = "Открыть Листок",
            Size = new Size(116, 30),
            Location = new Point(qf.ClientSize.Width - 246, qf.ClientSize.Height - 44),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
            Radius = 7,
            Font = DetailFont,
            NormalBack = Palette.CardBg,
            HoverBack = Palette.SidebarSelected,
            ForeColor = Palette.TextPrimary,
            IconColor = Palette.TextPrimary
        };
        openMainBtn.Click += delegate
        {
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Show();
            Activate();
            NativeWindowHelper.SetForegroundWindow(Handle);
        };

        var saveBtn = new IconButton
        {
            Text = "Сохранить",
            Size = new Size(106, 30),
            Location = new Point(qf.ClientSize.Width - 122, qf.ClientSize.Height - 44),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
            Radius = 7,
            Font = UiSemiFont,
            NormalBack = Palette.Accent,
            HoverBack = Palette.AccentHover,
            ForeColor = Palette.Dark ? Color.FromArgb(28, 24, 12) : Color.White,
            IconColor = Palette.Dark ? Color.FromArgb(28, 24, 12) : Color.White
        };

        Action commitQuick = delegate
        {
            string t = qTitle.Text.Trim();
            string b = qBody.Text.Trim();
            if (t.Length == 0 && b.Length == 0) { qf.Close(); return; }
            long now = DateTimeOffset.Now.ToUnixTimeMilliseconds();
            string chosenFolder = folderPick.SelectedItem as string ?? (Data.Folders.Count > 0 ? Data.Folders[0] : "Заметки");
            var note = new NoteItem
            {
                Id = Guid.NewGuid().ToString(),
                Title = t.Length > 0 ? t : "Быстрая заметка",
                Body = qBody.Text,
                BodyRtf = qBody.Rtf,
                Folder = chosenFolder,
                Created = now,
                Updated = now
            };
            SaveBeforeSwitch();
            Data.Notes.Add(note);
            SelectedId = Data.LastNote = note.Id;
            if (Filter == "trash") Filter = "all";
            Persist();
            RefreshEverything();
            TypingSoundEngine.PlayPop(Data.SoundMode);
            SaveLabel.Text = "Быстрая заметка сохранена";
            qf.Close();
        };

        saveBtn.Click += delegate { commitQuick(); };
        qTitle.KeyDown += delegate(object s, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) { qBody.Focus(); e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.Escape) { qf.Close(); e.SuppressKeyPress = true; }
        };
        qBody.KeyDown += delegate(object s, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.Enter) { commitQuick(); e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.Escape) { qf.Close(); e.SuppressKeyPress = true; }
        };

        qf.Controls.AddRange(new Control[] { qTitle, divider, qBody, folderPick, openMainBtn, saveBtn });
        qf.FormClosed += delegate { QuickNoteForm = null; };
        QuickNoteForm = qf;
        qf.Show();
        qBody.ApplyReadingSpacing();
        qTitle.Focus();
    }

    void ShowAboutAndShortcutsDialog()
    {
        using (var d = new Form
        {
            Text = "О программе и горячие клавиши",
            FormBorderStyle = FormBorderStyle.FixedDialog,
            ClientSize = new Size(500, 480),
            StartPosition = FormStartPosition.CenterParent,
            MinimizeBox = false,
            MaximizeBox = false,
            ShowInTaskbar = false,
            BackColor = Palette.EditorBg,
            ForeColor = Palette.TextPrimary,
            Font = UiFont
        })
        {
            NativeWindowHelper.ApplyDarkTitleBar(d.Handle, Palette.Dark);

            var title = new Label
            {
                Text = "Листок  1.0.0",
                Location = new Point(22, 16),
                Size = new Size(456, 30),
                Font = new Font(AppFonts.DisplaySemiboldFamily, 16f),
                ForeColor = Palette.TextPrimary
            };
            var sub = new Label
            {
                Text = "Быстрые локальные заметки для Windows · Ваши данные хранятся только на этом ПК",
                Location = new Point(22, 48),
                Size = new Size(456, 20),
                Font = DetailFont,
                ForeColor = Palette.TextSecondary
            };
            var sep = new Panel { Location = new Point(22, 76), Size = new Size(456, 1), BackColor = Palette.Divider };

            var panel = new Panel
            {
                Location = new Point(22, 86),
                Size = new Size(456, 336),
                AutoScroll = true,
                BackColor = Palette.EditorBg
            };

            string[][] rows = new string[][]
            {
                new string[] { "Ctrl + N", "Новая заметка" },
                new string[] { "Ctrl + Alt + N", "Быстрая заметка поверх окон (глобально)" },
                new string[] { "Ctrl + K", "Палитра команд и быстрый переход" },
                new string[] { "Ctrl + Shift + C", "Скопировать всю заметку" },
                new string[] { "Ctrl + Shift + N", "Создать из шаблона" },
                new string[] { "Ctrl + Shift + M", "Вставить таблицу" },
                new string[] { "Ctrl + Shift + L", "Чек-лист на строке" },
                new string[] { "Ctrl + Shift + H", "Выделить цветом" },
                new string[] { "Ctrl + Shift + X", "Зачёркнутый текст" },
                new string[] { "Ctrl + Shift + P", "Закрепить / открепить заметку" },
                new string[] { "Ctrl + Shift + T", "Окно поверх всех окон" },
                new string[] { "Ctrl + Shift + I", "Статистика заметки" },
                new string[] { "Ctrl + F / Ctrl + H", "Поиск по разделу / внутри заметки" },
                new string[] { "Ctrl + \\ / F11", "Боковая панель / режим фокуса" },
                new string[] { "Ctrl + + / - / 0", "Масштаб текста" },
                new string[] { "Выражение + =", "Калькулятор в тексте (например: 2000 + 15%=)" },
                new string[] { "#  ##  -  >  []", "Автоформат Markdown по пробелу" },
                new string[] { "**жирный**  *курсив*", "Инлайн-форматирование по пробелу" }
            };

            int y = 2;
            for (int i = 0; i < rows.Length; i++)
            {
                var lk = new Label
                {
                    Text = rows[i][0],
                    Location = new Point(2, y),
                    Size = new Size(156, 22),
                    Font = UiSemiFont,
                    ForeColor = Palette.Accent
                };
                var lv = new Label
                {
                    Text = rows[i][1],
                    Location = new Point(164, y),
                    Size = new Size(270, 22),
                    Font = DetailFont,
                    ForeColor = Palette.TextPrimary,
                    AutoEllipsis = true
                };
                panel.Controls.Add(lk);
                panel.Controls.Add(lv);
                y += 24;
            }

            var ok = new IconButton
            {
                Text = "Закрыть",
                Location = new Point(378, 434),
                Size = new Size(100, 32),
                Radius = 7,
                Font = UiSemiFont,
                DialogResult = DialogResult.OK,
                NormalBack = Palette.Accent,
                HoverBack = Palette.AccentHover,
                ForeColor = Palette.Dark ? Color.FromArgb(28, 24, 12) : Color.White,
                IconColor = Palette.Dark ? Color.FromArgb(28, 24, 12) : Color.White
            };

            d.Controls.AddRange(new Control[] { title, sub, sep, panel, ok });
            d.AcceptButton = ok;
            d.CancelButton = ok;
            d.ShowDialog(this);
        }
    }
}
