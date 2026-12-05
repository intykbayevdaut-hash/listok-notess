using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

public partial class LeafletNotesForm
{
    int lastFindStart = 0;

    void BuildEditor()
    {
        FormatSurface = new Panel { Dock = DockStyle.Top, Height = 38 };
        BuildFormatControls();
        PageDivider1 = new Panel { Dock = DockStyle.Top, Height = 1 };

        FindSurface = new Panel { Dock = DockStyle.Top, Height = 38, Visible = false };
        BuildFindControls();

        StatusSurface = new Panel { Dock = DockStyle.Bottom, Height = 28 };
        EditorStatusDivider = new Panel { Dock = DockStyle.Top, Height = 1 };
        StatsLabel.Font = DetailFont;
        StatsLabel.Location = new Point(16, 6);
        StatsLabel.AutoSize = true;
        StatsLabel.Cursor = Cursors.Hand;
        StatsLabel.Click += delegate { ShowNoteInfoDialog(); };
        Describe(StatsLabel, "Нажмите для статистики заметки (Ctrl+Shift+I)");

        TimerBtn = new IconButton
        {
            Icon = IconKind.Timer,
            Text = "25:00",
            Dock = DockStyle.Right,
            Width = 86,
            IconSize = 13,
            Radius = 6,
            Font = DetailFont
        };
        TimerBtn.MouseUp += delegate(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) ShowTimerMenu();
            else if (e.Button == MouseButtons.Left) TogglePomodoro();
        };
        Describe(TimerBtn, "Таймер фокуса: ЛКМ — старт/пауза, ПКМ — время");

        SaveLabel.Font = DetailFont;
        SaveLabel.Text = "Локальное хранилище";
        SaveLabel.TextAlign = ContentAlignment.MiddleRight;
        SaveLabel.Dock = DockStyle.Right;
        SaveLabel.Width = 200;
        SaveLabel.Padding = new Padding(0, 0, 12, 0);

        StatusSurface.Controls.AddRange(new Control[] { StatsLabel, SaveLabel, TimerBtn, EditorStatusDivider });

        PageSurface = new Panel { Dock = DockStyle.Fill };
        PageSurface.Paint += PaintPageSurface;

        DateLabel.Font = DetailFont;
        DateLabel.Height = 20;
        DateLabel.TextAlign = ContentAlignment.MiddleCenter;
        DateLabel.Cursor = Cursors.Hand;
        DateLabel.Click += delegate
        {
            Data.ShowCreatedDate = !Data.ShowCreatedDate;
            UpdateDate(CurrentNote());
            Persist();
        };
        Describe(DateLabel, "Нажмите, чтобы переключить дату изменения / создания");

        TitleBox.BorderStyle = BorderStyle.None;
        TitleBox.Font = AppFonts.TitleFont(Data.FontChoice);
        TitleBox.AccessibleName = "Заголовок заметки";
        NativeWindowHelper.SetCueBanner(TitleBox, "Заголовок");
        TitleBox.TextChanged += delegate { ScheduleSave(); };
        TitleBox.KeyPress += delegate(object sender, KeyPressEventArgs e)
        {
            if (Loading || TitleBox.ReadOnly) return;
            if (!char.IsControl(e.KeyChar) || e.KeyChar == '\b')
                TypingSoundEngine.PlayKey(Data.SoundMode, false);
        };
        TitleBox.KeyDown += delegate(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter || BodyBox.ReadOnly) return;
            TypingSoundEngine.PlayKey(Data.SoundMode, true);
            BodyBox.Focus();
            e.SuppressKeyPress = true;
        };

        BodyBox.BorderStyle = BorderStyle.None;
        BodyBox.Font = ScaledBodyFont(FontStyle.Regular);
        BodyBox.ScrollBars = RichTextBoxScrollBars.Vertical;
        BodyBox.DetectUrls = true;
        BodyBox.AcceptsTab = true;
        BodyBox.HideSelection = false;
        BodyBox.AccessibleName = "Текст заметки";
        BodyBox.MouseDown += BodyMouseDown;
        BodyBox.KeyDown += BodyKeyDown;
        BodyBox.KeyPress += BodyKeyPress;
        BodyBox.TextChanged += delegate { ScheduleSave(); };
        BodyBox.LinkClicked += delegate(object sender, LinkClickedEventArgs e)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(e.LinkText) && (e.LinkText.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || e.LinkText.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
                    Process.Start(new ProcessStartInfo(e.LinkText) { UseShellExecute = true });
            }
            catch { }
        };

        EmptyHint.Text = "Выберите заметку или создайте новую (Ctrl+N)";
        EmptyHint.TextAlign = ContentAlignment.MiddleCenter;
        EmptyHint.Font = UiFont;

        BuildLockSurface();

        PageSurface.Controls.AddRange(new Control[] { DateLabel, TitleBox, BodyBox, EmptyHint, LockSurface });
        EditorSurface.Controls.Add(PageSurface);
        EditorSurface.Controls.Add(FindSurface);
        EditorSurface.Controls.Add(PageDivider1);
        EditorSurface.Controls.Add(FormatSurface);
        EditorSurface.Controls.Add(StatusSurface);

        PageSurface.Resize += delegate { LayoutPage(); };
        LayoutPage();
    }

    Font ScaledBodyFont(FontStyle style)
    {
        return AppFonts.BodyFont(Data.FontChoice, Data.FontScale, style);
    }

    void BuildFormatControls()
    {
        var bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(12, 4, 12, 0)
        };

        StyleMenuBtn = MakeFmtButton(null, "Аа", 42, "Стиль текста", FontStyle.Regular, ShowTextStyleMenu);
        BoldBtn = MakeFmtButton(null, "Ж", 30, "Жирный (Ctrl+B)", FontStyle.Bold, delegate { ToggleTextStyle(FontStyle.Bold); });
        ItalicBtn = MakeFmtButton(null, "К", 30, "Курсив (Ctrl+I)", FontStyle.Italic, delegate { ToggleTextStyle(FontStyle.Italic); });
        UnderlineBtn = MakeFmtButton(null, "Ч", 30, "Подчёркнутый (Ctrl+U)", FontStyle.Underline, delegate { ToggleTextStyle(FontStyle.Underline); });
        StrikeBtn = MakeFmtButton(IconKind.Strike, null, 30, "Зачёркнутый (Ctrl+Shift+X)", FontStyle.Regular, delegate { ToggleTextStyle(FontStyle.Strikeout); });
        HighlightBtn = MakeFmtButton(IconKind.Highlight, null, 32, "Выделить цветом (Ctrl+Shift+H)", FontStyle.Regular, ToggleHighlight);
        CheckFmtBtn = MakeFmtButton(IconKind.Checklist, null, 32, "Чек-лист (Ctrl+Shift+L)", FontStyle.Regular, InsertChecklist);
        BulletBtn = MakeFmtButton(IconKind.BulletList, null, 32, "Маркированный список", FontStyle.Regular, ToggleBullets);
        NumberBtn = MakeFmtButton(IconKind.NumberList, null, 32, "Нумерованный список", FontStyle.Regular, InsertNumberedItem);
        TableBtn = MakeFmtButton(IconKind.Table, null, 32, "Вставить таблицу (Ctrl+Shift+M)", FontStyle.Regular, ShowTableMenu);
        DividerFmtBtn = MakeFmtButton(IconKind.Divider, null, 30, "Разделительная линия", FontStyle.Regular, InsertHorizontalLine);
        DateFmtBtn = MakeFmtButton(IconKind.Calendar, null, 32, "Вставить дату и время (Ctrl+Shift+D)", FontStyle.Regular, InsertDateStamp);

        bar.Controls.AddRange(new Control[]
        {
            StyleMenuBtn, BoldBtn, ItalicBtn, UnderlineBtn, StrikeBtn, HighlightBtn,
            CheckFmtBtn, BulletBtn, NumberBtn, TableBtn, DividerFmtBtn, DateFmtBtn
        });
        FormatSurface.Controls.Add(bar);
    }

    IconButton MakeFmtButton(IconKind? icon, string text, int width, string tip, FontStyle style, Action action)
    {
        var btn = new IconButton
        {
            Icon = icon,
            Text = text ?? "",
            Size = new Size(width, 28),
            IconSize = 14,
            Radius = 6,
            Font = new Font("Segoe UI", 9.5f, style),
            Margin = new Padding(1, 0, 2, 0)
        };
        btn.Click += delegate { action(); };
        Describe(btn, tip);
        return btn;
    }

    void StyleFormatControls()
    {
        IconButton[] btns = new IconButton[]
        {
            StyleMenuBtn, BoldBtn, ItalicBtn, UnderlineBtn, StrikeBtn, HighlightBtn,
            CheckFmtBtn, BulletBtn, NumberBtn, TableBtn, DividerFmtBtn, DateFmtBtn
        };
        for (int i = 0; i < btns.Length; i++)
        {
            IconButton b = btns[i];
            if (b == null) continue;
            b.NormalBack = Palette.ToolbarBg;
            b.HoverBack = Palette.HoverBg;
            b.ActiveBack = Palette.AccentSoft;
            b.IconColor = Palette.TextPrimary;
            b.ActiveIconColor = Palette.Accent;
            b.ForeColor = Palette.TextPrimary;
            b.Invalidate();
        }
    }

    void BuildFindControls()
    {
        var label = new Label { Text = "Найти:", Font = DetailFont, Location = new Point(16, 11), AutoSize = true, ForeColor = Palette.TextMuted };
        FindBox = new TextBox
        {
            Location = new Point(66, 8),
            Size = new Size(210, 22),
            BorderStyle = BorderStyle.FixedSingle,
            Font = UiFont
        };
        FindBox.TextChanged += delegate { lastFindStart = 0; FindNext(true); };
        FindBox.KeyDown += delegate(object s, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) { FindNext(!e.Shift); e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.Escape) { CloseFindBar(); e.SuppressKeyPress = true; }
        };

        FindCountLabel = new Label { Location = new Point(284, 11), Size = new Size(96, 18), Font = DetailFont };
        FindPrevBtn = MakeFmtButton(IconKind.ChevronDown, "Назад", 68, "Предыдущее совпадение", FontStyle.Regular, delegate { FindNext(false); });
        FindPrevBtn.Icon = null;
        FindPrevBtn.Location = new Point(386, 5);
        FindNextBtn = MakeFmtButton(null, "Далее", 68, "Следующее совпадение", FontStyle.Regular, delegate { FindNext(true); });
        FindNextBtn.Location = new Point(458, 5);
        FindCloseBtn = new IconButton { Icon = IconKind.Close, Size = new Size(26, 26), IconSize = 11, Radius = 6 };
        FindCloseBtn.Click += delegate { CloseFindBar(); };

        FindSurface.Controls.AddRange(new Control[] { label, FindBox, FindCountLabel, FindPrevBtn, FindNextBtn, FindCloseBtn });
        FindSurface.Resize += delegate { FindCloseBtn.Location = new Point(FindSurface.Width - 38, 6); };
    }

    void ToggleFindBar()
    {
        var n = CurrentNote();
        if (n == null || IsNoteCurrentlyLocked(n)) return;
        FindSurface.Visible = !FindSurface.Visible;
        if (FindSurface.Visible)
        {
            if (BodyBox.SelectionLength > 0 && BodyBox.SelectedText.IndexOf('\n') < 0)
                FindBox.Text = BodyBox.SelectedText;
            FindBox.Focus();
            FindBox.SelectAll();
        }
        else
        {
            BodyBox.Focus();
        }
    }

    void CloseFindBar()
    {
        FindSurface.Visible = false;
        BodyBox.Focus();
    }

    void FindNext(bool forward)
    {
        string q = FindBox.Text;
        if (string.IsNullOrEmpty(q) || BodyBox.TextLength == 0)
        {
            FindCountLabel.Text = "";
            return;
        }
        string text = BodyBox.Text;
        int total = 0;
        int pos = 0;
        while ((pos = text.IndexOf(q, pos, StringComparison.CurrentCultureIgnoreCase)) >= 0)
        {
            total++;
            pos += q.Length;
        }
        if (total == 0)
        {
            FindCountLabel.Text = "0 совпадений";
            return;
        }

        int found = -1;
        if (forward)
        {
            int start = Math.Min(BodyBox.TextLength, Math.Max(lastFindStart, BodyBox.SelectionStart + BodyBox.SelectionLength));
            found = BodyBox.Find(q, start, RichTextBoxFinds.None);
            if (found < 0) found = BodyBox.Find(q, 0, RichTextBoxFinds.None);
        }
        else
        {
            int end = Math.Max(0, BodyBox.SelectionStart);
            found = BodyBox.Find(q, 0, end, RichTextBoxFinds.Reverse);
            if (found < 0) found = BodyBox.Find(q, 0, BodyBox.TextLength, RichTextBoxFinds.Reverse);
        }

        if (found >= 0)
        {
            lastFindStart = found + q.Length;
            BodyBox.Select(found, q.Length);
            BodyBox.ScrollToCaret();
        }
        FindCountLabel.Text = "Найдено: " + total;
    }

    void BuildLockSurface()
    {
        LockSurface = new Panel { Dock = DockStyle.Fill, Visible = false };
        LockSurface.Paint += delegate(object s, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            int cx = LockSurface.Width / 2;
            int cy = Math.Max(80, LockSurface.Height / 2 - 120);
            using (var circleBrush = new SolidBrush(Palette.AccentSoft))
                e.Graphics.FillEllipse(circleBrush, cx - 28, cy, 56, 56);
            VectorIcons.Draw(e.Graphics, IconKind.Lock, new RectangleF(cx - 14, cy + 14, 28, 28), Palette.Accent, 2.0f);
        };

        LockTitleLabel = new Label
        {
            Text = "Эта заметка защищена паролем",
            Font = new Font("Segoe UI Semibold", 13f),
            TextAlign = ContentAlignment.MiddleCenter,
            Size = new Size(340, 28)
        };
        LockHintLabel = new Label
        {
            Text = "",
            Font = DetailFont,
            TextAlign = ContentAlignment.MiddleCenter,
            Size = new Size(340, 22)
        };
        LockPasswordBox = new TextBox
        {
            UseSystemPasswordChar = true,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 11f),
            Size = new Size(240, 28)
        };
        NativeWindowHelper.SetCueBanner(LockPasswordBox, "Введите пароль");
        LockPasswordBox.KeyDown += delegate(object s, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) { AttemptUnlock(); e.SuppressKeyPress = true; }
        };
        LockErrorLabel = new Label
        {
            Text = "",
            Font = DetailFont,
            TextAlign = ContentAlignment.MiddleCenter,
            Size = new Size(300, 20)
        };
        UnlockActionBtn = new IconButton
        {
            Text = "Разблокировать",
            Size = new Size(160, 34),
            Radius = 8,
            Font = UiSemiFont
        };
        UnlockActionBtn.Click += delegate { AttemptUnlock(); };

        LockSurface.Controls.AddRange(new Control[] { LockTitleLabel, LockHintLabel, LockPasswordBox, LockErrorLabel, UnlockActionBtn });
        LockSurface.Resize += delegate
        {
            int cx = LockSurface.Width / 2;
            int top = Math.Max(80, LockSurface.Height / 2 - 120) + 70;
            LockTitleLabel.Location = new Point(cx - 170, top);
            LockHintLabel.Location = new Point(cx - 170, top + 30);
            LockPasswordBox.Location = new Point(cx - 120, top + 62);
            LockErrorLabel.Location = new Point(cx - 150, top + 96);
            UnlockActionBtn.Location = new Point(cx - 80, top + 122);
        };
    }

    void AttemptUnlock()
    {
        var n = CurrentNote();
        if (n == null) return;
        if (NoteHelpers.VerifyPassword(n, LockPasswordBox.Text))
        {
            UnlockedNotes.Add(n.Id);
            LockPasswordBox.Clear();
            LockErrorLabel.Text = "";
            RefreshEditor();
            BodyBox.Focus();
        }
        else
        {
            LockErrorLabel.Text = "Неверный пароль";
            LockPasswordBox.SelectAll();
            LockPasswordBox.Focus();
        }
    }

    void ToggleOrManageLock()
    {
        var n = CurrentNote();
        if (n == null || n.Deleted) return;
        ManageLockFor(n);
    }

    void ManageLockFor(NoteItem note)
    {
        if (note == null || note.Deleted) return;
        SaveBeforeSwitch();
        if (!note.Locked)
        {
            string pw, hint;
            if (!PromptNewPassword(out pw, out hint)) return;
            note.LockSalt = NoteHelpers.NewSalt();
            note.LockHash = NoteHelpers.HashPassword(pw, note.LockSalt);
            note.LockHint = hint;
            note.Locked = true;
            UnlockedNotes.Add(note.Id);
            Persist();
            RefreshEverything();
        }
        else
        {
            string pw = PromptPassword("Снять защиту паролем", string.IsNullOrEmpty(note.LockHint) ? "Введите текущий пароль" : "Подсказка: " + note.LockHint);
            if (pw == null) return;
            if (!NoteHelpers.VerifyPassword(note, pw))
            {
                MessageBox.Show(this, "Введён неверный пароль.", "Защита заметки", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            note.Locked = false;
            note.LockHash = null;
            note.LockSalt = null;
            note.LockHint = null;
            UnlockedNotes.Remove(note.Id);
            Persist();
            RefreshEverything();
        }
    }

    bool PromptNewPassword(out string password, out string hint)
    {
        password = null;
        hint = null;
        using (var d = new Form
        {
            Text = "Защитить заметку паролем",
            FormBorderStyle = FormBorderStyle.FixedDialog,
            ClientSize = new Size(360, 210),
            StartPosition = FormStartPosition.CenterParent,
            MinimizeBox = false,
            MaximizeBox = false,
            ShowInTaskbar = false,
            BackColor = Palette.EditorBg,
            ForeColor = Palette.TextPrimary,
            Font = UiFont
        })
        {
            NativeWindowHelper.ApplyDarkTitleBar(d.Handle, DarkAppearance);
            var p1 = new TextBox { UseSystemPasswordChar = true, Location = new Point(18, 20), Size = new Size(324, 26), BackColor = Palette.InputBg, ForeColor = Palette.TextPrimary };
            var p2 = new TextBox { UseSystemPasswordChar = true, Location = new Point(18, 56), Size = new Size(324, 26), BackColor = Palette.InputBg, ForeColor = Palette.TextPrimary };
            var h = new TextBox { Location = new Point(18, 92), Size = new Size(324, 26), BackColor = Palette.InputBg, ForeColor = Palette.TextPrimary };
            NativeWindowHelper.SetCueBanner(p1, "Пароль");
            NativeWindowHelper.SetCueBanner(p2, "Повторите пароль");
            NativeWindowHelper.SetCueBanner(h, "Подсказка (необязательно)");
            var err = new Label { Location = new Point(18, 124), Size = new Size(324, 20), ForeColor = Palette.Danger, Font = DetailFont };
            var ok = new IconButton { Text = "Установить", Location = new Point(236, 158), Size = new Size(106, 34), Radius = 7, Font = UiSemiFont, NormalBack = Palette.Accent, HoverBack = Palette.AccentHover, ForeColor = DarkAppearance ? Color.FromArgb(28, 24, 12) : Color.White, IconColor = DarkAppearance ? Color.FromArgb(28, 24, 12) : Color.White };
            var cancel = new IconButton { Text = "Отмена", Location = new Point(140, 158), Size = new Size(86, 34), Radius = 7, DialogResult = DialogResult.Cancel, NormalBack = Palette.CardBg, HoverBack = Palette.SidebarSelected, ForeColor = Palette.TextPrimary, IconColor = Palette.TextPrimary };

            ok.Click += delegate
            {
                if (p1.Text.Length == 0) { err.Text = "Введите пароль"; return; }
                if (p1.Text != p2.Text) { err.Text = "Пароли не совпадают"; return; }
                d.DialogResult = DialogResult.OK;
            };
            d.Controls.AddRange(new Control[] { p1, p2, h, err, cancel, ok });
            d.AcceptButton = ok;
            d.CancelButton = cancel;
            if (d.ShowDialog(this) != DialogResult.OK) return false;
            password = p1.Text;
            hint = h.Text.Trim();
            return true;
        }
    }

    string PromptPassword(string title, string caption)
    {
        using (var d = new Form
        {
            Text = title,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            ClientSize = new Size(350, 146),
            StartPosition = FormStartPosition.CenterParent,
            MinimizeBox = false,
            MaximizeBox = false,
            ShowInTaskbar = false,
            BackColor = Palette.EditorBg,
            ForeColor = Palette.TextPrimary,
            Font = UiFont
        })
        {
            NativeWindowHelper.ApplyDarkTitleBar(d.Handle, DarkAppearance);
            var lbl = new Label { Text = caption, Location = new Point(18, 16), Size = new Size(314, 20), ForeColor = Palette.TextSecondary, Font = DetailFont };
            var tb = new TextBox { UseSystemPasswordChar = true, Location = new Point(18, 42), Size = new Size(314, 26), BackColor = Palette.InputBg, ForeColor = Palette.TextPrimary };
            NativeWindowHelper.SetCueBanner(tb, "Пароль");
            var ok = new IconButton { Text = "Продолжить", Location = new Point(222, 92), Size = new Size(110, 34), Radius = 7, Font = UiSemiFont, DialogResult = DialogResult.OK, NormalBack = Palette.Accent, HoverBack = Palette.AccentHover, ForeColor = DarkAppearance ? Color.FromArgb(28, 24, 12) : Color.White, IconColor = DarkAppearance ? Color.FromArgb(28, 24, 12) : Color.White };
            var cancel = new IconButton { Text = "Отмена", Location = new Point(126, 92), Size = new Size(86, 34), Radius = 7, DialogResult = DialogResult.Cancel, NormalBack = Palette.CardBg, HoverBack = Palette.SidebarSelected, ForeColor = Palette.TextPrimary, IconColor = Palette.TextPrimary };
            d.Controls.AddRange(new Control[] { lbl, tb, cancel, ok });
            d.AcceptButton = ok;
            d.CancelButton = cancel;
            return d.ShowDialog(this) == DialogResult.OK ? tb.Text : null;
        }
    }

    void PaintPageSurface(object sender, PaintEventArgs e)
    {
        string ps = Data.PaperStyle ?? "plain";
        if (ps == "plain" || !BodyBox.Visible) return;
        Color gridColor = DarkAppearance ? Color.FromArgb(40, 40, 44) : Color.FromArgb(238, 238, 242);
        using (var pen = new Pen(gridColor, 1f))
        {
            int step = 28;
            for (int y = BodyBox.Top; y < BodyBox.Bottom; y += step)
                e.Graphics.DrawLine(pen, BodyBox.Left, y, BodyBox.Right, y);
            if (ps == "grid")
            {
                for (int x = BodyBox.Left; x < BodyBox.Right; x += step)
                    e.Graphics.DrawLine(pen, x, BodyBox.Top, x, BodyBox.Bottom);
            }
        }
    }

    void LayoutPage()
    {
        int padX = FocusMode ? 56 : 36;
        int width = Math.Max(220, PageSurface.ClientSize.Width - padX * 2);
        int left = padX;
        if (Data.NarrowColumn && width > 820)
        {
            width = 820;
            left = Math.Max(padX, (PageSurface.ClientSize.Width - width) / 2);
        }
        DateLabel.SetBounds(left, 14, width, 20);
        TitleBox.SetBounds(left, 38, width, 48);
        BodyBox.SetBounds(left, 94, width, Math.Max(90, PageSurface.ClientSize.Height - 106));
        EmptyHint.SetBounds(left, Math.Max(60, PageSurface.ClientSize.Height / 2 - 30), width, 60);
    }

    void RefreshEditor()
    {
        var n = CurrentNote();
        bool lockedNow = IsNoteCurrentlyLocked(n);
        bool editable = n != null && !n.Deleted && !lockedNow;
        bool wasLoading = Loading;
        Loading = true;

        TitleBox.ReadOnly = !editable;
        BodyBox.ReadOnly = !editable;
        TitleBox.BackColor = Palette.EditorBg;
        BodyBox.BackColor = Palette.EditorBg;
        TitleBox.ForeColor = Palette.TextPrimary;
        BodyBox.ForeColor = Palette.TextPrimary;

        bool showContent = n != null && !lockedNow;
        TitleBox.Visible = BodyBox.Visible = showContent;
        DateLabel.Visible = n != null;
        LockSurface.Visible = n != null && lockedNow;
        if (LockSurface.Visible)
        {
            LockHintLabel.Text = string.IsNullOrEmpty(n.LockHint) ? "Введите пароль для просмотра" : "Подсказка: " + n.LockHint;
            LockErrorLabel.Text = "";
            LockPasswordBox.Clear();
            LockSurface.BringToFront();
        }

        TitleBox.Font = AppFonts.TitleFont(Data.FontChoice);
        TitleBox.Text = showContent ? (n.Title ?? "") : "";
        BodyBox.Clear();
        BodyBox.Font = ScaledBodyFont(FontStyle.Regular);
        BodyBox.ForeColor = Palette.TextPrimary;
        if (showContent)
        {
            if (!string.IsNullOrEmpty(n.BodyRtf))
            {
                try
                {
                    BodyBox.Rtf = RtfColorTokens.Replace(n.BodyRtf, match => match.Value.StartsWith(@"\cf", StringComparison.Ordinal) ? @"\cf0" : match.Value);
                }
                catch (ArgumentException)
                {
                    BodyBox.Text = n.Body ?? "";
                }
            }
            else
            {
                BodyBox.Text = n.Body ?? "";
            }
            // Re-apply default foreground color and generous 1.4x line spacing
            BodyBox.SelectAll();
            BodyBox.SelectionColor = Palette.TextPrimary;
            BodyBox.ApplyReadingSpacing();
            BodyBox.ForeColor = Palette.TextPrimary;
            NormalizeLoadedChecklists();
        }
        else
        {
            BodyBox.ApplyReadingSpacing();
        }
        BodyBox.Select(0, 0);

        UpdateDate(n);
        UpdateStats();

        EmptyHint.Visible = n == null;
        if (EmptyHint.Visible) EmptyHint.BringToFront();

        FormatSurface.Visible = editable && FormatVisible;
        PageDivider1.Visible = FormatSurface.Visible;
        if (!editable) FindSurface.Visible = false;

        UpdateToolbarState();
        Loading = wasLoading;
        PageSurface.Invalidate();
    }

    void NormalizeLoadedChecklists()
    {
        string text = BodyBox.Text;
        if (string.IsNullOrEmpty(text)) return;
        int idx = 0;
        while (idx < BodyBox.TextLength)
        {
            int nextNl = BodyBox.Text.IndexOf('\n', idx);
            int lineLen = (nextNl < 0 ? BodyBox.TextLength : nextNl) - idx;
            if (lineLen >= 2)
            {
                char ch0 = BodyBox.Text[idx];
                char ch1 = BodyBox.Text[idx + 1];
                if (ch1 == ' ' && (ch0 == '☐' || ch0 == '☑'))
                {
                    BodyBox.Select(idx, 1);
                    BodyBox.SelectedText = ch0 == '☑' ? "●" : "○";
                }
            }
            ApplyChecklistLineStyle(idx);
            if (nextNl < 0) break;
            idx = nextNl + 1;
        }
    }

    void UpdateDate(NoteItem note)
    {
        if (note == null) { DateLabel.Text = ""; return; }
        long ts = Data.ShowCreatedDate && note.Created > 0 ? note.Created : note.Updated;
        string prefix = Data.ShowCreatedDate ? "Создано: " : "";
        DateLabel.Text = prefix + NoteHelpers.FormatFullDate(ts);
    }

    void UpdateStats()
    {
        var n = CurrentNote();
        if (n == null || IsNoteCurrentlyLocked(n))
        {
            StatsLabel.Text = "";
            return;
        }
        string text = BodyBox.Text ?? "";
        int words = NoteHelpers.WordCount(text);
        int chars = text.Length;
        int done, total;
        NoteHelpers.ChecklistStats(text, out done, out total);
        string s = "Слов: " + words + "  ·  Знаков: " + chars;
        if (total > 0) s += "  ·  Выполнено: " + done + "/" + total;
        if (Data.FontScale != 100) s += "  ·  " + Data.FontScale + "%";
        StatsLabel.Text = s;
    }

    void ChangeZoom(int delta)
    {
        Data.FontScale = Math.Max(80, Math.Min(160, Data.FontScale + delta));
        Persist();
        RefreshEditor();
    }

    void ResetZoom()
    {
        Data.FontScale = 100;
        Persist();
        RefreshEditor();
    }

    void ToggleTextStyle(FontStyle style)
    {
        if (BodyBox.ReadOnly) return;
        uint bit = (uint)style;
        var current = new NativeWindowHelper.CharacterFormat
        {
            Size = (uint)Marshal.SizeOf(typeof(NativeWindowHelper.CharacterFormat))
        };
        NativeWindowHelper.SendMessage(BodyBox.Handle, 0x043A, new IntPtr(1), ref current);
        var next = new NativeWindowHelper.CharacterFormat
        {
            Size = current.Size,
            Mask = bit,
            Effects = (current.Mask & bit) != 0 && (current.Effects & bit) != 0 ? 0 : bit
        };
        NativeWindowHelper.SendMessage(BodyBox.Handle, 0x0444, new IntPtr(1), ref next);
        BodyBox.Focus();
        ScheduleSave();
    }

    void ToggleHighlight()
    {
        if (BodyBox.ReadOnly) return;
        if (BodyBox.SelectionLength == 0)
        {
            int start = LineStart(BodyBox.SelectionStart);
            int end = BodyBox.Text.IndexOf('\n', start);
            BodyBox.Select(start, (end < 0 ? BodyBox.TextLength : end) - start);
        }
        Color cur = BodyBox.SelectionBackColor;
        bool hasHighlight = !cur.IsEmpty && cur.ToArgb() != BodyBox.BackColor.ToArgb() && cur.ToArgb() != 0;
        BodyBox.SelectionBackColor = hasHighlight ? BodyBox.BackColor : Palette.HighlightBg;
        BodyBox.Focus();
        ScheduleSave();
    }

    void ShowTextStyleMenu()
    {
        if (BodyBox.ReadOnly) return;
        var menu = MakeMenu();
        AddMenuItem(menu.Items, "Заголовок", delegate { ApplyTextSize(21f, FontStyle.Bold); });
        AddMenuItem(menu.Items, "Подзаголовок", delegate { ApplyTextSize(16f, FontStyle.Bold); });
        AddMenuItem(menu.Items, "Подзаголовок 2", delegate { ApplyTextSize(14f, FontStyle.Bold); });
        AddMenuItem(menu.Items, "Основной текст", delegate { ApplyTextSize(12.5f * Data.FontScale / 100f, FontStyle.Regular); });
        AddMenuItem(menu.Items, "Моноширинный", delegate { ApplyFontFamily(AppFonts.MonoFamily, 11.5f * Data.FontScale / 100f, FontStyle.Regular); });
        AddMenuItem(menu.Items, "Цитата", delegate { ApplyQuoteStyle(); });
        menu.Show(StyleMenuBtn, new Point(0, StyleMenuBtn.Height));
    }

    void ApplyTextSize(float size, FontStyle style)
    {
        if (BodyBox.ReadOnly) return;
        if (BodyBox.SelectionLength == 0)
        {
            int start = LineStart(BodyBox.SelectionStart), end = BodyBox.Text.IndexOf('\n', start);
            BodyBox.Select(start, (end < 0 ? BodyBox.TextLength : end) - start);
        }
        using (var font = AppFonts.HeadingFont(Data.FontChoice, size, style)) BodyBox.SelectionFont = font;
        BodyBox.SelectionIndent = 0;
        BodyBox.Focus();
        ScheduleSave();
    }

    void ApplyFontFamily(string family, float size, FontStyle style)
    {
        if (BodyBox.ReadOnly) return;
        if (BodyBox.SelectionLength == 0)
        {
            int start = LineStart(BodyBox.SelectionStart), end = BodyBox.Text.IndexOf('\n', start);
            BodyBox.Select(start, (end < 0 ? BodyBox.TextLength : end) - start);
        }
        using (var font = new Font(family, size, style)) BodyBox.SelectionFont = font;
        BodyBox.Focus();
        ScheduleSave();
    }

    void ApplyQuoteStyle()
    {
        if (BodyBox.ReadOnly) return;
        int start = LineStart(BodyBox.SelectionStart), end = BodyBox.Text.IndexOf('\n', start);
        BodyBox.Select(start, (end < 0 ? BodyBox.TextLength : end) - start);
        using (var font = ScaledBodyFont(FontStyle.Italic)) BodyBox.SelectionFont = font;
        BodyBox.SelectionIndent = 20;
        BodyBox.SelectionColor = Palette.TextSecondary;
        BodyBox.Focus();
        ScheduleSave();
    }

    void ToggleBullets()
    {
        if (BodyBox.ReadOnly) return;
        BodyBox.SelectionBullet = !BodyBox.SelectionBullet;
        BodyBox.Focus();
        ScheduleSave();
    }

    void InsertNumberedItem()
    {
        if (BodyBox.ReadOnly) return;
        int start = LineStart(BodyBox.SelectionStart);
        BodyBox.Select(start, 0);
        BodyBox.SelectedText = "1. ";
        BodyBox.Focus();
        ScheduleSave();
    }

    void InsertHorizontalLine()
    {
        if (BodyBox.ReadOnly) return;
        int pos = BodyBox.SelectionStart;
        string prefix = (pos > 0 && BodyBox.Text[pos - 1] != '\n') ? "\n" : "";
        BodyBox.SelectedText = prefix + "────────────────────────────\n";
        BodyBox.Focus();
        ScheduleSave();
    }

    void InsertDateStamp()
    {
        if (BodyBox.ReadOnly) return;
        BodyBox.SelectedText = DateTime.Now.ToString("dd.MM.yyyy HH:mm", Russian) + " ";
        BodyBox.Focus();
        ScheduleSave();
    }

    int LineStart(int offset)
    {
        string text = BodyBox.Text;
        return offset <= 0 || text.Length == 0 ? 0 : text.LastIndexOf('\n', Math.Min(offset - 1, text.Length - 1)) + 1;
    }

    bool IsChecklist(int start)
    {
        string text = BodyBox.Text;
        if (start + 1 >= text.Length) return false;
        char c = text[start];
        return (c == '○' || c == '●' || c == '☐' || c == '☑') && text[start + 1] == ' ';
    }

    bool IsLineChecked(int start)
    {
        string text = BodyBox.Text;
        if (start < 0 || start >= text.Length) return false;
        return text[start] == '●' || text[start] == '☑';
    }

    void ApplyChecklistLineStyle(int start)
    {
        if (!IsChecklist(start)) return;
        int nextNl = BodyBox.Text.IndexOf('\n', start);
        int end = nextNl < 0 ? BodyBox.TextLength : nextNl;
        int textStart = start + 2;
        if (textStart >= end) return;

        bool checkedItem = IsLineChecked(start);
        int savedSel = BodyBox.SelectionStart;
        int savedLen = BodyBox.SelectionLength;

        BodyBox.Select(start, 1);
        BodyBox.SelectionColor = checkedItem ? Palette.Accent : Palette.TextSecondary;

        BodyBox.Select(textStart, end - textStart);
        uint strikeBit = (uint)FontStyle.Strikeout;
        var next = new NativeWindowHelper.CharacterFormat
        {
            Size = (uint)Marshal.SizeOf(typeof(NativeWindowHelper.CharacterFormat)),
            Mask = strikeBit,
            Effects = checkedItem ? strikeBit : 0
        };
        NativeWindowHelper.SendMessage(BodyBox.Handle, 0x0444, new IntPtr(1), ref next);
        BodyBox.SelectionColor = checkedItem ? Palette.TextMuted : Palette.TextPrimary;

        BodyBox.Select(savedSel, savedLen);
    }

    void InsertChecklist()
    {
        if (BodyBox.ReadOnly) return;
        int start = LineStart(BodyBox.SelectionStart), cursor = BodyBox.SelectionStart, length = BodyBox.SelectionLength;
        bool existing = IsChecklist(start);
        BodyBox.Select(start, existing ? 2 : 0);
        BodyBox.SelectedText = existing ? "" : "○ ";
        BodyBox.Select(Math.Max(start, cursor + (existing ? -2 : 2)), length);
        BodyBox.Focus();
    }

    void ToggleCheck(int start)
    {
        if (!IsChecklist(start)) return;
        int position = BodyBox.SelectionStart, length = BodyBox.SelectionLength;
        bool nowChecked = !IsLineChecked(start);
        BodyBox.Select(start, 1);
        BodyBox.SelectedText = nowChecked ? "●" : "○";
        ApplyChecklistLineStyle(start);
        BodyBox.Select(Math.Min(position, BodyBox.TextLength), length);
        TypingSoundEngine.PlayPop(Data.SoundMode);
        ScheduleSave();
    }

    void BodyKeyPress(object sender, KeyPressEventArgs e)
    {
        if (Loading || BodyBox.ReadOnly) return;
        if (e.KeyChar == '=' && !Data.AutoFormatDisabled && BodyBox.SelectionLength == 0)
        {
            if (TryRunInlineCalculator())
            {
                e.Handled = true;
                return;
            }
        }
        if (!char.IsControl(e.KeyChar) || e.KeyChar == '\r' || e.KeyChar == '\b')
        {
            TypingSoundEngine.PlayKey(Data.SoundMode, e.KeyChar == '\r');
        }
    }

    bool TryRunInlineCalculator()
    {
        int caret = BodyBox.SelectionStart;
        int lineStart = LineStart(caret);
        if (caret <= lineStart) return false;
        string before = BodyBox.Text.Substring(lineStart, caret - lineStart);
        string result;
        bool needsLeadingSpace;
        if (!MathEvaluator.TryExtractAndEvaluate(before, out result, out needsLeadingSpace)) return false;

        string eqPart = needsLeadingSpace ? " = " : "= ";
        BodyBox.SelectionColor = Palette.TextPrimary;
        BodyBox.SelectedText = eqPart;
        int resStart = BodyBox.SelectionStart;
        BodyBox.SelectionColor = Palette.Accent;
        BodyBox.SelectedText = result;
        int afterRes = resStart + result.Length;
        BodyBox.Select(afterRes, 0);
        BodyBox.SelectionColor = Palette.TextPrimary;
        BodyBox.SelectedText = " ";
        TypingSoundEngine.PlayPop(Data.SoundMode);
        ScheduleSave();
        return true;
    }

    bool TryApplyInlineMarkdown(int lineStart, int caret)
    {
        if (caret <= lineStart + 2) return false;
        string line = BodyBox.Text.Substring(lineStart, caret - lineStart);
        string[] markers = new string[] { "**", "~~", "`", "*" };
        for (int m = 0; m < markers.Length; m++)
        {
            string tok = markers[m];
            if (!line.EndsWith(tok, StringComparison.Ordinal) || line.Length <= tok.Length * 2) continue;
            int closePos = line.Length - tok.Length;
            int openPos = line.LastIndexOf(tok, closePos - 1, StringComparison.Ordinal);
            if (openPos < 0) continue;
            string inner = line.Substring(openPos + tok.Length, closePos - openPos - tok.Length);
            if (inner.Length == 0 || inner.StartsWith(" ") || inner.EndsWith(" ")) continue;
            if (tok == "*" && char.IsDigit(inner[0])) continue;

            int absStart = lineStart + openPos;
            int absLen = tok.Length * 2 + inner.Length;
            BodyBox.Select(absStart, absLen);
            BodyBox.SelectedText = inner + " ";
            BodyBox.Select(absStart, inner.Length);
            if (tok == "**")
            {
                using (var bf = ScaledBodyFont(FontStyle.Bold)) BodyBox.SelectionFont = bf;
            }
            else if (tok == "*")
            {
                using (var itf = ScaledBodyFont(FontStyle.Italic)) BodyBox.SelectionFont = itf;
            }
            else if (tok == "~~")
            {
                using (var stf = ScaledBodyFont(FontStyle.Strikeout)) BodyBox.SelectionFont = stf;
            }
            else
            {
                using (var mf = new Font(AppFonts.MonoFamily, 11f * Data.FontScale / 100f, FontStyle.Regular)) BodyBox.SelectionFont = mf;
            }
            BodyBox.Select(absStart + inner.Length + 1, 0);
            using (var rf = ScaledBodyFont(FontStyle.Regular)) BodyBox.SelectionFont = rf;
            ScheduleSave();
            return true;
        }
        return false;
    }

    void BodyMouseDown(object sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || BodyBox.ReadOnly || BodyBox.TextLength == 0) return;
        int start = LineStart(BodyBox.GetCharIndexFromPosition(e.Location));
        if (!IsChecklist(start)) return;
        Point cell = BodyBox.GetPositionFromCharIndex(start);
        Point next = BodyBox.GetPositionFromCharIndex(start + 1);
        if (e.X >= cell.X - 4 && e.X <= next.X + 4 && e.Y >= cell.Y && e.Y <= cell.Y + BodyBox.Font.Height + 6)
            BeginInvoke((Action)delegate { if (!BodyBox.ReadOnly && IsChecklist(start)) ToggleCheck(start); });
    }

    void BodyKeyDown(object sender, KeyEventArgs e)
    {
        if (BodyBox.ReadOnly) return;
        if (e.KeyCode == Keys.Space && !e.Control && !e.Alt && !e.Shift && BodyBox.SelectionLength == 0)
        {
            int lineStart = LineStart(BodyBox.SelectionStart);
            int caret = BodyBox.SelectionStart;
            string prefix = BodyBox.Text.Substring(lineStart, caret - lineStart);
            if (prefix == "[]")
            {
                BodyBox.Select(lineStart, 2);
                BodyBox.SelectedText = "○ ";
                TypingSoundEngine.PlayKey(Data.SoundMode, false);
                e.SuppressKeyPress = true;
                return;
            }
            if (!Data.AutoFormatDisabled)
            {
                if (prefix == "#" || prefix == "##" || prefix == "###")
                {
                    float sz = prefix == "#" ? 21f : (prefix == "##" ? 16f : 14f);
                    BodyBox.Select(lineStart, prefix.Length);
                    BodyBox.SelectedText = "";
                    using (var hf = AppFonts.HeadingFont(Data.FontChoice, sz, FontStyle.Bold)) BodyBox.SelectionFont = hf;
                    TypingSoundEngine.PlayKey(Data.SoundMode, false);
                    e.SuppressKeyPress = true;
                    return;
                }
                if (prefix == "-" || prefix == "*")
                {
                    BodyBox.Select(lineStart, 1);
                    BodyBox.SelectedText = "";
                    BodyBox.SelectionBullet = true;
                    TypingSoundEngine.PlayKey(Data.SoundMode, false);
                    e.SuppressKeyPress = true;
                    return;
                }
                if (prefix == ">")
                {
                    BodyBox.Select(lineStart, 1);
                    BodyBox.SelectedText = "";
                    using (var qf = ScaledBodyFont(FontStyle.Italic)) BodyBox.SelectionFont = qf;
                    BodyBox.SelectionIndent = 20;
                    BodyBox.SelectionColor = Palette.TextSecondary;
                    TypingSoundEngine.PlayKey(Data.SoundMode, false);
                    e.SuppressKeyPress = true;
                    return;
                }
                if (TryApplyInlineMarkdown(lineStart, caret))
                {
                    TypingSoundEngine.PlayKey(Data.SoundMode, false);
                    e.SuppressKeyPress = true;
                    return;
                }
            }
        }
        if (e.KeyCode != Keys.Enter || e.Alt || e.Shift) return;
        int start = LineStart(BodyBox.SelectionStart);
        if (!Data.AutoFormatDisabled && !e.Control && BodyBox.SelectionLength == 0)
        {
            int nextNl = BodyBox.Text.IndexOf('\n', start);
            int lineEnd = nextNl < 0 ? BodyBox.TextLength : nextNl;
            string lineText = BodyBox.Text.Substring(start, lineEnd - start).TrimEnd('\r');
            if ((lineText == "---" || lineText == "***") && BodyBox.SelectionStart == lineEnd)
            {
                BodyBox.Select(start, lineEnd - start);
                BodyBox.SelectedText = "────────────────────────────\n";
                TypingSoundEngine.PlayKey(Data.SoundMode, true);
                e.SuppressKeyPress = true;
                return;
            }
            if (!IsChecklist(start) && BodyBox.SelectionStart == lineEnd && BodyBox.SelectionFont != null && BodyBox.SelectionFont.Size >= 14f)
            {
                BodyBox.SelectedText = "\n";
                using (var nf = ScaledBodyFont(FontStyle.Regular)) BodyBox.SelectionFont = nf;
                BodyBox.SelectionColor = Palette.TextPrimary;
                BodyBox.SelectionIndent = 0;
                TypingSoundEngine.PlayKey(Data.SoundMode, true);
                e.SuppressKeyPress = true;
                return;
            }
        }
        if (!IsChecklist(start)) return;
        if (e.Control)
        {
            ToggleCheck(start);
        }
        else if (BodyBox.SelectionLength == 0 && BodyBox.SelectionStart >= start + 2)
        {
            string text = BodyBox.Text;
            if (start + 2 == text.Length || text[start + 2] == '\n')
            {
                BodyBox.Select(start, 2);
                BodyBox.SelectedText = "";
            }
            else
            {
                BodyBox.SelectedText = "\n○ ";
            }
        }
        else return;
        TypingSoundEngine.PlayKey(Data.SoundMode, true);
        e.SuppressKeyPress = true;
    }

    void TogglePinCurrent()
    {
        TogglePin(CurrentNote());
    }

    void TogglePin(NoteItem note)
    {
        if (note == null || note.Deleted) return;
        SaveBeforeSwitch();
        note.Pinned = !note.Pinned;
        if (Filter == "pinned" && !note.Pinned && note.Id == SelectedId)
        {
            SelectedId = VisibleNotes().Select(n => n.Id).FirstOrDefault();
            Data.LastNote = SelectedId;
            RefreshEditor();
        }
        Persist();
        RefreshNotes();
        RefreshNavCounts();
        UpdateToolbarState();
    }

    void DuplicateNote(NoteItem note)
    {
        if (note == null || note.Deleted) return;
        SaveBeforeSwitch();
        long now = DateTimeOffset.Now.ToUnixTimeMilliseconds();
        var copy = new NoteItem
        {
            Id = Guid.NewGuid().ToString(),
            Title = (string.IsNullOrWhiteSpace(note.Title) ? "Новая заметка" : note.Title) + " (копия)",
            Body = note.Body,
            BodyRtf = note.BodyRtf,
            Folder = note.Folder,
            Pinned = false,
            Deleted = false,
            Created = now,
            Updated = now
        };
        Data.Notes.Add(copy);
        SelectedId = Data.LastNote = copy.Id;
        Persist();
        RefreshEverything();
    }

    void DeleteSelected()
    {
        SaveBeforeSwitch();
        var note = CurrentNote();
        if (note == null || note.Deleted) return;
        note.Deleted = true;
        note.Pinned = false;
        note.DeletedAt = DateTimeOffset.Now.ToUnixTimeMilliseconds();
        SelectedId = VisibleNotes().Select(n => n.Id).FirstOrDefault();
        Data.LastNote = SelectedId;
        Persist();
        RefreshEverything();
    }

    void RestoreSelected()
    {
        var note = CurrentNote();
        if (note == null || !note.Deleted) return;
        note.Deleted = false;
        note.DeletedAt = 0;
        Data.LastNote = note.Id;
        Filter = "all";
        Persist();
        RefreshEverything();
    }

    void DeletePermanently(NoteItem note)
    {
        if (note == null) return;
        if (MessageBox.Show(this, "Удалить заметку «" + DisplayTitle(note) + "» навсегда?", "Удаление", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        Data.Notes.Remove(note);
        if (SelectedId == note.Id)
            SelectedId = VisibleNotes().Select(n => n.Id).FirstOrDefault();
        Persist();
        RefreshEverything();
    }

    void EmptyTrash()
    {
        int count = Data.Notes.Count(n => n.Deleted);
        if (count == 0) return;
        if (MessageBox.Show(this, "Удалить навсегда все заметки в корзине (" + count + ")?", "Очистить корзину", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        Data.Notes.RemoveAll(n => n.Deleted);
        if (Filter == "trash") SelectedId = null;
        Persist();
        RefreshEverything();
    }

    void ShowShareMenu()
    {
        var n = CurrentNote();
        if (n == null || IsNoteCurrentlyLocked(n)) return;
        var menu = MakeMenu();
        AddMenuItem(menu.Items, "Экспорт в файл (.txt, .md, .html, .rtf)…", ExportSelected);
        AddMenuItem(menu.Items, "Копировать как Markdown", delegate { CopyNoteAsMarkdown(n); });
        menu.Items.Add(new ToolStripSeparator());
        AddMenuItem(menu.Items, "Печать… (Ctrl+P)", PrintSelected);
        menu.Show(ShareBtn, new Point(ShareBtn.Width, ShareBtn.Height), ToolStripDropDownDirection.BelowLeft);
    }

    void CopyNoteAsMarkdown(NoteItem note)
    {
        if (note == null || IsNoteCurrentlyLocked(note)) return;
        SaveBeforeSwitch();
        Clipboard.SetText(NoteToMarkdown(note));
        SaveLabel.Text = "Скопировано в Markdown";
    }

    static string NoteToMarkdown(NoteItem n)
    {
        var sb = new StringBuilder();
        sb.Append("# ").AppendLine(DisplayTitle(n));
        sb.AppendLine();
        string body = NoteHelpers.NormalizeChecklists(n.Body ?? "");
        string[] lines = body.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].TrimEnd('\r');
            if (line.StartsWith("○ ", StringComparison.Ordinal))
                sb.Append("- [ ] ").AppendLine(line.Substring(2));
            else if (line.StartsWith("● ", StringComparison.Ordinal))
                sb.Append("- [x] ").AppendLine(line.Substring(2));
            else
                sb.AppendLine(line);
        }
        return sb.ToString();
    }

    static string NoteToHtml(NoteItem n)
    {
        string title = WebUtility.HtmlEncode(DisplayTitle(n));
        string body = NoteHelpers.NormalizeChecklists(n.Body ?? "");
        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html><html lang=\"ru\"><head><meta charset=\"utf-8\">");
        sb.Append("<title>").Append(title).AppendLine("</title>");
        sb.AppendLine("<style>body{font-family:-apple-system,'Segoe UI',sans-serif;max-width:720px;margin:48px auto;padding:0 24px;color:#1d1d1f;line-height:1.6;}h1{font-size:28px;margin-bottom:4px;}.meta{color:#8e8e93;font-size:13px;margin-bottom:24px;}.done{text-decoration:line-through;color:#8e8e93;}</style>");
        sb.AppendLine("</head><body>");
        sb.Append("<h1>").Append(title).AppendLine("</h1>");
        sb.Append("<div class=\"meta\">").Append(WebUtility.HtmlEncode(NoteHelpers.FormatFullDate(n.Updated))).Append(" · ").Append(WebUtility.HtmlEncode(n.Folder)).AppendLine("</div>");
        string[] lines = body.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].TrimEnd('\r');
            if (line.StartsWith("○ ", StringComparison.Ordinal))
                sb.Append("<div>&#9711; ").Append(WebUtility.HtmlEncode(line.Substring(2))).AppendLine("</div>");
            else if (line.StartsWith("● ", StringComparison.Ordinal))
                sb.Append("<div class=\"done\">&#9679; ").Append(WebUtility.HtmlEncode(line.Substring(2))).AppendLine("</div>");
            else if (line.Length == 0)
                sb.AppendLine("<br>");
            else
                sb.Append("<p>").Append(WebUtility.HtmlEncode(line)).AppendLine("</p>");
        }
        sb.AppendLine("</body></html>");
        return sb.ToString();
    }

    void ExportSelected()
    {
        SaveBeforeSwitch();
        var n = Data.Notes.FirstOrDefault(x => x.Id == SelectedId);
        if (n == null || IsNoteCurrentlyLocked(n)) return;
        using (var dialog = new SaveFileDialog
        {
            Filter = "Markdown (*.md)|*.md|HTML-страница (*.html)|*.html|Текстовый файл (*.txt)|*.txt|Документ RTF (*.rtf)|*.rtf",
            FileName = SafeFileName(DisplayTitle(n)),
            RestoreDirectory = true
        })
        {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                string ext = Path.GetExtension(dialog.FileName).ToLowerInvariant();
                if (ext == ".md") File.WriteAllText(dialog.FileName, NoteToMarkdown(n), Encoding.UTF8);
                else if (ext == ".html" || ext == ".htm") File.WriteAllText(dialog.FileName, NoteToHtml(n), Encoding.UTF8);
                else if (ext == ".rtf") File.WriteAllText(dialog.FileName, !string.IsNullOrEmpty(n.BodyRtf) ? n.BodyRtf : BodyBox.Rtf, Encoding.UTF8);
                else File.WriteAllText(dialog.FileName, (n.Title ?? "") + Environment.NewLine + Environment.NewLine + (n.Body ?? ""), Encoding.UTF8);
                SaveLabel.Text = "Экспортировано";
            }
            catch (Exception e)
            {
                MessageBox.Show(this, e.Message, "Не удалось экспортировать заметку", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    void PrintSelected()
    {
        var n = CurrentNote();
        if (n == null || IsNoteCurrentlyLocked(n)) return;
        SaveBeforeSwitch();
        string fullText = DisplayTitle(n) + "\n" + NoteHelpers.FormatFullDate(n.Updated) + "\n\n" + (n.Body ?? "");
        int charIndex = 0;
        using (var doc = new PrintDocument { DocumentName = DisplayTitle(n) })
        {
            doc.PrintPage += delegate(object sender, PrintPageEventArgs e)
            {
                int charsFitted, linesFilled;
                using (var printFont = new Font("Segoe UI", 11f))
                {
                    e.Graphics.MeasureString(fullText.Substring(charIndex), printFont, e.MarginBounds.Size, StringFormat.GenericTypographic, out charsFitted, out linesFilled);
                    e.Graphics.DrawString(fullText.Substring(charIndex), printFont, Brushes.Black, e.MarginBounds, StringFormat.GenericTypographic);
                }
                charIndex += charsFitted;
                e.HasMorePages = charIndex < fullText.Length;
            };
            using (var dlg = new PrintDialog { Document = doc, UseEXDialog = true })
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    try { doc.Print(); }
                    catch (Exception ex) { MessageBox.Show(this, ex.Message, "Ошибка печати", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                }
            }
        }
    }

    void BackupNotes()
    {
        SaveBeforeSwitch();
        using (var dialog = new SaveFileDialog
        {
            Filter = "Резервная копия (*.json)|*.json",
            FileName = "Листок-" + DateTime.Now.ToString("yyyy-MM-dd") + ".json",
            RestoreDirectory = true
        })
        {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                File.WriteAllText(dialog.FileName, Json.Serialize(Data), Encoding.UTF8);
                SaveLabel.Text = "Копия сохранена";
            }
            catch (Exception e)
            {
                MessageBox.Show(this, e.Message, "Не удалось сохранить копию", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    void ImportBackup()
    {
        using (var dialog = new OpenFileDialog { Filter = "Резервная копия (*.json)|*.json", RestoreDirectory = true })
        {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            NotesData backup = ReadNotes(dialog.FileName);
            if (backup == null || backup.Notes == null || backup.Folders == null)
            {
                MessageBox.Show(this, "Файл резервной копии не удалось прочитать.", "Импорт заметок", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            SaveBeforeSwitch();
            var ids = new HashSet<string>(Data.Notes.Select(n => n.Id));
            int added = 0;
            foreach (NoteItem note in backup.Notes)
            {
                if (note == null || string.IsNullOrWhiteSpace(note.Id) || !ids.Add(note.Id)) continue;
                if (string.IsNullOrWhiteSpace(note.Folder)) note.Folder = Data.Folders[0];
                if (note.Updated < 0 || note.Updated > 253402300799999L) note.Updated = 0;
                if (note.Created <= 0) note.Created = note.Updated;
                string folder = Data.Folders.FirstOrDefault(f => string.Equals(f, note.Folder, StringComparison.CurrentCultureIgnoreCase));
                if (folder == null) Data.Folders.Add(note.Folder);
                else note.Folder = folder;
                Data.Notes.Add(note);
                added++;
            }
            foreach (string folder in backup.Folders)
                if (!string.IsNullOrWhiteSpace(folder) && !Data.Folders.Contains(folder, StringComparer.CurrentCultureIgnoreCase))
                    Data.Folders.Add(folder);

            if (StorageUnavailable)
            {
                StorageUnavailable = false;
                RecoveringStorage = true;
            }
            Persist();
            SwitchTo("all");
            if (!PendingWrite) SaveLabel.Text = "Импортировано заметок: " + added;
        }
    }

    void SetColorTag(NoteItem note, string colorTag)
    {
        if (note == null) return;
        SaveBeforeSwitch();
        note.ColorTag = string.IsNullOrEmpty(colorTag) ? null : colorTag;
        Persist();
        RefreshNotes();
    }

    void UpdateTimerLabel()
    {
        if (TimerBtn == null) return;
        int m = PomodoroSecondsLeft / 60;
        int s = PomodoroSecondsLeft % 60;
        TimerBtn.Text = m.ToString("00") + ":" + s.ToString("00");
        TimerBtn.Active = PomodoroRunning;
        TimerBtn.ForeColor = PomodoroRunning ? Palette.Accent : Palette.TextMuted;
        TimerBtn.Invalidate();
    }

    void TogglePomodoro()
    {
        if (PomodoroRunning)
        {
            PomodoroRunning = false;
            PomodoroTimer.Stop();
        }
        else
        {
            if (PomodoroSecondsLeft <= 0) PomodoroSecondsLeft = PomodoroMinutes * 60;
            PomodoroRunning = true;
            PomodoroTimer.Start();
        }
        UpdateTimerLabel();
    }

    void TickPomodoro()
    {
        if (!PomodoroRunning) return;
        PomodoroSecondsLeft--;
        if (PomodoroSecondsLeft <= 0)
        {
            PomodoroSecondsLeft = 0;
            PomodoroRunning = false;
            PomodoroTimer.Stop();
            try { System.Media.SystemSounds.Asterisk.Play(); } catch { }
            SaveLabel.Text = "Таймер завершён — сделайте перерыв";
        }
        UpdateTimerLabel();
    }

    void SetPomodoroMinutes(int mins)
    {
        PomodoroRunning = false;
        PomodoroTimer.Stop();
        PomodoroMinutes = mins;
        PomodoroSecondsLeft = mins * 60;
        UpdateTimerLabel();
    }

    void ShowTimerMenu()
    {
        var menu = MakeMenu();
        AddMenuItem(menu.Items, PomodoroRunning ? "Пауза" : "Старт", TogglePomodoro);
        menu.Items.Add(new ToolStripSeparator());
        AddMenuItem(menu.Items, "15 минут", delegate { SetPomodoroMinutes(15); }).Checked = PomodoroMinutes == 15;
        AddMenuItem(menu.Items, "25 минут (Помодоро)", delegate { SetPomodoroMinutes(25); }).Checked = PomodoroMinutes == 25;
        AddMenuItem(menu.Items, "45 минут (Глубокий фокус)", delegate { SetPomodoroMinutes(45); }).Checked = PomodoroMinutes == 45;
        menu.Items.Add(new ToolStripSeparator());
        AddMenuItem(menu.Items, "Сбросить", delegate { SetPomodoroMinutes(PomodoroMinutes); });
        menu.Show(TimerBtn, new Point(0, -menu.Height));
    }

    void ShowTemplatesMenu()
    {
        var menu = MakeMenu();
        AddMenuItem(menu.Items, "План на день", delegate { CreateFromTemplate("daily"); });
        AddMenuItem(menu.Items, "Встреча / созвон", delegate { CreateFromTemplate("meeting"); });
        AddMenuItem(menu.Items, "Конспект и учёба", delegate { CreateFromTemplate("study"); });
        AddMenuItem(menu.Items, "Список дел", delegate { CreateFromTemplate("todo"); });
        AddMenuItem(menu.Items, "Итоги недели", delegate { CreateFromTemplate("weekly"); });
        menu.Show(TemplateBtn, new Point(TemplateBtn.Width, TemplateBtn.Height), ToolStripDropDownDirection.BelowLeft);
    }

    void CreateFromTemplate(string key)
    {
        SaveBeforeSwitch();
        if (Filter == "trash" || Filter == "pinned" || Filter == "locked" || Filter.StartsWith("tag:")) Filter = "all";
        SearchBox.Clear();
        string folder = Filter.StartsWith("folder:") ? Filter.Substring(7) : (Data.Folders.Count == 0 ? "Заметки" : Data.Folders[0]);
        long now = DateTimeOffset.Now.ToUnixTimeMilliseconds();
        string today = DateTime.Now.ToString("d MMMM", Russian);

        string title = "Новая заметка";
        string body = "";
        if (key == "daily")
        {
            title = "План на день — " + today;
            body = "Главный фокус дня:\n○ \n\nЗадачи:\n○ \n○ \n○ \n\nЗаметки и мысли:\n\n#день";
        }
        else if (key == "meeting")
        {
            title = "Встреча — " + today;
            body = "Участники:\n\nПовестка:\n○ \n○ \n\nКлючевые решения:\n\nСледующие шаги:\n○ \n\n#встреча";
        }
        else if (key == "study")
        {
            title = "Конспект — " + today;
            body = "Тема:\n\nКлючевые тезисы:\n• \n• \n\nВопросы для повторения:\n○ \n\nИсточник:\n\n#учёба";
        }
        else if (key == "todo")
        {
            title = "Список дел";
            body = "Срочно:\n○ \n○ \n\nВ планах:\n○ \n○ \n\n#дела";
        }
        else if (key == "weekly")
        {
            title = "Итоги недели — " + today;
            body = "Главные достижения:\n• \n• \n\nЧто можно улучшить:\n• \n\nПриоритеты следующей недели:\n○ \n○ \n\n#неделя";
        }

        var n = new NoteItem
        {
            Id = Guid.NewGuid().ToString(),
            Title = title,
            Body = body,
            Folder = folder,
            Created = now,
            Updated = now
        };
        Data.Notes.Add(n);
        SelectedId = Data.LastNote = n.Id;
        Persist();
        RefreshEverything();
        BodyBox.Focus();
    }

    void ShowNoteInfoDialog()
    {
        var n = CurrentNote();
        if (n == null || IsNoteCurrentlyLocked(n)) return;
        SaveBeforeSwitch();
        string text = BodyBox.Text ?? "";
        int words = NoteHelpers.WordCount(text);
        int chars = text.Length;
        int lines = string.IsNullOrEmpty(text) ? 0 : text.Split('\n').Length;
        int mins = NoteHelpers.ReadingMinutes(words);
        int done, total;
        NoteHelpers.ChecklistStats(text, out done, out total);
        List<string> tags = NoteHelpers.ExtractTags((n.Title ?? "") + "\n" + text);

        using (var d = new Form
        {
            Text = "Статистика заметки",
            FormBorderStyle = FormBorderStyle.FixedDialog,
            ClientSize = new Size(370, 290),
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
            int y = 18;
            Action<string, string> addRow = delegate(string k, string v)
            {
                var lk = new Label { Text = k, Location = new Point(20, y), Size = new Size(140, 22), ForeColor = Palette.TextMuted, Font = DetailFont };
                var lv = new Label { Text = v, Location = new Point(165, y), Size = new Size(185, 22), ForeColor = Palette.TextPrimary, Font = UiFont, AutoEllipsis = true };
                d.Controls.Add(lk);
                d.Controls.Add(lv);
                y += 26;
            };

            addRow("Папка:", n.Folder);
            addRow("Создано:", NoteHelpers.FormatFullDate(n.Created > 0 ? n.Created : n.Updated));
            addRow("Изменено:", NoteHelpers.FormatFullDate(n.Updated));
            addRow("Слов / Знаков:", words + " / " + chars);
            addRow("Строк:", lines.ToString());
            addRow("Время чтения:", "~" + mins + " мин");
            addRow("Чек-лист:", total > 0 ? (done + " из " + total) : "Нет");
            addRow("Теги:", tags.Count > 0 ? string.Join(" ", tags.Select(t => "#" + t).ToArray()) : "Нет");

            var ok = new IconButton
            {
                Text = "Готово",
                Location = new Point(252, 240),
                Size = new Size(96, 32),
                Radius = 7,
                Font = UiSemiFont,
                DialogResult = DialogResult.OK,
                NormalBack = Palette.Accent,
                HoverBack = Palette.AccentHover,
                ForeColor = Palette.Dark ? Color.FromArgb(28, 24, 12) : Color.White,
                IconColor = Palette.Dark ? Color.FromArgb(28, 24, 12) : Color.White
            };
            d.Controls.Add(ok);
            d.AcceptButton = ok;
            d.CancelButton = ok;
            d.ShowDialog(this);
        }
    }

    sealed class PaletteAction
    {
        public string Kind;
        public string Title;
        public string Subtitle;
        public Action Run;
    }

    void ShowCommandPalette()
    {
        var actions = new List<PaletteAction>();
        actions.Add(new PaletteAction { Kind = "Команда", Title = "Создать новую заметку", Subtitle = "Ctrl+N", Run = CreateNote });
        actions.Add(new PaletteAction { Kind = "Команда", Title = "Быстрая заметка (Quick Note)", Subtitle = "Ctrl+Alt+N", Run = OpenQuickNoteWindow });
        actions.Add(new PaletteAction { Kind = "Команда", Title = "Скопировать всю заметку", Subtitle = "Ctrl+Shift+C", Run = CopyAllNote });
        actions.Add(new PaletteAction { Kind = "Команда", Title = "Вставить таблицу 3 × 3", Subtitle = "Ctrl+Shift+M", Run = delegate { InsertTable(3, 3, true); } });
        actions.Add(new PaletteAction { Kind = "Команда", Title = "Режим фокуса", Subtitle = "F11", Run = ToggleFocusMode });
        actions.Add(new PaletteAction { Kind = "Команда", Title = "Поверх всех окон", Subtitle = "Ctrl+Shift+T", Run = ToggleAlwaysOnTop });
        actions.Add(new PaletteAction { Kind = "Команда", Title = "Показать / скрыть боковую панель", Subtitle = "Ctrl+\\", Run = ToggleSidebar });
        actions.Add(new PaletteAction { Kind = "Команда", Title = "Статистика текущей заметки", Subtitle = "Ctrl+Shift+I", Run = ShowNoteInfoDialog });
        actions.Add(new PaletteAction { Kind = "Команда", Title = "Справка и горячие клавиши", Subtitle = "F1", Run = ShowAboutAndShortcutsDialog });
        actions.Add(new PaletteAction { Kind = "Команда", Title = "Создать папку", Subtitle = "Боковая панель", Run = CreateFolder });

        actions.Add(new PaletteAction { Kind = "Звук", Title = "Звук: Мягкий клик", Subtitle = "Клавиатура", Run = delegate { SetSoundMode("soft"); } });
        actions.Add(new PaletteAction { Kind = "Звук", Title = "Звук: Печатная машинка", Subtitle = "Классический", Run = delegate { SetSoundMode("typewriter"); } });
        actions.Add(new PaletteAction { Kind = "Звук", Title = "Звук: Выключить", Subtitle = "Тихий режим", Run = delegate { SetSoundMode("off"); } });

        actions.Add(new PaletteAction { Kind = "Шаблон", Title = "План на день", Subtitle = "Задачи и фокус дня", Run = delegate { CreateFromTemplate("daily"); } });
        actions.Add(new PaletteAction { Kind = "Шаблон", Title = "Встреча / созвон", Subtitle = "Повестка и решения", Run = delegate { CreateFromTemplate("meeting"); } });
        actions.Add(new PaletteAction { Kind = "Шаблон", Title = "Конспект и учёба", Subtitle = "Тезисы и вопросы", Run = delegate { CreateFromTemplate("study"); } });
        actions.Add(new PaletteAction { Kind = "Шаблон", Title = "Список дел", Subtitle = "Срочное и планы", Run = delegate { CreateFromTemplate("todo"); } });
        actions.Add(new PaletteAction { Kind = "Шаблон", Title = "Итоги недели", Subtitle = "Ретроспектива", Run = delegate { CreateFromTemplate("weekly"); } });

        actions.Add(new PaletteAction { Kind = "Дизайн", Title = "Как в Windows", Subtitle = "Системная тема", Run = delegate { SetDesign("system"); } });
        actions.Add(new PaletteAction { Kind = "Дизайн", Title = "Apple Светлый", Subtitle = "Классический светлый", Run = delegate { SetDesign("apple-light"); } });
        actions.Add(new PaletteAction { Kind = "Дизайн", Title = "Apple Тёмный", Subtitle = "Классический графит", Run = delegate { SetDesign("apple-dark"); } });
        actions.Add(new PaletteAction { Kind = "Дизайн", Title = "Тёплая бумага", Subtitle = "Книжная сепия", Run = delegate { SetDesign("paper-sepia"); } });
        actions.Add(new PaletteAction { Kind = "Дизайн", Title = "Северный сланец", Subtitle = "Холодный синий", Run = delegate { SetDesign("nordic-slate"); } });
        actions.Add(new PaletteAction { Kind = "Дизайн", Title = "Спокойный лес", Subtitle = "Изумрудно-тёмный", Run = delegate { SetDesign("forest-sage"); } });
        actions.Add(new PaletteAction { Kind = "Дизайн", Title = "Глубокий OLED", Subtitle = "Чистый чёрный", Run = delegate { SetDesign("midnight-oled"); } });

        foreach (string folder in Data.Folders)
        {
            string f = folder;
            actions.Add(new PaletteAction { Kind = "Папка", Title = f, Subtitle = "Открыть папку", Run = delegate { SwitchTo("folder:" + f); } });
        }

        foreach (NoteItem note in Data.Notes.Where(x => !x.Deleted).OrderByDescending(x => x.Updated))
        {
            NoteItem captured = note;
            actions.Add(new PaletteAction { Kind = "Заметка", Title = DisplayTitle(captured), Subtitle = captured.Folder, Run = delegate { if (Filter == "trash") Filter = "all"; OpenNote(captured); RefreshEverything(); } });
        }

        using (var dlg = new Form
        {
            Text = "Быстрый переход",
            FormBorderStyle = FormBorderStyle.FixedDialog,
            ClientSize = new Size(520, 390),
            StartPosition = FormStartPosition.CenterParent,
            MinimizeBox = false,
            MaximizeBox = false,
            ShowInTaskbar = false,
            BackColor = Palette.CardBg,
            ForeColor = Palette.TextPrimary,
            Font = UiFont
        })
        {
            NativeWindowHelper.ApplyDarkTitleBar(dlg.Handle, Palette.Dark);
            var query = new TextBox
            {
                Location = new Point(14, 14),
                Size = new Size(492, 28),
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Palette.InputBg,
                ForeColor = Palette.TextPrimary,
                Font = new Font(AppFonts.UiFamily, 11f)
            };
            NativeWindowHelper.SetCueBanner(query, "Введите название заметки, папки, шаблона или дизайна…");

            var list = new ListBox
            {
                Location = new Point(14, 52),
                Size = new Size(492, 324),
                BorderStyle = BorderStyle.None,
                BackColor = Palette.CardBg,
                ForeColor = Palette.TextPrimary,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 36,
                IntegralHeight = false
            };

            List<PaletteAction> filtered = new List<PaletteAction>(actions);
            Action refilter = delegate
            {
                string q = query.Text.Trim();
                list.BeginUpdate();
                list.Items.Clear();
                filtered.Clear();
                foreach (PaletteAction a in actions)
                {
                    if (q.Length == 0 ||
                        Russian.CompareInfo.IndexOf(a.Title, q, System.Globalization.CompareOptions.IgnoreCase) >= 0 ||
                        Russian.CompareInfo.IndexOf(a.Kind, q, System.Globalization.CompareOptions.IgnoreCase) >= 0 ||
                        Russian.CompareInfo.IndexOf(a.Subtitle, q, System.Globalization.CompareOptions.IgnoreCase) >= 0)
                    {
                        filtered.Add(a);
                        list.Items.Add(a);
                    }
                }
                if (list.Items.Count > 0) list.SelectedIndex = 0;
                list.EndUpdate();
            };

            list.DrawItem += delegate(object s, DrawItemEventArgs e)
            {
                if (e.Index < 0 || e.Index >= filtered.Count) return;
                PaletteAction item = filtered[e.Index];
                bool sel = (e.State & DrawItemState.Selected) != 0;
                Color bg = sel ? Palette.SidebarSelected : Palette.CardBg;
                using (var b = new SolidBrush(bg)) e.Graphics.FillRectangle(b, e.Bounds);

                TextFormatFlags tf = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
                var kindRect = new Rectangle(e.Bounds.Left + 8, e.Bounds.Top + 4, 72, e.Bounds.Height - 8);
                TextRenderer.DrawText(e.Graphics, item.Kind, DetailFont, kindRect, Palette.Accent, tf);
                var titleRect = new Rectangle(e.Bounds.Left + 84, e.Bounds.Top + 2, e.Bounds.Width - 200, e.Bounds.Height - 4);
                TextRenderer.DrawText(e.Graphics, item.Title, UiSemiFont, titleRect, Palette.TextPrimary, tf);
                var subRect = new Rectangle(e.Bounds.Right - 115, e.Bounds.Top + 2, 107, e.Bounds.Height - 4);
                TextRenderer.DrawText(e.Graphics, item.Subtitle, DetailFont, subRect, Palette.TextMuted, tf | TextFormatFlags.Right);
            };

            Action runSelected = delegate
            {
                int idx = list.SelectedIndex;
                if (idx < 0 || idx >= filtered.Count) return;
                PaletteAction chosen = filtered[idx];
                dlg.DialogResult = DialogResult.OK;
                dlg.Close();
                chosen.Run();
            };

            query.TextChanged += delegate { refilter(); };
            query.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Down && list.Items.Count > 0)
                {
                    list.SelectedIndex = Math.Min(list.Items.Count - 1, list.SelectedIndex + 1);
                    e.SuppressKeyPress = true;
                }
                else if (e.KeyCode == Keys.Up && list.Items.Count > 0)
                {
                    list.SelectedIndex = Math.Max(0, list.SelectedIndex - 1);
                    e.SuppressKeyPress = true;
                }
                else if (e.KeyCode == Keys.Enter)
                {
                    runSelected();
                    e.SuppressKeyPress = true;
                }
                else if (e.KeyCode == Keys.Escape)
                {
                    dlg.Close();
                    e.SuppressKeyPress = true;
                }
            };
            list.DoubleClick += delegate { runSelected(); };
            list.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter) { runSelected(); e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.Escape) { dlg.Close(); e.SuppressKeyPress = true; }
            };

            dlg.Controls.AddRange(new Control[] { query, list });
            refilter();
            dlg.Shown += delegate { query.Focus(); };
            dlg.ShowDialog(this);
        }
    }
}
