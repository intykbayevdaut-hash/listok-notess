using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Forms;

public partial class LeafletNotesForm : Form
{
    static readonly string DataDirectory = Environment.GetEnvironmentVariable("LEAFLET_NOTES_DATA") ??
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LeafletNotes");
    static readonly string DataPath = Path.Combine(DataDirectory, "notes.json");
    static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");
    static readonly Regex RtfColorTokens = new Regex(@"\\\\|\\cf\d+\b");

    readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = Int32.MaxValue };
    NotesData Data = new NotesData();
    ApplePalette Palette = ApplePalette.ForMode(false);

    string Filter = "all";
    string SelectedId = null;
    string SearchTerm = "";
    bool Loading, Editing, PendingWrite, StorageUnavailable, RecoveringStorage, DarkAppearance;
    bool RefreshingList, HasOpenMenu;
    bool FocusMode = false;
    bool FormatVisible = true;
    readonly HashSet<string> UnlockedNotes = new HashSet<string>();

    readonly SplitContainer MainSplit = new SplitContainer();
    readonly SplitContainer ContentSplit = new SplitContainer();
    readonly FlowLayoutPanel NavigationSurface = new FlowLayoutPanel();
    readonly FlowLayoutPanel FolderPanel = new FlowLayoutPanel();
    readonly FlowLayoutPanel TagPanel = new FlowLayoutPanel();
    readonly FlowLayoutPanel NotePanel = new FlowLayoutPanel();

    readonly TextBox SearchBox = new TextBox();
    readonly TextBox TitleBox = new TextBox();
    readonly ModernRichTextBox BodyBox = new ModernRichTextBox();

    readonly Label ListHeading = new Label();
    readonly Label ListCount = new Label();
    readonly Label DateLabel = new Label();
    readonly Label SaveLabel = new Label();
    readonly Label StatsLabel = new Label();
    readonly Label EmptyHint = new Label();

    readonly Timer SaveTimer = new Timer();
    readonly Timer PomodoroTimer = new Timer();
    int PomodoroSecondsLeft = 25 * 60;
    int PomodoroMinutes = 25;
    bool PomodoroRunning = false;
    readonly ToolTip Tips = new ToolTip();
    readonly List<NavRowButton> NavigationButtons = new List<NavRowButton>();

    Panel HeaderSurface, HeaderDivider;
    Panel SidebarSurface, SidebarFooter, SidebarDivider;
    Panel ListSurface, ListHeaderPanel, ListDivider, TrashBanner;
    RoundedPanel SearchSurface;
    Panel EditorSurface, PageSurface, FormatSurface, StatusSurface, FindSurface, LockSurface;
    Panel PageDivider1, EditorStatusDivider;
    Label BrandLabel, FolderHeading, TagHeading, SearchHintLabel, TrashBannerLabel, LockTitleLabel, LockHintLabel, LockErrorLabel, FindCountLabel;
    TextBox FindBox, LockPasswordBox;
    IconButton SidebarToggleBtn, ListViewBtn, GalleryViewBtn, TrashToolbarBtn;
    IconButton NewButton, TemplateBtn, ChecklistBtn, FormatBtn, PinBtn, LockBtn, CopyAllBtn, ShareBtn, CommandBtn, TopMostBtn, FocusBtn, ThemeButton, MoreBtn, RestoreButton;
    IconButton SortBtn, ClearSearchButton, AddFolderButton, EmptyTrashButton, UnlockActionBtn, TimerBtn;
    IconButton FindPrevBtn, FindNextBtn, FindCloseBtn;
    IconButton StyleMenuBtn, BoldBtn, ItalicBtn, UnderlineBtn, StrikeBtn, HighlightBtn, CheckFmtBtn, BulletBtn, NumberBtn, TableBtn, DividerFmtBtn, DateFmtBtn;
    const int HOTKEY_QUICKNOTE = 9001;
    bool HotkeyRegistered = false;

    static readonly Font UiFont = new Font(AppFonts.UiFamily, 9.5f);
    static readonly Font UiSemiFont = new Font(AppFonts.UiSemiboldFamily, 9.5f);
    static readonly Font SectionFont = new Font(AppFonts.SmallSemiboldFamily, 8.5f);
    static readonly Font BrandFont = new Font(AppFonts.DisplaySemiboldFamily, 11f);
    static readonly Font DetailFont = new Font(AppFonts.SmallFamily, 8.5f);
    static readonly Font CardTitleFont = new Font(AppFonts.UiSemiboldFamily, 10f);
    static readonly Font CardPreviewFont = new Font(AppFonts.SmallFamily, 9f);
    static readonly Font CardMetaFont = new Font(AppFonts.SmallFamily, 8.5f);

    public LeafletNotesForm()
    {
        Text = "Листок";
        MinimumSize = new Size(920, 560);
        Size = new Size(1260, 800);
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = UiFont;
        KeyPreview = false;

        try
        {
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        }
        catch { }

        LoadData();
        BuildUi();
        TopMost = Data.AlwaysOnTop;

        NoteItem last = Data.Notes.FirstOrDefault(n => n.Id == Data.LastNote && !n.Deleted);
        SelectedId = last != null ? last.Id : VisibleNotes().Select(n => n.Id).FirstOrDefault();

        RefreshEverything();

        SaveTimer.Interval = 400;
        SaveTimer.Tick += delegate
        {
            SaveTimer.Stop();
            SaveCurrent();
            RefreshNotes();
        };

        PomodoroTimer.Interval = 1000;
        PomodoroTimer.Tick += delegate { TickPomodoro(); };

        FormClosing += delegate(object sender, FormClosingEventArgs args)
        {
            SaveBeforeSwitch();
            if (PendingWrite && MessageBox.Show(this, "Изменения не удалось записать. Закрыть приложение?", "Сохранение", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                args.Cancel = true;
        };

        Microsoft.Win32.SystemEvents.UserPreferenceChanged += SystemAppearanceChanged;
        FormClosed += delegate { Microsoft.Win32.SystemEvents.UserPreferenceChanged -= SystemAppearanceChanged; };
    }

    void LoadData()
    {
        bool mainExists = File.Exists(DataPath);
        bool backupExists = File.Exists(DataPath + ".bak");
        if (mainExists || backupExists)
        {
            Data = mainExists ? ReadNotes(DataPath) : null;
            if (Data == null)
            {
                Data = backupExists ? ReadNotes(DataPath + ".bak") : null;
                RecoveringStorage = Data != null;
                StorageUnavailable = Data == null;
                if (Data == null) Data = new NotesData();
            }
        }
        if (Data.Folders == null) Data.Folders = new List<string>();
        if (Data.Notes == null) Data.Notes = new List<NoteItem>();
        Data.Folders = Data.Folders.Where(f => !string.IsNullOrWhiteSpace(f)).Distinct(StringComparer.CurrentCultureIgnoreCase).ToList();
        if (Data.Folders.Count == 0) Data.Folders.Add("Заметки");
        if (Data.FontScale < 80 || Data.FontScale > 160) Data.FontScale = 100;
        if (string.IsNullOrEmpty(Data.PaperStyle)) Data.PaperStyle = "plain";
        if (string.IsNullOrEmpty(Data.FontChoice)) Data.FontChoice = "sans";
        if (string.IsNullOrEmpty(Data.SoundMode)) Data.SoundMode = "soft";
        if (string.IsNullOrEmpty(Data.Design))
            Data.Design = Data.Theme == "dark" || (Data.Theme == null && Data.Dark) ? "apple-dark" : (Data.Theme == "light" ? "apple-light" : "system");

        var ids = new HashSet<string>();
        Data.Notes.RemoveAll(n => n == null);
        foreach (NoteItem note in Data.Notes)
        {
            if (string.IsNullOrWhiteSpace(note.Id) || !ids.Add(note.Id))
            {
                note.Id = Guid.NewGuid().ToString();
                ids.Add(note.Id);
            }
            if (string.IsNullOrWhiteSpace(note.Folder)) note.Folder = Data.Folders[0];
            string folder = Data.Folders.FirstOrDefault(f => string.Equals(f, note.Folder, StringComparison.CurrentCultureIgnoreCase));
            if (folder == null) Data.Folders.Add(note.Folder);
            else note.Folder = folder;
            if (note.Created <= 0)
                note.Created = note.Updated > 0 ? note.Updated : DateTimeOffset.Now.ToUnixTimeMilliseconds();
        }
    }

    NotesData ReadNotes(string path)
    {
        try
        {
            var payload = Json.DeserializeObject(File.ReadAllText(path)) as Dictionary<string, object>;
            if (payload == null || !payload.ContainsKey("Notes") || !payload.ContainsKey("Folders")) return null;
            var notes = Json.ConvertToType<NotesData>(payload);
            return notes != null && notes.Notes != null && notes.Folders != null ? notes : null;
        }
        catch { return null; }
    }

    void Persist()
    {
        PendingWrite = true;
        try
        {
            if (StorageUnavailable) throw new IOException();
            Directory.CreateDirectory(DataDirectory);
            string temp = DataPath + ".tmp";
            File.WriteAllText(temp, Json.Serialize(Data));
            if (File.Exists(DataPath))
            {
                string previous = RecoveringStorage ? DataPath + ".damaged-" + Guid.NewGuid().ToString("N") : DataPath + ".bak";
                File.Replace(temp, DataPath, previous, true);
            }
            else
            {
                File.Move(temp, DataPath);
            }
            RecoveringStorage = false;
            PendingWrite = false;
            SaveLabel.Text = "Сохранено";
        }
        catch
        {
            SaveLabel.Text = "Ошибка сохранения · Ctrl+S — повторить";
        }
    }

    void Describe(Control control, string description)
    {
        control.AccessibleName = description;
        Tips.SetToolTip(control, description);
    }

    void BuildUi()
    {
        var shell = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Margin = Padding.Empty };
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(shell);

        BuildToolbar(shell);

        MainSplit.Dock = DockStyle.Fill;
        MainSplit.Margin = Padding.Empty;
        MainSplit.Size = new Size(1240, 720);
        MainSplit.SplitterWidth = 1;
        MainSplit.Panel1MinSize = 190;
        MainSplit.Panel2MinSize = 560;
        MainSplit.SplitterDistance = 224;
        MainSplit.FixedPanel = FixedPanel.Panel1;
        shell.Controls.Add(MainSplit, 0, 1);

        SidebarSurface = MainSplit.Panel1;
        BuildSidebar();

        ContentSplit.Dock = DockStyle.Fill;
        ContentSplit.Margin = Padding.Empty;
        ContentSplit.Size = new Size(1015, 720);
        ContentSplit.SplitterWidth = 1;
        ContentSplit.Panel1MinSize = 240;
        ContentSplit.Panel2MinSize = 320;
        ContentSplit.SplitterDistance = 324;
        ContentSplit.FixedPanel = FixedPanel.Panel1;
        MainSplit.Panel2.Controls.Add(ContentSplit);

        ListSurface = ContentSplit.Panel1;
        EditorSurface = ContentSplit.Panel2;

        BuildNoteList();
        BuildEditor();

        MainSplit.Panel1Collapsed = Data.SidebarCollapsed;
        Shown += delegate
        {
            if (TitleBox.Visible) BodyBox.Focus();
            else NewButton.Focus();
        };

        if (StorageUnavailable) SaveLabel.Text = "Ошибка чтения заметок. Доступен экспорт и импорт.";
        else if (RecoveringStorage) SaveLabel.Text = "Загружена резервная копия";
    }

    IconButton MakeToolbarIcon(IconKind kind, int width, string tooltip, Action onClick)
    {
        var btn = new IconButton
        {
            Icon = kind,
            Size = new Size(width, 32),
            IconSize = 16,
            Radius = 7,
            Margin = new Padding(2, 0, 2, 0)
        };
        btn.Click += delegate { onClick(); };
        Describe(btn, tooltip);
        return btn;
    }

    void BuildToolbar(TableLayoutPanel shell)
    {
        HeaderSurface = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        shell.Controls.Add(HeaderSurface, 0, 0);

        SidebarToggleBtn = MakeToolbarIcon(IconKind.SidebarToggle, 34, "Показать или скрыть боковую панель (Ctrl+\\)", ToggleSidebar);
        SidebarToggleBtn.Location = new Point(12, 10);

        BrandLabel = new Label
        {
            Text = "Листок",
            Font = new Font(AppFonts.DisplaySemiboldFamily, 12.5f),
            Location = new Point(54, 14),
            Size = new Size(120, 24)
        };

        var leftListGroup = new FlowLayoutPanel
        {
            Location = new Point(232, 10),
            Size = new Size(156, 34),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = Padding.Empty
        };
        ListViewBtn = MakeToolbarIcon(IconKind.ListView, 32, "Вид списком", delegate { SetView(false, Data.Sort); });
        GalleryViewBtn = MakeToolbarIcon(IconKind.GalleryView, 32, "Вид галереей", delegate { SetView(true, Data.Sort); });
        TrashToolbarBtn = MakeToolbarIcon(IconKind.Trash, 32, "Удалить заметку", DeleteSelected);
        leftListGroup.Controls.AddRange(new Control[] { ListViewBtn, GalleryViewBtn, TrashToolbarBtn });

        var rightTools = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 548,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(0, 10, 12, 0)
        };

        MoreBtn = MakeToolbarIcon(IconKind.More, 30, "Действия с заметкой", delegate { ShowNoteMenu(MoreBtn, CurrentNote()); });
        ThemeButton = MakeToolbarIcon(IconKind.Palette, 30, "Дизайн, звук, шрифт и резервные копии", ShowThemeMenu);
        FocusBtn = MakeToolbarIcon(IconKind.Focus, 30, "Режим фокуса (F11)", ToggleFocusMode);
        TopMostBtn = MakeToolbarIcon(IconKind.WindowPin, 30, "Поверх всех окон (Ctrl+Shift+T)", ToggleAlwaysOnTop);
        CommandBtn = MakeToolbarIcon(IconKind.Command, 30, "Палитра команд и быстрый переход (Ctrl+K)", ShowCommandPalette);
        ShareBtn = MakeToolbarIcon(IconKind.Share, 30, "Экспорт и печать", ShowShareMenu);
        CopyAllBtn = MakeToolbarIcon(IconKind.Copy, 30, "Скопировать всю заметку (Ctrl+Shift+C · ПКМ — варианты)", CopyAllNote);
        CopyAllBtn.MouseUp += delegate(object sender, MouseEventArgs e) { if (e.Button == MouseButtons.Right) ShowCopyMenu(); };
        LockBtn = MakeToolbarIcon(IconKind.Lock, 30, "Защита заметки паролем", ToggleOrManageLock);
        PinBtn = MakeToolbarIcon(IconKind.Pin, 30, "Закрепить заметку (Ctrl+Shift+P)", TogglePinCurrent);
        FormatBtn = MakeToolbarIcon(IconKind.Format, 32, "Панель форматирования", ToggleFormatBar);
        ChecklistBtn = MakeToolbarIcon(IconKind.Checklist, 30, "Чек-лист (Ctrl+Shift+L)", InsertChecklist);
        TemplateBtn = MakeToolbarIcon(IconKind.Template, 30, "Создать из шаблона (Ctrl+Shift+N)", ShowTemplatesMenu);

        NewButton = new IconButton
        {
            Icon = IconKind.Compose,
            Text = "Новая",
            Size = new Size(102, 32),
            IconSize = 15,
            Radius = 8,
            Font = UiSemiFont,
            Margin = new Padding(4, 0, 2, 0)
        };
        NewButton.Click += delegate { CreateNote(); };
        Describe(NewButton, "Новая заметка (Ctrl+N)");

        RestoreButton = new IconButton
        {
            Icon = IconKind.Restore,
            Text = "Восстановить",
            Size = new Size(124, 32),
            IconSize = 15,
            Radius = 8,
            Font = UiSemiFont,
            Margin = new Padding(4, 0, 4, 0),
            Visible = false
        };
        RestoreButton.Click += delegate { RestoreSelected(); };
        Describe(RestoreButton, "Восстановить из корзины");

        rightTools.Controls.AddRange(new Control[]
        {
            MoreBtn, ThemeButton, FocusBtn, TopMostBtn, CommandBtn, ShareBtn, CopyAllBtn, LockBtn, PinBtn, FormatBtn, ChecklistBtn, TemplateBtn, RestoreButton, NewButton
        });

        HeaderDivider = new Panel { Dock = DockStyle.Bottom, Height = 1 };

        HeaderSurface.Controls.Add(rightTools);
        HeaderSurface.Controls.Add(leftListGroup);
        HeaderSurface.Controls.Add(BrandLabel);
        HeaderSurface.Controls.Add(SidebarToggleBtn);
        HeaderSurface.Controls.Add(HeaderDivider);

        HeaderSurface.Resize += delegate
        {
            int listX = MainSplit.Panel1Collapsed ? 180 : Math.Max(232, MainSplit.SplitterDistance + 10);
            if (listX + 120 < HeaderSurface.Width - rightTools.Width)
                leftListGroup.Left = listX;
        };
    }

    void ToggleSidebar()
    {
        if (FocusMode)
        {
            ToggleFocusMode();
            return;
        }
        MainSplit.Panel1Collapsed = !MainSplit.Panel1Collapsed;
        Data.SidebarCollapsed = MainSplit.Panel1Collapsed;
        Persist();
        ApplyTheme();
    }

    void ToggleFocusMode()
    {
        FocusMode = !FocusMode;
        if (FocusMode)
        {
            MainSplit.Panel1Collapsed = true;
            ContentSplit.Panel1Collapsed = true;
        }
        else
        {
            MainSplit.Panel1Collapsed = Data.SidebarCollapsed;
            ContentSplit.Panel1Collapsed = false;
        }
        ApplyTheme();
        LayoutPage();
    }

    void ToggleFormatBar()
    {
        FormatVisible = !FormatVisible;
        var n = CurrentNote();
        bool editable = n != null && !n.Deleted && !IsNoteCurrentlyLocked(n);
        FormatSurface.Visible = FormatVisible && editable;
        PageDivider1.Visible = FormatSurface.Visible;
        FormatBtn.Active = FormatVisible && editable;
        LayoutPage();
    }

    void CreateFolder()
    {
        SaveBeforeSwitch();
        string value = PromptFolder("Новая папка", "");
        if (value == null) return;
        Data.Folders.Add(value);
        SwitchTo("folder:" + value);
        Persist();
    }

    void CreateNote()
    {
        SaveBeforeSwitch();
        if (Filter == "trash" || Filter == "pinned" || Filter == "locked" || Filter.StartsWith("tag:")) Filter = "all";
        SearchBox.Clear();
        string folder = Filter.StartsWith("folder:") ? Filter.Substring(7) : (Data.Folders.Count == 0 ? "Заметки" : Data.Folders[0]);
        long now = DateTimeOffset.Now.ToUnixTimeMilliseconds();
        var n = new NoteItem
        {
            Id = Guid.NewGuid().ToString(),
            Title = "",
            Body = "",
            Folder = folder,
            Created = now,
            Updated = now
        };
        Data.Notes.Add(n);
        SelectedId = Data.LastNote = n.Id;
        Persist();
        RefreshEverything();
        TitleBox.Focus();
    }

    void RefreshEverything()
    {
        ListHeading.Text = FilterHeading();
        Loading = true;
        try
        {
            ApplyTheme();
            RefreshFolders();
            RefreshTags();
            RefreshEditor();
        }
        finally
        {
            Loading = false;
        }
        RefreshNotes();
    }

    string FilterHeading()
    {
        if (Filter == "all") return "Все заметки";
        if (Filter == "pinned") return "Закреплённые";
        if (Filter == "checklists") return "Чек-листы";
        if (Filter == "locked") return "Защищённые";
        if (Filter == "trash") return "Недавно удалённые";
        if (Filter.StartsWith("tag:")) return "#" + Filter.Substring(4);
        if (Filter.StartsWith("folder:")) return Filter.Substring(7);
        return "Заметки";
    }

    NoteItem CurrentNote()
    {
        return Data.Notes.FirstOrDefault(n => n.Id == SelectedId);
    }

    bool IsNoteCurrentlyLocked(NoteItem note)
    {
        return note != null && note.Locked && !UnlockedNotes.Contains(note.Id);
    }

    void SwitchTo(string filter)
    {
        SaveBeforeSwitch();
        Filter = filter;
        SearchBox.Clear();
        SelectedId = VisibleNotes().Select(n => n.Id).FirstOrDefault();
        RefreshEverything();
        NotePanel.AutoScrollPosition = Point.Empty;
    }

    void OpenNote(NoteItem note)
    {
        if (note == null || note.Id == SelectedId) return;
        SaveBeforeSwitch();
        SelectedId = note.Id;
        if (!note.Deleted && Data.LastNote != note.Id)
        {
            Data.LastNote = note.Id;
            PendingWrite = true;
        }
        RefreshEditor();
        RefreshNotes();
        UpdateToolbarState();
    }

    void ScheduleSave()
    {
        if (Loading || SelectedId == null || BodyBox.ReadOnly) return;
        Editing = true;
        SaveLabel.Text = "Сохранение…";
        SaveTimer.Stop();
        SaveTimer.Start();
        UpdateStats();
    }

    void SaveBeforeSwitch()
    {
        SaveTimer.Stop();
        SaveCurrent();
    }

    void SaveCurrent()
    {
        var n = CurrentNote();
        if (Editing && n != null && !n.Deleted && !IsNoteCurrentlyLocked(n))
        {
            n.Title = TitleBox.Text;
            n.Body = BodyBox.Text;
            n.BodyRtf = BodyBox.Rtf;
            n.Updated = DateTimeOffset.Now.ToUnixTimeMilliseconds();
            Data.LastNote = n.Id;
            Editing = false;
            PendingWrite = true;
            UpdateDate(n);
            RefreshTags();
            RefreshNavCounts();
            RefreshFolders();
        }
        if (PendingWrite) Persist();
    }

    bool ReadSystemDark()
    {
        try
        {
            return object.Equals(
                Microsoft.Win32.Registry.GetValue(
                    @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                    "AppsUseLightTheme", 1), 0);
        }
        catch { return false; }
    }

    ApplePalette ResolvePalette()
    {
        string design = Data.Design ?? "system";
        return ApplePalette.ForDesign(design, ReadSystemDark());
    }

    bool ReadAppearance()
    {
        return ResolvePalette().Dark;
    }

    void SystemAppearanceChanged(object sender, Microsoft.Win32.UserPreferenceChangedEventArgs e)
    {
        if (!IsHandleCreated || IsDisposed) return;
        if (e.Category != Microsoft.Win32.UserPreferenceCategory.General &&
            e.Category != Microsoft.Win32.UserPreferenceCategory.Color) return;
        try
        {
            BeginInvoke((Action)delegate
            {
                if ((Data.Design ?? "system") == "system" && DarkAppearance != ReadAppearance()) ChangeAppearance();
            });
        }
        catch (InvalidOperationException) { }
    }

    void ChangeAppearance()
    {
        int titleStart = TitleBox.SelectionStart, titleLength = TitleBox.SelectionLength;
        int start = BodyBox.SelectionStart, length = BodyBox.SelectionLength;
        SaveBeforeSwitch();
        RefreshEverything();
        BodyBox.Select(Math.Min(start, BodyBox.TextLength), length);
        TitleBox.Select(Math.Min(titleStart, TitleBox.TextLength), titleLength);
    }

    void SetTheme(string theme)
    {
        string design = theme == "dark" ? "apple-dark" : (theme == "light" ? "apple-light" : "system");
        SetDesign(design);
    }

    void SetDesign(string design)
    {
        SaveBeforeSwitch();
        Data.Design = design;
        ApplePalette next = ResolvePalette();
        Data.Dark = next.Dark;
        Data.Theme = design == "system" ? "system" : (next.Dark ? "dark" : "light");
        Persist();
        ChangeAppearance();
    }

    void ShowThemeMenu()
    {
        var menu = MakeMenu();
        string curDesign = Data.Design ?? "system";
        var designMenu = new ToolStripMenuItem("Дизайн оформления") { ForeColor = Palette.TextPrimary };
        AddMenuItem(designMenu.DropDownItems, "Как в Windows", delegate { SetDesign("system"); }).Checked = curDesign == "system";
        designMenu.DropDownItems.Add(new ToolStripSeparator());
        AddMenuItem(designMenu.DropDownItems, "Apple Светлый", delegate { SetDesign("apple-light"); }).Checked = curDesign == "apple-light";
        AddMenuItem(designMenu.DropDownItems, "Apple Тёмный", delegate { SetDesign("apple-dark"); }).Checked = curDesign == "apple-dark";
        AddMenuItem(designMenu.DropDownItems, "Тёплая бумага", delegate { SetDesign("paper-sepia"); }).Checked = curDesign == "paper-sepia";
        AddMenuItem(designMenu.DropDownItems, "Северный сланец", delegate { SetDesign("nordic-slate"); }).Checked = curDesign == "nordic-slate";
        AddMenuItem(designMenu.DropDownItems, "Спокойный лес", delegate { SetDesign("forest-sage"); }).Checked = curDesign == "forest-sage";
        AddMenuItem(designMenu.DropDownItems, "Глубокий OLED", delegate { SetDesign("midnight-oled"); }).Checked = curDesign == "midnight-oled";
        menu.Items.Add(designMenu);

        var fontMenu = new ToolStripMenuItem("Шрифт") { ForeColor = Palette.TextPrimary };
        string fc = Data.FontChoice ?? "sans";
        AddMenuItem(fontMenu.DropDownItems, "Системный (Apple стиль)", delegate { SetFontChoice("sans"); }).Checked = fc == "sans";
        AddMenuItem(fontMenu.DropDownItems, "С засечками (Georgia)", delegate { SetFontChoice("serif"); }).Checked = fc == "serif";
        AddMenuItem(fontMenu.DropDownItems, "Моноширинный (Cascadia)", delegate { SetFontChoice("mono"); }).Checked = fc == "mono";
        menu.Items.Add(fontMenu);

        var paperMenu = new ToolStripMenuItem("Фон страницы") { ForeColor = Palette.TextPrimary };
        string ps = Data.PaperStyle ?? "plain";
        AddMenuItem(paperMenu.DropDownItems, "Чистый лист", delegate { SetPaperStyle("plain"); }).Checked = ps == "plain";
        AddMenuItem(paperMenu.DropDownItems, "Линовка", delegate { SetPaperStyle("lined"); }).Checked = ps == "lined";
        AddMenuItem(paperMenu.DropDownItems, "Клетка", delegate { SetPaperStyle("grid"); }).Checked = ps == "grid";
        menu.Items.Add(paperMenu);

        var widthMenu = new ToolStripMenuItem("Ширина текста") { ForeColor = Palette.TextPrimary };
        AddMenuItem(widthMenu.DropDownItems, "На всю ширину", delegate { SetColumnMode(false); }).Checked = !Data.NarrowColumn;
        AddMenuItem(widthMenu.DropDownItems, "Удобная колонка", delegate { SetColumnMode(true); }).Checked = Data.NarrowColumn;
        menu.Items.Add(widthMenu);

        var soundMenu = new ToolStripMenuItem("Звук печати") { ForeColor = Palette.TextPrimary };
        string sm = Data.SoundMode ?? "soft";
        AddMenuItem(soundMenu.DropDownItems, "Выключен", delegate { SetSoundMode("off"); }).Checked = sm == "off";
        AddMenuItem(soundMenu.DropDownItems, "Мягкий клик", delegate { SetSoundMode("soft"); }).Checked = sm == "soft";
        AddMenuItem(soundMenu.DropDownItems, "Печатная машинка", delegate { SetSoundMode("typewriter"); }).Checked = sm == "typewriter";
        menu.Items.Add(soundMenu);

        menu.Items.Add(new ToolStripSeparator());
        AddMenuItem(menu.Items, "Автоформат и калькулятор", delegate
        {
            Data.AutoFormatDisabled = !Data.AutoFormatDisabled;
            Persist();
        }).Checked = !Data.AutoFormatDisabled;
        AddMenuItem(menu.Items, "Быстрая заметка (Ctrl+Alt+N)", delegate
        {
            Data.GlobalHotkeyDisabled = !Data.GlobalHotkeyDisabled;
            Persist();
            SyncGlobalHotkey();
        }).Checked = !Data.GlobalHotkeyDisabled;

        menu.Items.Add(new ToolStripSeparator());
        AddMenuItem(menu.Items, "Создать резервную копию…", BackupNotes);
        AddMenuItem(menu.Items, "Импортировать копию…", ImportBackup);
        menu.Items.Add(new ToolStripSeparator());
        AddMenuItem(menu.Items, "О программе и клавиши… (F1)", ShowAboutAndShortcutsDialog);
        menu.Show(ThemeButton, new Point(ThemeButton.Width, ThemeButton.Height), ToolStripDropDownDirection.BelowLeft);
    }

    void SetSoundMode(string mode)
    {
        Data.SoundMode = mode;
        Persist();
        if (mode != "off") TypingSoundEngine.PlayPop(mode);
    }

    void SyncGlobalHotkey()
    {
        if (!IsHandleCreated || IsDisposed) return;
        if (HotkeyRegistered)
        {
            NativeWindowHelper.UnregisterHotKey(Handle, HOTKEY_QUICKNOTE);
            HotkeyRegistered = false;
        }
        if (!Data.GlobalHotkeyDisabled)
        {
            // MOD_ALT = 0x0001, MOD_CONTROL = 0x0002, MOD_NOREPEAT = 0x4000, VK_N = 0x4E
            HotkeyRegistered = NativeWindowHelper.RegisterHotKey(Handle, HOTKEY_QUICKNOTE, 0x0001 | 0x0002 | 0x4000, 0x4E);
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        SyncGlobalHotkey();
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        if (HotkeyRegistered)
        {
            NativeWindowHelper.UnregisterHotKey(Handle, HOTKEY_QUICKNOTE);
            HotkeyRegistered = false;
        }
        base.OnHandleDestroyed(e);
    }

    protected override void WndProc(ref Message m)
    {
        // WM_HOTKEY = 0x0312
        if (m.Msg == 0x0312 && m.WParam.ToInt32() == HOTKEY_QUICKNOTE)
        {
            BeginInvoke((Action)OpenQuickNoteWindow);
            return;
        }
        base.WndProc(ref m);
    }

    void SetPaperStyle(string style)
    {
        Data.PaperStyle = style;
        Persist();
        PageSurface.Invalidate();
    }

    void SetColumnMode(bool narrow)
    {
        Data.NarrowColumn = narrow;
        Persist();
        LayoutPage();
        PageSurface.Invalidate();
    }

    void SetFontChoice(string choice)
    {
        SaveBeforeSwitch();
        Data.FontChoice = choice;
        var n = CurrentNote();
        if (n != null && !n.Deleted && !IsNoteCurrentlyLocked(n))
        {
            TitleBox.Font = AppFonts.TitleFont(choice);
            if (BodyBox.TextLength > 0)
            {
                bool wasLoading = Loading;
                Loading = true;
                BodyBox.SelectAll();
                using (var f = ScaledBodyFont(FontStyle.Regular)) BodyBox.SelectionFont = f;
                BodyBox.ApplyReadingSpacing();
                NormalizeLoadedChecklists();
                BodyBox.Select(0, 0);
                Loading = wasLoading;
                n.BodyRtf = BodyBox.Rtf;
            }
        }
        Persist();
        RefreshEditor();
    }

    void ToggleAlwaysOnTop()
    {
        Data.AlwaysOnTop = !Data.AlwaysOnTop;
        TopMost = Data.AlwaysOnTop;
        Persist();
        StyleToolIcon(TopMostBtn, Data.AlwaysOnTop);
        SaveLabel.Text = Data.AlwaysOnTop ? "Закреплено поверх окон" : "Обычный режим окна";
    }

    void ApplyTheme()
    {
        Palette = ResolvePalette();
        DarkAppearance = Palette.Dark;

        BackColor = Palette.EditorBg;
        MainSplit.BackColor = ContentSplit.BackColor = Palette.Divider;

        HeaderSurface.BackColor = Palette.ToolbarBg;
        HeaderDivider.BackColor = Palette.Divider;
        BrandLabel.ForeColor = Palette.TextPrimary;

        SidebarSurface.BackColor = Palette.SidebarBg;
        NavigationSurface.BackColor = Palette.SidebarBg;
        FolderPanel.BackColor = Palette.SidebarBg;
        TagPanel.BackColor = Palette.SidebarBg;
        SidebarFooter.BackColor = Palette.SidebarBg;
        SidebarDivider.BackColor = Palette.Divider;
        FolderHeading.ForeColor = Palette.TextMuted;
        TagHeading.ForeColor = Palette.TextMuted;

        ListSurface.BackColor = Palette.ListBg;
        ListHeaderPanel.BackColor = Palette.ListBg;
        NotePanel.BackColor = Palette.ListBg;
        ListDivider.BackColor = Palette.Divider;
        ListHeading.ForeColor = Palette.TextPrimary;
        ListCount.ForeColor = Palette.TextMuted;
        TrashBanner.BackColor = Palette.CardBg;
        TrashBannerLabel.ForeColor = Palette.TextSecondary;

        SearchSurface.FillColor = Palette.InputBg;
        SearchSurface.BorderColor = Palette.Divider;
        SearchBox.BackColor = Palette.InputBg;
        SearchBox.ForeColor = Palette.TextPrimary;
        SearchHintLabel.BackColor = Palette.InputBg;
        SearchHintLabel.ForeColor = Palette.TextMuted;

        EditorSurface.BackColor = Palette.EditorBg;
        PageSurface.BackColor = Palette.EditorBg;
        FormatSurface.BackColor = Palette.ToolbarBg;
        PageDivider1.BackColor = Palette.Divider;
        FindSurface.BackColor = Palette.CardBg;
        FindBox.BackColor = Palette.InputBg;
        FindBox.ForeColor = Palette.TextPrimary;
        FindCountLabel.ForeColor = Palette.TextSecondary;
        StatusSurface.BackColor = Palette.EditorBg;
        EditorStatusDivider.BackColor = Palette.Divider;
        DateLabel.ForeColor = Palette.TextMuted;
        SaveLabel.ForeColor = Palette.TextMuted;
        StatsLabel.ForeColor = Palette.TextMuted;
        EmptyHint.ForeColor = Palette.TextMuted;
        EmptyHint.BackColor = Palette.EditorBg;

        TitleBox.BackColor = Palette.EditorBg;
        TitleBox.ForeColor = Palette.TextPrimary;
        BodyBox.BackColor = Palette.EditorBg;
        BodyBox.ForeColor = Palette.TextPrimary;

        LockSurface.BackColor = Palette.EditorBg;
        LockTitleLabel.ForeColor = Palette.TextPrimary;
        LockHintLabel.ForeColor = Palette.TextSecondary;
        LockErrorLabel.ForeColor = Palette.Danger;
        LockPasswordBox.BackColor = Palette.InputBg;
        LockPasswordBox.ForeColor = Palette.TextPrimary;

        StyleToolIcon(SidebarToggleBtn, false);
        StyleToolIcon(ListViewBtn, !Data.Gallery);
        StyleToolIcon(GalleryViewBtn, Data.Gallery);
        StyleToolIcon(TrashToolbarBtn, false);
        StyleToolIcon(MoreBtn, false);
        StyleToolIcon(ThemeButton, false);
        StyleToolIcon(FocusBtn, FocusMode);
        StyleToolIcon(TopMostBtn, Data.AlwaysOnTop);
        StyleToolIcon(CommandBtn, false);
        StyleToolIcon(ShareBtn, false);
        StyleToolIcon(CopyAllBtn, CopyFeedbackTimer.Enabled);
        StyleToolIcon(LockBtn, false);
        StyleToolIcon(PinBtn, false);
        StyleToolIcon(FormatBtn, FormatVisible);
        StyleToolIcon(ChecklistBtn, false);
        StyleToolIcon(TemplateBtn, false);
        StyleToolIcon(SortBtn, false);
        if (TimerBtn != null)
        {
            TimerBtn.Active = PomodoroRunning;
            TimerBtn.NormalBack = Palette.EditorBg;
            TimerBtn.HoverBack = Palette.HoverBg;
            TimerBtn.ActiveBack = Palette.AccentSoft;
            TimerBtn.IconColor = Palette.TextMuted;
            TimerBtn.ActiveIconColor = Palette.Accent;
            TimerBtn.ForeColor = PomodoroRunning ? Palette.Accent : Palette.TextMuted;
            TimerBtn.Invalidate();
        }

        NewButton.NormalBack = Palette.Accent;
        NewButton.HoverBack = Palette.AccentHover;
        NewButton.IconColor = DarkAppearance ? Color.FromArgb(28, 24, 12) : Color.White;
        NewButton.ForeColor = NewButton.IconColor;

        RestoreButton.NormalBack = Palette.AccentSoft;
        RestoreButton.HoverBack = Palette.NoteSelected;
        RestoreButton.IconColor = Palette.Accent;
        RestoreButton.ForeColor = Palette.TextPrimary;

        AddFolderButton.NormalBack = Palette.SidebarBg;
        AddFolderButton.HoverBack = Palette.HoverBg;
        AddFolderButton.IconColor = Palette.TextSecondary;
        AddFolderButton.ForeColor = Palette.TextSecondary;

        EmptyTrashButton.NormalBack = Palette.InputBg;
        EmptyTrashButton.HoverBack = Palette.SidebarSelected;
        EmptyTrashButton.IconColor = Palette.Danger;
        EmptyTrashButton.ForeColor = Palette.Danger;

        ClearSearchButton.NormalBack = Palette.InputBg;
        ClearSearchButton.HoverBack = Palette.SidebarSelected;
        ClearSearchButton.IconColor = Palette.TextMuted;

        UnlockActionBtn.NormalBack = Palette.Accent;
        UnlockActionBtn.HoverBack = Palette.AccentHover;
        UnlockActionBtn.IconColor = DarkAppearance ? Color.FromArgb(28, 24, 12) : Color.White;
        UnlockActionBtn.ForeColor = UnlockActionBtn.IconColor;

        StyleToolIcon(FindPrevBtn, false);
        StyleToolIcon(FindNextBtn, false);
        StyleToolIcon(FindCloseBtn, false);

        StyleFormatControls();

        foreach (NavRowButton b in NavigationButtons)
        {
            b.RowNormalBack = Palette.SidebarBg;
            b.RowHoverBack = Palette.HoverBg;
            b.RowSelectedBack = Palette.SidebarSelected;
            b.ForeColor = Palette.TextPrimary;
            b.IconTint = Palette.Accent;
            b.CountTint = Palette.TextMuted;
            b.SelectedRow = (string)b.Tag == Filter;
            b.Invalidate();
        }

        UpdateToolbarState();
        NativeWindowHelper.ApplyDarkTitleBar(Handle, DarkAppearance);
        PageSurface.Invalidate();
        LockSurface.Invalidate();
    }

    void StyleToolIcon(IconButton b, bool active)
    {
        if (b == null) return;
        b.Active = active;
        b.NormalBack = b.Parent != null ? b.Parent.BackColor : Palette.ToolbarBg;
        b.HoverBack = Palette.HoverBg;
        b.ActiveBack = Palette.AccentSoft;
        b.IconColor = Palette.TextSecondary;
        b.ActiveIconColor = Palette.Accent;
        b.Invalidate();
    }

    void UpdateToolbarState()
    {
        var n = CurrentNote();
        bool hasNote = n != null;
        bool editable = hasNote && !n.Deleted && !IsNoteCurrentlyLocked(n);
        TrashToolbarBtn.Enabled = hasNote && !n.Deleted;
        PinBtn.Enabled = hasNote && !n.Deleted;
        PinBtn.Active = hasNote && n.Pinned;
        LockBtn.Enabled = hasNote && !n.Deleted;
        LockBtn.Icon = (n != null && n.Locked) ? (IsNoteCurrentlyLocked(n) ? IconKind.Lock : IconKind.Unlock) : IconKind.Lock;
        LockBtn.Active = hasNote && n.Locked;
        ChecklistBtn.Enabled = editable;
        FormatBtn.Enabled = editable;
        FormatBtn.Active = editable && FormatVisible;
        ShareBtn.Enabled = hasNote && !IsNoteCurrentlyLocked(n);
        CopyAllBtn.Enabled = hasNote && !IsNoteCurrentlyLocked(n);
        MoreBtn.Enabled = hasNote;
        RestoreButton.Visible = hasNote && n.Deleted;
        NewButton.Visible = !(hasNote && n.Deleted);
        TemplateBtn.Visible = !(hasNote && n.Deleted);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.F1) { ShowAboutAndShortcutsDialog(); return true; }
        if (keyData == (Keys.Control | Keys.K)) { ShowCommandPalette(); return true; }
        if (keyData == (Keys.Control | Keys.N)) { CreateNote(); return true; }
        if (keyData == (Keys.Control | Keys.Shift | Keys.N)) { ShowTemplatesMenu(); return true; }
        if (keyData == (Keys.Control | Keys.Shift | Keys.C)) { CopyAllNote(); return true; }
        if (keyData == (Keys.Control | Keys.Shift | Keys.M)) { ShowTableMenu(); return true; }
        if (keyData == (Keys.Control | Keys.Shift | Keys.T)) { ToggleAlwaysOnTop(); return true; }
        if (keyData == (Keys.Control | Keys.Shift | Keys.I)) { ShowNoteInfoDialog(); return true; }
        if (keyData == (Keys.Control | Keys.F)) { SearchBox.Focus(); SearchBox.SelectAll(); return true; }
        if (keyData == (Keys.Control | Keys.H)) { ToggleFindBar(); return true; }
        if (keyData == (Keys.Control | Keys.S)) { SaveBeforeSwitch(); RefreshNotes(); return true; }
        if (keyData == (Keys.Control | Keys.OemPipe) || keyData == (Keys.Control | Keys.Oem5)) { ToggleSidebar(); return true; }
        if (keyData == Keys.F11) { ToggleFocusMode(); return true; }
        if (keyData == (Keys.Control | Keys.P)) { PrintSelected(); return true; }
        if (keyData == (Keys.Control | Keys.Shift | Keys.P)) { TogglePinCurrent(); return true; }
        if (keyData == (Keys.Control | Keys.Shift | Keys.L)) { InsertChecklist(); return true; }
        if (keyData == (Keys.Control | Keys.Shift | Keys.D)) { InsertDateStamp(); return true; }
        if (keyData == (Keys.Control | Keys.Shift | Keys.H)) { ToggleHighlight(); return true; }
        if (keyData == (Keys.Control | Keys.Shift | Keys.X)) { ToggleTextStyle(FontStyle.Strikeout); return true; }
        if (keyData == (Keys.Control | Keys.Oemplus) || keyData == (Keys.Control | Keys.Add)) { ChangeZoom(10); return true; }
        if (keyData == (Keys.Control | Keys.OemMinus) || keyData == (Keys.Control | Keys.Subtract)) { ChangeZoom(-10); return true; }
        if (keyData == (Keys.Control | Keys.D0) || keyData == (Keys.Control | Keys.NumPad0)) { ResetZoom(); return true; }

        if (BodyBox.Focused && !BodyBox.ReadOnly)
        {
            if (keyData == (Keys.Control | Keys.B)) { ToggleTextStyle(FontStyle.Bold); return true; }
            if (keyData == (Keys.Control | Keys.I)) { ToggleTextStyle(FontStyle.Italic); return true; }
            if (keyData == (Keys.Control | Keys.U)) { ToggleTextStyle(FontStyle.Underline); return true; }
        }
        if (keyData == Keys.Escape && FindSurface.Visible) { CloseFindBar(); return true; }
        if (keyData == Keys.Escape && SearchBox.Focused) { SearchBox.Clear(); return true; }
        if (keyData == Keys.Enter && SearchBox.Focused)
        {
            var first = VisibleNotes().FirstOrDefault();
            if (first != null) { OpenNote(first); if (BodyBox.Visible) BodyBox.Focus(); }
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    static string DisplayTitle(NoteItem note)
    {
        return string.IsNullOrWhiteSpace(note.Title) ? "Новая заметка" : note.Title.Trim();
    }

    static string SafeFileName(string name)
    {
        foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
        return name.Length > 90 ? name.Substring(0, 90) : name;
    }

    static void DisposeChildren(Control parent)
    {
        while (parent.Controls.Count > 0) parent.Controls[0].Dispose();
    }

    [STAThread]
    public static void Main()
    {
        NativeWindowHelper.EnableBestDpiAwareness();
        string key = Convert.ToBase64String(Encoding.UTF8.GetBytes(DataPath.ToUpperInvariant()));
        using (var gate = new System.Threading.Mutex(false, @"Local\LeafletNotes_" + key))
        {
            bool acquired;
            try { acquired = gate.WaitOne(0); }
            catch (System.Threading.AbandonedMutexException) { acquired = true; }
            if (!acquired)
            {
                Process current = Process.GetCurrentProcess();
                foreach (Process p in Process.GetProcessesByName(current.ProcessName))
                {
                    if (p.Id != current.Id && p.MainWindowHandle != IntPtr.Zero)
                    {
                        NativeWindowHelper.ShowWindow(p.MainWindowHandle, 9);
                        NativeWindowHelper.SetForegroundWindow(p.MainWindowHandle);
                        return;
                    }
                }
                MessageBox.Show("Окно «Листка» уже открыто.", "Листок", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new LeafletNotesForm());
            }
            finally { gate.ReleaseMutex(); }
        }
    }
}
