using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

public partial class LeafletNotesForm
{
    void BuildSidebar()
    {
        NavigationSurface.Location = new Point(10, 12);
        NavigationSurface.Size = new Size(200, 178);
        NavigationSurface.FlowDirection = FlowDirection.TopDown;
        NavigationSurface.WrapContents = false;

        AddNavButton("Все заметки", "all", IconKind.AllNotes);
        AddNavButton("Закреплённые", "pinned", IconKind.Pin);
        AddNavButton("Чек-листы", "checklists", IconKind.Checklist);
        AddNavButton("Защищённые", "locked", IconKind.Lock);
        AddNavButton("Корзина", "trash", IconKind.Trash);

        SidebarDivider = new Panel { Location = new Point(16, 198), Height = 1, Width = 188 };

        FolderHeading = new Label
        {
            Text = "Папки",
            Font = SectionFont,
            Location = new Point(16, 208),
            AutoSize = true
        };

        FolderPanel.SetBounds(10, 229, 200, 180);
        FolderPanel.FlowDirection = FlowDirection.TopDown;
        FolderPanel.WrapContents = false;
        FolderPanel.AutoScroll = true;

        TagHeading = new Label
        {
            Text = "Теги",
            Font = SectionFont,
            Location = new Point(16, 418),
            AutoSize = true
        };

        TagPanel.SetBounds(12, 439, 196, 84);
        TagPanel.FlowDirection = FlowDirection.LeftToRight;
        TagPanel.WrapContents = true;
        TagPanel.AutoScroll = true;

        SidebarFooter = new Panel { Dock = DockStyle.Bottom, Height = 44 };
        AddFolderButton = new IconButton
        {
            Icon = IconKind.Plus,
            Text = "Новая папка",
            IconSize = 14,
            Radius = 7,
            Font = UiSemiFont,
            Location = new Point(10, 6),
            Size = new Size(196, 32)
        };
        AddFolderButton.Click += delegate { CreateFolder(); };
        Describe(AddFolderButton, "Создать новую папку");
        SidebarFooter.Controls.Add(AddFolderButton);

        SidebarSurface.Controls.AddRange(new Control[]
        {
            NavigationSurface, SidebarDivider, FolderHeading, FolderPanel, TagHeading, TagPanel, SidebarFooter
        });
        SidebarSurface.Resize += delegate { LayoutSidebar(); };
        LayoutSidebar();
    }

    NavRowButton AddNavButton(string text, string filter, IconKind icon)
    {
        var b = new NavRowButton
        {
            Text = text,
            Tag = filter,
            Icon = icon,
            Width = 200,
            Height = 33,
            Font = UiFont,
            Margin = new Padding(0, 1, 0, 1)
        };
        b.Click += delegate { SwitchTo(filter); };
        NavigationButtons.Add(b);
        NavigationSurface.Controls.Add(b);
        return b;
    }

    void LayoutSidebar()
    {
        int width = SidebarSurface.ClientSize.Width;
        int height = SidebarSurface.ClientSize.Height;
        int contentW = Math.Max(150, width - 20);
        NavigationSurface.Width = contentW;
        foreach (Control c in NavigationSurface.Controls) c.Width = contentW;
        SidebarDivider.Width = Math.Max(100, width - 32);

        int available = Math.Max(120, height - FolderPanel.Top - SidebarFooter.Height - 12);
        bool hasTags = TagPanel.Controls.Count > 0;
        TagHeading.Visible = hasTags;
        TagPanel.Visible = hasTags;

        if (hasTags)
        {
            int tagH = Math.Min(110, Math.Max(56, available / 3));
            int folderH = Math.Max(60, available - tagH - 30);
            FolderPanel.SetBounds(10, 229, contentW, folderH);
            TagHeading.Location = new Point(16, FolderPanel.Bottom + 8);
            TagPanel.SetBounds(12, TagHeading.Bottom + 4, Math.Max(140, width - 24), tagH);
        }
        else
        {
            FolderPanel.SetBounds(10, 229, contentW, available);
        }

        foreach (Control c in FolderPanel.Controls) c.Width = FolderRowWidth();
        AddFolderButton.Width = Math.Max(120, width - 20);
    }

    int FolderRowWidth()
    {
        return Math.Max(136, FolderPanel.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 2);
    }

    void RefreshNavCounts()
    {
        int all = Data.Notes.Count(n => !n.Deleted);
        int pinned = Data.Notes.Count(n => !n.Deleted && n.Pinned);
        int checklists = Data.Notes.Count(n => !n.Deleted && NoteHelpers.HasChecklist(n.Body));
        int locked = Data.Notes.Count(n => !n.Deleted && n.Locked);
        int trash = Data.Notes.Count(n => n.Deleted);

        foreach (NavRowButton b in NavigationButtons)
        {
            string tag = (string)b.Tag;
            int cnt = 0;
            if (tag == "all") cnt = all;
            else if (tag == "pinned") cnt = pinned;
            else if (tag == "checklists") cnt = checklists;
            else if (tag == "locked") cnt = locked;
            else if (tag == "trash") cnt = trash;
            b.CountText = cnt > 0 ? cnt.ToString() : "";
            b.SelectedRow = tag == Filter;
            b.Invalidate();
        }
    }

    void RefreshFolders()
    {
        RefreshNavCounts();
        FolderPanel.SuspendLayout();
        DisposeChildren(FolderPanel);
        foreach (string folder in Data.Folders)
        {
            string captured = folder;
            int count = Data.Notes.Count(n => !n.Deleted && n.Folder == captured);
            bool selected = Filter == "folder:" + captured;
            var row = new NavRowButton
            {
                Text = captured,
                Icon = IconKind.Folder,
                CountText = count > 0 ? count.ToString() : "",
                SelectedRow = selected,
                Width = FolderRowWidth(),
                Height = 32,
                Font = UiFont,
                ForeColor = Palette.TextPrimary,
                RowNormalBack = Palette.SidebarBg,
                RowHoverBack = Palette.HoverBg,
                RowSelectedBack = Palette.SidebarSelected,
                IconTint = Palette.Accent,
                CountTint = Palette.TextMuted,
                Margin = new Padding(0, 1, 0, 1)
            };
            row.Click += delegate { SwitchTo("folder:" + captured); };
            row.MouseUp += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Right) ShowFolderMenu(row, captured);
            };
            Describe(row, captured + " (" + count + ")");
            FolderPanel.Controls.Add(row);
        }
        FolderPanel.ResumeLayout();
    }

    void RefreshTags()
    {
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (NoteItem n in Data.Notes)
        {
            if (n.Deleted || n.Locked) continue;
            string combined = (n.Title ?? "") + "\n" + (n.Body ?? "");
            foreach (string t in NoteHelpers.ExtractTags(combined))
            {
                int prev;
                counts[t] = counts.TryGetValue(t, out prev) ? prev + 1 : 1;
            }
        }

        TagPanel.SuspendLayout();
        DisposeChildren(TagPanel);
        foreach (KeyValuePair<string, int> kv in counts.OrderByDescending(x => x.Value).ThenBy(x => x.Key).Take(20))
        {
            string tag = kv.Key;
            bool active = Filter == "tag:" + tag;
            var pill = new IconButton
            {
                Text = "#" + tag,
                Font = DetailFont,
                Radius = 11,
                Height = 24,
                Width = Math.Min(150, TextRenderer.MeasureText("#" + tag, DetailFont).Width + 16),
                Margin = new Padding(0, 2, 4, 2),
                NormalBack = active ? Palette.AccentSoft : Palette.CardBg,
                HoverBack = Palette.SidebarSelected,
                ActiveBack = Palette.AccentSoft,
                IconColor = active ? Palette.Accent : Palette.TextSecondary,
                ActiveIconColor = Palette.Accent,
                Active = active
            };
            pill.Click += delegate { SwitchTo(Filter == "tag:" + tag ? "all" : "tag:" + tag); };
            Describe(pill, "Тег #" + tag + " (" + kv.Value + ")");
            TagPanel.Controls.Add(pill);
        }
        TagPanel.ResumeLayout();
        LayoutSidebar();
    }

    void BuildNoteList()
    {
        ListHeaderPanel = new Panel { Dock = DockStyle.Top, Height = 104 };

        ListHeading.SetBounds(16, 12, 220, 28);
        ListHeading.Font = new Font(AppFonts.DisplaySemiboldFamily, 14f);
        ListHeading.AutoEllipsis = true;
        ListHeading.UseMnemonic = false;

        SortBtn = new IconButton
        {
            Icon = IconKind.Sort,
            Size = new Size(30, 28),
            IconSize = 15,
            Radius = 6
        };
        SortBtn.Click += delegate { ShowViewMenu(); };
        Describe(SortBtn, "Сортировка и вид");

        ListCount.SetBounds(16, 40, 200, 18);
        ListCount.Font = DetailFont;

        SearchSurface = new RoundedPanel { Location = new Point(14, 64), Size = new Size(276, 32), Radius = 8 };
        SearchSurface.Click += delegate { SearchBox.Focus(); };

        var searchIconBox = new PictureBox { Location = new Point(8, 8), Size = new Size(16, 16), BackColor = Color.Transparent };
        searchIconBox.Paint += delegate(object s, PaintEventArgs e)
        {
            VectorIcons.Draw(e.Graphics, IconKind.Search, new RectangleF(1, 1, 14, 14), Palette.TextMuted, 1.5f);
        };
        searchIconBox.Click += delegate { SearchBox.Focus(); };

        SearchBox.SetBounds(30, 7, 206, 20);
        SearchBox.BorderStyle = BorderStyle.None;
        SearchBox.Font = UiFont;
        SearchBox.AccessibleName = "Поиск";

        SearchHintLabel = new Label
        {
            Text = "Поиск по заметкам и #тегам",
            Font = DetailFont,
            Location = new Point(30, 8),
            AutoSize = true
        };
        SearchHintLabel.Click += delegate { SearchBox.Focus(); };

        ClearSearchButton = new IconButton
        {
            Icon = IconKind.Close,
            Size = new Size(22, 22),
            IconSize = 11,
            Radius = 6,
            Top = 5,
            Visible = false
        };
        ClearSearchButton.Click += delegate { SearchBox.Clear(); SearchBox.Focus(); };
        Describe(ClearSearchButton, "Очистить поиск");

        SearchBox.GotFocus += delegate { SearchHintLabel.Hide(); };
        SearchBox.LostFocus += delegate { SearchHintLabel.Visible = SearchBox.TextLength == 0; };
        SearchBox.TextChanged += delegate
        {
            SearchTerm = SearchBox.Text.Trim();
            ClearSearchButton.Visible = SearchBox.TextLength > 0;
            SearchHintLabel.Visible = SearchBox.TextLength == 0 && !SearchBox.Focused;
            SaveBeforeSwitch();
            RefreshNotes();
        };

        SearchSurface.Controls.AddRange(new Control[] { searchIconBox, SearchBox, SearchHintLabel, ClearSearchButton });
        SearchHintLabel.BringToFront();

        ListDivider = new Panel { Dock = DockStyle.Bottom, Height = 1 };
        ListHeaderPanel.Controls.AddRange(new Control[] { ListHeading, SortBtn, ListCount, SearchSurface, ListDivider });

        TrashBanner = new Panel { Dock = DockStyle.Top, Height = 36, Visible = false };
        TrashBannerLabel = new Label
        {
            Text = "Удалённые заметки",
            Font = DetailFont,
            Location = new Point(16, 10),
            AutoSize = true
        };
        EmptyTrashButton = new IconButton
        {
            Text = "Очистить",
            Font = DetailFont,
            Size = new Size(88, 26),
            Radius = 6
        };
        EmptyTrashButton.Click += delegate { EmptyTrash(); };
        TrashBanner.Controls.AddRange(new Control[] { TrashBannerLabel, EmptyTrashButton });
        TrashBanner.Resize += delegate { EmptyTrashButton.Location = new Point(TrashBanner.Width - 102, 5); };

        NotePanel.Dock = DockStyle.Fill;
        NotePanel.FlowDirection = FlowDirection.TopDown;
        NotePanel.WrapContents = false;
        NotePanel.AutoScroll = true;
        NotePanel.Padding = new Padding(8, 6, 8, 8);

        ListSurface.Controls.Add(NotePanel);
        ListSurface.Controls.Add(TrashBanner);
        ListSurface.Controls.Add(ListHeaderPanel);

        ListSurface.Resize += delegate { LayoutNoteList(); };
        NotePanel.SizeChanged += delegate { RefreshNotes(); };
        LayoutNoteList();
    }

    void LayoutNoteList()
    {
        int width = ListSurface.ClientSize.Width;
        SortBtn.Location = new Point(width - 42, 12);
        ListHeading.Width = Math.Max(120, width - 64);
        SearchSurface.Width = Math.Max(140, width - 28);
        ClearSearchButton.Left = SearchSurface.Width - 27;
        SearchBox.Width = Math.Max(70, SearchSurface.Width - 62);
    }

    List<NoteItem> VisibleNotes()
    {
        IEnumerable<NoteItem> q = Data.Notes;
        if (Filter == "trash")
        {
            q = q.Where(n => n.Deleted);
        }
        else
        {
            q = q.Where(n => !n.Deleted);
            if (Filter == "pinned") q = q.Where(n => n.Pinned);
            else if (Filter == "checklists") q = q.Where(n => NoteHelpers.HasChecklist(n.Body));
            else if (Filter == "locked") q = q.Where(n => n.Locked);
            else if (Filter.StartsWith("folder:"))
            {
                string f = Filter.Substring(7);
                q = q.Where(n => n.Folder == f);
            }
            else if (Filter.StartsWith("tag:"))
            {
                string tag = Filter.Substring(4);
                q = q.Where(n => !n.Locked && NoteHelpers.ExtractTags((n.Title ?? "") + "\n" + (n.Body ?? "")).Contains(tag, StringComparer.OrdinalIgnoreCase));
            }
        }

        if (SearchTerm.Length > 0)
        {
            string[] terms = SearchTerm.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            q = q.Where(n =>
            {
                string bodyText = n.Locked ? "" : (n.Body ?? "");
                string text = (n.Title ?? "") + " " + bodyText + " " + n.Folder;
                return terms.All(word => Russian.CompareInfo.IndexOf(text, word, CompareOptions.IgnoreCase) >= 0);
            });
        }

        var grouped = q.OrderByDescending(n => Filter != "trash" && n.Pinned);
        if (Data.Sort == "title") return grouped.ThenBy(n => DisplayTitle(n), StringComparer.CurrentCultureIgnoreCase).ToList();
        if (Data.Sort == "oldest") return grouped.ThenBy(n => n.Updated).ToList();
        if (Data.Sort == "created") return grouped.ThenByDescending(n => n.Created).ToList();
        return grouped.ThenByDescending(n => n.Updated).ToList();
    }

    void RefreshNotes()
    {
        if (RefreshingList || HasOpenMenu) return;
        RefreshingList = true;

        int scroll = -NotePanel.AutoScrollPosition.Y;
        string focusedNote = NotePanel.Controls.Cast<Control>().Where(c => c.Focused).Select(c => c.Tag as string).FirstOrDefault();

        TrashBanner.Visible = Filter == "trash" && Data.Notes.Any(n => n.Deleted);

        NotePanel.SuspendLayout();
        DisposeChildren(NotePanel);

        List<NoteItem> visible = VisibleNotes();
        ListCount.Text = SearchTerm.Length > 0 ? "Найдено: " + visible.Count : "Заметок: " + visible.Count;

        bool gallery = Data.Gallery;
        int width = Math.Max(170, NotePanel.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 18);
        NotePanel.FlowDirection = gallery ? FlowDirection.LeftToRight : FlowDirection.TopDown;
        NotePanel.WrapContents = gallery;

        string lastBucket = null;
        bool useDateBuckets = (Data.Sort == null || Data.Sort == "recent" || Data.Sort == "created") && Filter != "trash";

        foreach (NoteItem n in visible)
        {
            string bucket;
            if (Filter != "pinned" && Filter != "trash" && n.Pinned)
                bucket = "Закреплённые";
            else if (useDateBuckets)
                bucket = NoteHelpers.DateBucket(Data.Sort == "created" ? n.Created : n.Updated);
            else
                bucket = null;

            if (bucket != null && bucket != lastBucket)
            {
                AddListSection(bucket, width);
                lastBucket = bucket;
            }

            int cardWidth = gallery && width >= 300 ? (width - 10) / 2 : width;
            AddNoteCard(n, cardWidth, gallery);
        }

        if (visible.Count == 0)
        {
            var empty = new Label
            {
                Text = SearchTerm.Length > 0 ? "Ничего не найдено" : (Filter == "trash" ? "Корзина пуста" : "Нет заметок"),
                ForeColor = Palette.TextMuted,
                BackColor = Palette.ListBg,
                Font = UiFont,
                TextAlign = ContentAlignment.MiddleCenter,
                Width = width,
                Height = 90
            };
            NotePanel.Controls.Add(empty);
        }

        NotePanel.ResumeLayout();

        if (focusedNote != null)
        {
            Control row = NotePanel.Controls.Cast<Control>().FirstOrDefault(c => (c.Tag as string) == focusedNote);
            if (row != null) row.Focus();
        }
        NotePanel.AutoScrollPosition = new Point(0, scroll);
        RefreshingList = false;
    }

    void AddListSection(string caption, int width)
    {
        var section = new Label
        {
            Text = caption,
            Width = width,
            Height = 26,
            Padding = new Padding(8, 6, 0, 0),
            ForeColor = Palette.TextMuted,
            BackColor = Palette.ListBg,
            Font = SectionFont
        };
        NotePanel.Controls.Add(section);
        NotePanel.SetFlowBreak(section, true);
    }

    void AddNoteCard(NoteItem note, int width, bool gallery)
    {
        bool selected = note.Id == SelectedId;
        string title = DisplayTitle(note);
        string rawBody = note.Locked ? "Заметка защищена паролем" : (string.IsNullOrWhiteSpace(note.Body) ? "Нет дополнительного текста" : note.Body.Trim());
        rawBody = NoteHelpers.NormalizeChecklists(rawBody);
        if (rawBody.Length > 240) rawBody = rawBody.Substring(0, 240) + "…";
        if (!gallery) rawBody = rawBody.Replace('\n', ' ').Replace('\r', ' ');

        string dateStr = NoteHelpers.FormatShortDate(Data.Sort == "created" ? note.Created : note.Updated);
        bool showFolder = !Filter.StartsWith("folder:") && Filter != "trash";

        var card = new NavRowButton
        {
            Width = width,
            Height = gallery ? 148 : (showFolder ? 74 : 62),
            Margin = gallery ? new Padding(0, 0, 8, 8) : new Padding(0, 0, 0, 2),
            Text = title,
            AccessibleName = title,
            Tag = note.Id
        };

        card.CustomPaint = delegate(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Palette.ListBg);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            bool hovered = card.ClientRectangle.Contains(card.PointToClient(Cursor.Position));
            Color bg = selected ? Palette.NoteSelected : (gallery ? Palette.CardBg : (hovered ? Palette.HoverBg : Palette.ListBg));

            using (var shape = VectorIcons.RoundedRect(new RectangleF(0.5f, 0.5f, card.Width - 1.5f, card.Height - 1.5f), gallery ? 10f : 8f))
            using (var brush = new SolidBrush(bg))
            {
                g.FillPath(brush, shape);
                if (gallery)
                {
                    using (var border = new Pen(selected ? Palette.Accent : Palette.Divider, selected ? 1.4f : 1f))
                        g.DrawPath(border, shape);
                }
            }

            if (!selected && !gallery)
            {
                using (var line = new Pen(Palette.Divider))
                    g.DrawLine(line, 12, card.Height - 1, card.Width - 12, card.Height - 1);
            }

            int rightBadges = 0;
            if (note.Locked)
            {
                VectorIcons.Draw(g, IconKind.Lock, new RectangleF(card.Width - 24, 11, 13, 13), selected ? Palette.TextPrimary : Palette.TextMuted, 1.4f);
                rightBadges += 18;
            }
            if (note.Pinned && Filter != "trash")
            {
                VectorIcons.Draw(g, IconKind.Pin, new RectangleF(card.Width - 24 - rightBadges, 11, 13, 13), Palette.Accent, 1.4f);
                rightBadges += 18;
            }

            TextFormatFlags single = TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            Color titleColor = Palette.TextPrimary;
            Color subColor = selected ? (DarkAppearance ? Color.FromArgb(225, 215, 195) : Color.FromArgb(80, 68, 40)) : Palette.TextSecondary;
            Color metaColor = selected ? (DarkAppearance ? Color.FromArgb(210, 196, 168) : Color.FromArgb(95, 82, 48)) : Palette.TextMuted;

            int titleLeft = 12;
            Color tagColor = NoteHelpers.TagColor(note.ColorTag);
            if (!tagColor.IsEmpty)
            {
                using (var dotBrush = new SolidBrush(tagColor))
                    g.FillEllipse(dotBrush, 12f, 14.5f, 7f, 7f);
                titleLeft = 23;
            }
            TextRenderer.DrawText(g, title, CardTitleFont, new Rectangle(titleLeft, 8, Math.Max(40, card.Width - titleLeft - 12 - rightBadges), 20), titleColor, single);

            int clDone, clTotal;
            NoteHelpers.ChecklistStats(note.Body, out clDone, out clTotal);
            string clBadge = (!note.Locked && clTotal > 0) ? (clDone + "/" + clTotal) : null;

            if (gallery)
            {
                TextRenderer.DrawText(g, rawBody, CardPreviewFont, new Rectangle(12, 32, card.Width - 24, 82), subColor,
                    TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
                string footer = dateStr + "  ·  " + note.Folder + (clBadge != null ? "  ·  " + clBadge : "");
                TextRenderer.DrawText(g, footer, CardMetaFont, new Rectangle(12, card.Height - 24, card.Width - 24, 16), metaColor, single);
            }
            else
            {
                int dateW = Math.Min(72, TextRenderer.MeasureText(dateStr, CardMetaFont).Width + 4);
                TextRenderer.DrawText(g, dateStr, CardMetaFont, new Rectangle(12, 30, dateW, 18), titleColor, single);
                TextRenderer.DrawText(g, rawBody, CardPreviewFont, new Rectangle(12 + dateW + 4, 29, Math.Max(20, card.Width - dateW - 28), 18), subColor, single);

                if (showFolder)
                {
                    VectorIcons.Draw(g, IconKind.Folder, new RectangleF(13, 51, 12, 12), metaColor, 1.3f);
                    string folderLine = note.Folder + (clBadge != null ? "  ·  " + clBadge : "");
                    TextRenderer.DrawText(g, folderLine, CardMetaFont, new Rectangle(29, 49, card.Width - 40, 16), metaColor, single);
                }
                else if (clBadge != null)
                {
                    TextRenderer.DrawText(g, clBadge, CardMetaFont, new Rectangle(12, 49, card.Width - 24, 16), metaColor, single);
                }
            }

            if (card.Focused)
                ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(card.ClientRectangle, -3, -3), Palette.TextPrimary, bg);
        };

        card.Click += delegate { OpenNote(note); };
        card.MouseUp += delegate(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) ShowNoteMenu(card, note);
        };
        card.KeyDown += delegate(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Down || e.KeyCode == Keys.Up)
            {
                NavigateList(e.KeyCode == Keys.Down ? 1 : -1);
                e.Handled = true;
            }
        };
        NotePanel.Controls.Add(card);
    }

    void NavigateList(int delta)
    {
        List<NoteItem> list = VisibleNotes();
        if (list.Count == 0) return;
        int idx = list.FindIndex(n => n.Id == SelectedId);
        int next = idx < 0 ? 0 : Math.Max(0, Math.Min(list.Count - 1, idx + delta));
        OpenNote(list[next]);
        Control row = NotePanel.Controls.Cast<Control>().FirstOrDefault(c => (c.Tag as string) == list[next].Id);
        if (row != null) row.Focus();
    }

    ContextMenuStrip MakeMenu()
    {
        var menu = new ContextMenuStrip
        {
            BackColor = Palette.CardBg,
            ForeColor = Palette.TextPrimary,
            Font = UiFont,
            ShowImageMargin = true,
            ShowCheckMargin = true
        };
        menu.Renderer = new ModernMenuRenderer(Palette);
        menu.Opened += delegate { HasOpenMenu = true; };
        menu.Closed += delegate
        {
            HasOpenMenu = false;
            if (IsHandleCreated && !IsDisposed)
                BeginInvoke((Action)delegate { menu.Dispose(); if (!IsDisposed) RefreshNotes(); });
            else
                menu.Dispose();
        };
        return menu;
    }

    ToolStripMenuItem AddMenuItem(ToolStripItemCollection items, string text, Action action)
    {
        var item = new ToolStripMenuItem(text) { ForeColor = Palette.TextPrimary, BackColor = Palette.CardBg };
        item.Click += delegate { action(); };
        items.Add(item);
        return item;
    }

    void ShowViewMenu()
    {
        var menu = MakeMenu();
        AddMenuItem(menu.Items, "Список", delegate { SetView(false, Data.Sort); }).Checked = !Data.Gallery;
        AddMenuItem(menu.Items, "Галерея", delegate { SetView(true, Data.Sort); }).Checked = Data.Gallery;
        menu.Items.Add(new ToolStripSeparator());
        AddMenuItem(menu.Items, "По дате изменения (новые)", delegate { SetView(Data.Gallery, "recent"); }).Checked = Data.Sort == null || Data.Sort == "recent";
        AddMenuItem(menu.Items, "По дате создания", delegate { SetView(Data.Gallery, "created"); }).Checked = Data.Sort == "created";
        AddMenuItem(menu.Items, "Сначала старые", delegate { SetView(Data.Gallery, "oldest"); }).Checked = Data.Sort == "oldest";
        AddMenuItem(menu.Items, "По названию", delegate { SetView(Data.Gallery, "title"); }).Checked = Data.Sort == "title";
        menu.Show(SortBtn, new Point(0, SortBtn.Height));
    }

    void SetView(bool gallery, string sort)
    {
        SaveBeforeSwitch();
        Data.Gallery = gallery;
        Data.Sort = sort;
        Persist();
        ApplyTheme();
        RefreshNotes();
    }

    void ShowNoteMenu(Control anchor, NoteItem note)
    {
        if (note == null) return;
        var menu = MakeMenu();
        if (note.Deleted)
        {
            AddMenuItem(menu.Items, "Восстановить", delegate { OpenNote(note); RestoreSelected(); });
            menu.Items.Add(new ToolStripSeparator());
            AddMenuItem(menu.Items, "Удалить навсегда", delegate { DeletePermanently(note); });
        }
        else
        {
            AddMenuItem(menu.Items, note.Pinned ? "Открепить" : "Закрепить", delegate { TogglePin(note); });
            AddMenuItem(menu.Items, "Дублировать заметку", delegate { DuplicateNote(note); });
            AddMenuItem(menu.Items, note.Locked ? "Снять защиту паролем…" : "Защитить паролем…", delegate { OpenNote(note); ManageLockFor(note); });

            var colorMenu = new ToolStripMenuItem("Цветная метка") { ForeColor = Palette.TextPrimary };
            string curColor = note.ColorTag ?? "";
            AddMenuItem(colorMenu.DropDownItems, "Без метки", delegate { SetColorTag(note, null); }).Checked = curColor == "";
            AddMenuItem(colorMenu.DropDownItems, "Золотой", delegate { SetColorTag(note, "gold"); }).Checked = curColor == "gold";
            AddMenuItem(colorMenu.DropDownItems, "Коралловый", delegate { SetColorTag(note, "coral"); }).Checked = curColor == "coral";
            AddMenuItem(colorMenu.DropDownItems, "Синий", delegate { SetColorTag(note, "blue"); }).Checked = curColor == "blue";
            AddMenuItem(colorMenu.DropDownItems, "Зелёный", delegate { SetColorTag(note, "green"); }).Checked = curColor == "green";
            AddMenuItem(colorMenu.DropDownItems, "Фиолетовый", delegate { SetColorTag(note, "violet"); }).Checked = curColor == "violet";
            menu.Items.Add(colorMenu);

            var move = new ToolStripMenuItem("Переместить в папку") { ForeColor = Palette.TextPrimary };
            foreach (string folder in Data.Folders.Where(f => f != note.Folder))
            {
                string destination = folder;
                AddMenuItem(move.DropDownItems, destination.Replace("&", "&&"), delegate
                {
                    SaveBeforeSwitch();
                    note.Folder = destination;
                    Persist();
                    SwitchTo("folder:" + destination);
                    OpenNote(note);
                });
            }
            move.Enabled = move.DropDownItems.Count > 0;
            menu.Items.Add(move);

            menu.Items.Add(new ToolStripSeparator());
            if (!IsNoteCurrentlyLocked(note))
            {
                AddMenuItem(menu.Items, "Статистика заметки…", delegate { OpenNote(note); ShowNoteInfoDialog(); });
                AddMenuItem(menu.Items, "Экспорт в файл…", delegate { OpenNote(note); ExportSelected(); });
                AddMenuItem(menu.Items, "Копировать как Markdown", delegate { CopyNoteAsMarkdown(note); });
                AddMenuItem(menu.Items, "Печать…", delegate { OpenNote(note); PrintSelected(); });
                menu.Items.Add(new ToolStripSeparator());
            }
            AddMenuItem(menu.Items, "Удалить в корзину", delegate { OpenNote(note); DeleteSelected(); });
        }
        menu.Show(anchor, new Point(anchor.Width, anchor.Height), ToolStripDropDownDirection.BelowLeft);
    }

    void ShowFolderMenu(Control anchor, string folder)
    {
        var menu = MakeMenu();
        AddMenuItem(menu.Items, "Переименовать…", delegate
        {
            string name = PromptFolder("Переименовать папку", folder);
            if (name == null || name == folder) return;
            SaveBeforeSwitch();
            int idx = Data.Folders.IndexOf(folder);
            if (idx >= 0) Data.Folders[idx] = name;
            foreach (NoteItem note in Data.Notes.Where(n => n.Folder == folder)) note.Folder = name;
            if (Filter == "folder:" + folder) Filter = "folder:" + name;
            Persist();
            RefreshEverything();
        });
        if (Data.Folders.Count > 1)
        {
            menu.Items.Add(new ToolStripSeparator());
            AddMenuItem(menu.Items, "Удалить папку…", delegate
            {
                string fallback = Data.Folders.First(f => f != folder);
                int count = Data.Notes.Count(n => !n.Deleted && n.Folder == folder);
                string msg = count > 0
                    ? "Удалить папку «" + folder + "»? Заметки (" + count + ") будут перемещены в «" + fallback + "»."
                    : "Удалить пустую папку «" + folder + "»?";
                if (MessageBox.Show(this, msg, "Удаление папки", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                SaveBeforeSwitch();
                foreach (NoteItem note in Data.Notes.Where(n => n.Folder == folder)) note.Folder = fallback;
                Data.Folders.Remove(folder);
                if (Filter == "folder:" + folder) Filter = "all";
                Persist();
                RefreshEverything();
            });
        }
        menu.Show(anchor, new Point(0, anchor.Height));
    }

    string PromptFolder(string title, string current)
    {
        using (var prompt = new Form
        {
            Text = title,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            ClientSize = new Size(370, 142),
            StartPosition = FormStartPosition.CenterParent,
            MinimizeBox = false,
            MaximizeBox = false,
            ShowInTaskbar = false,
            BackColor = Palette.EditorBg,
            ForeColor = Palette.TextPrimary,
            Font = UiFont
        })
        {
            NativeWindowHelper.ApplyDarkTitleBar(prompt.Handle, DarkAppearance);
            var input = new TextBox
            {
                Text = current,
                MaxLength = 70,
                BackColor = Palette.InputBg,
                ForeColor = Palette.TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                AccessibleName = "Название папки"
            };
            input.SetBounds(18, 20, 334, 26);
            NativeWindowHelper.SetCueBanner(input, "Название папки");

            var validation = new Label { ForeColor = Palette.Danger, Location = new Point(18, 52), Size = new Size(334, 22), Font = DetailFont };
            var save = new IconButton
            {
                Text = "Сохранить",
                Location = new Point(248, 88),
                Size = new Size(104, 34),
                Radius = 7,
                Font = UiSemiFont,
                NormalBack = Palette.Accent,
                HoverBack = Palette.AccentHover,
                ForeColor = DarkAppearance ? Color.FromArgb(28, 24, 12) : Color.White,
                IconColor = DarkAppearance ? Color.FromArgb(28, 24, 12) : Color.White
            };
            var cancel = new IconButton
            {
                Text = "Отмена",
                Location = new Point(151, 88),
                Size = new Size(85, 34),
                Radius = 7,
                Font = UiFont,
                DialogResult = DialogResult.Cancel,
                NormalBack = Palette.CardBg,
                HoverBack = Palette.SidebarSelected,
                ForeColor = Palette.TextPrimary,
                IconColor = Palette.TextPrimary
            };

            save.Click += delegate
            {
                string name = input.Text.Trim();
                if (name.Length == 0) { validation.Text = "Введите название папки"; return; }
                if (Data.Folders.Any(f => f != current && string.Equals(f, name, StringComparison.CurrentCultureIgnoreCase)))
                {
                    validation.Text = "Папка с таким названием уже есть";
                    return;
                }
                prompt.DialogResult = DialogResult.OK;
            };
            input.TextChanged += delegate { validation.Text = ""; };
            prompt.Controls.AddRange(new Control[] { input, validation, cancel, save });
            prompt.AcceptButton = save;
            prompt.CancelButton = cancel;
            prompt.Shown += delegate { input.Focus(); input.SelectAll(); };
            return prompt.ShowDialog(this) == DialogResult.OK ? input.Text.Trim() : null;
        }
    }
}
