using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

public class NoteItem
{
    public string Id { get; set; }
    public string Title { get; set; }
    public string Body { get; set; }
    public string BodyRtf { get; set; }
    public string Folder { get; set; }
    public bool Pinned { get; set; }
    public bool Deleted { get; set; }
    public long Updated { get; set; }

    // New optional fields with safe defaults for backward compatibility
    public long Created { get; set; }
    public bool Locked { get; set; }
    public string LockHash { get; set; }
    public string LockSalt { get; set; }
    public string LockHint { get; set; }
    public long DeletedAt { get; set; }
    public string ColorTag { get; set; }
}

public class NotesData
{
    public List<string> Folders { get; set; }
    public List<NoteItem> Notes { get; set; }
    public bool Dark { get; set; }
    public string Theme { get; set; }
    public string Sort { get; set; }
    public bool Gallery { get; set; }
    public string LastNote { get; set; }

    // New optional fields with safe defaults
    public bool SidebarCollapsed { get; set; }
    public int FontScale { get; set; }
    public string PaperStyle { get; set; }
    public bool ShowCreatedDate { get; set; }
    public string FontChoice { get; set; }
    public string Design { get; set; }
    public bool AlwaysOnTop { get; set; }
    public bool NarrowColumn { get; set; }
    public string SoundMode { get; set; }
    public bool AutoFormatDisabled { get; set; }
    public bool GlobalHotkeyDisabled { get; set; }

    public NotesData()
    {
        Folders = new List<string>();
        Notes = new List<NoteItem>();
        Dark = false;
        FontScale = 100;
        PaperStyle = "plain";
        FontChoice = "sans";
        Design = "system";
        SoundMode = "soft";
    }
}

public static class NoteHelpers
{
    static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");
    static readonly Regex TagRegex = new Regex(@"(?:^|[\s,(])#([A-Za-zА-Яа-яЁё0-9_-]{2,32})\b", RegexOptions.Compiled);
    static readonly Regex WordRegex = new Regex(@"[A-Za-zА-Яа-яЁё0-9]+", RegexOptions.Compiled);

    public static List<string> ExtractTags(string text)
    {
        var result = new List<string>();
        if (string.IsNullOrEmpty(text)) return result;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        MatchCollection matches = TagRegex.Matches(text);
        for (int i = 0; i < matches.Count; i++)
        {
            string tag = matches[i].Groups[1].Value.ToLowerInvariant();
            if (seen.Add(tag)) result.Add(tag);
        }
        return result;
    }

    public static string NewSalt()
    {
        byte[] bytes = new byte[16];
        using (var rng = new RNGCryptoServiceProvider())
        {
            rng.GetBytes(bytes);
        }
        return Convert.ToBase64String(bytes);
    }

    public static string HashPassword(string password, string salt)
    {
        if (password == null) password = "";
        if (salt == null) salt = "";
        byte[] input = Encoding.UTF8.GetBytes(salt + ":" + password);
        using (var sha = new SHA256Managed())
        {
            byte[] hash = sha.ComputeHash(input);
            return Convert.ToBase64String(hash);
        }
    }

    public static bool VerifyPassword(NoteItem note, string password)
    {
        if (note == null || !note.Locked || string.IsNullOrEmpty(note.LockHash)) return true;
        return string.Equals(HashPassword(password, note.LockSalt), note.LockHash, StringComparison.Ordinal);
    }

    public static int ReadingMinutes(int wordCount)
    {
        return Math.Max(1, (int)Math.Ceiling(wordCount / 180.0));
    }

    public static System.Drawing.Color TagColor(string colorTag)
    {
        if (colorTag == "gold") return System.Drawing.Color.FromArgb(224, 163, 0);
        if (colorTag == "coral") return System.Drawing.Color.FromArgb(229, 91, 91);
        if (colorTag == "blue") return System.Drawing.Color.FromArgb(74, 144, 226);
        if (colorTag == "green") return System.Drawing.Color.FromArgb(71, 184, 129);
        if (colorTag == "violet") return System.Drawing.Color.FromArgb(155, 114, 207);
        return System.Drawing.Color.Empty;
    }

    public static int WordCount(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return 0;
        return WordRegex.Matches(text).Count;
    }

    public static void ChecklistStats(string text, out int doneCount, out int totalCount)
    {
        doneCount = 0;
        totalCount = 0;
        if (string.IsNullOrEmpty(text)) return;
        string[] lines = text.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].TrimStart('\r');
            if (line.StartsWith("○ ", StringComparison.Ordinal) || line.StartsWith("☐ ", StringComparison.Ordinal))
            {
                totalCount++;
            }
            else if (line.StartsWith("● ", StringComparison.Ordinal) || line.StartsWith("☑ ", StringComparison.Ordinal))
            {
                totalCount++;
                doneCount++;
            }
        }
    }

    public static bool HasChecklist(string text)
    {
        int done, total;
        ChecklistStats(text, out done, out total);
        return total > 0;
    }

    public static string NormalizeChecklists(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        if (text.IndexOf('☐') < 0 && text.IndexOf('☑') < 0) return text;
        string[] lines = text.Split('\n');
        bool changed = false;
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            if (line.StartsWith("☐ ", StringComparison.Ordinal))
            {
                lines[i] = "○ " + line.Substring(2);
                changed = true;
            }
            else if (line.StartsWith("☑ ", StringComparison.Ordinal))
            {
                lines[i] = "● " + line.Substring(2);
                changed = true;
            }
        }
        return changed ? string.Join("\n", lines) : text;
    }

    public static string DateBucket(long unixMs)
    {
        if (unixMs <= 0 || unixMs > 253402300799999L) return "Без даты";
        DateTime local = DateTimeOffset.FromUnixTimeMilliseconds(unixMs).LocalDateTime.Date;
        DateTime today = DateTime.Now.Date;
        int days = (int)(today - local).TotalDays;
        if (days <= 0) return "Сегодня";
        if (days == 1) return "Вчера";
        if (days <= 7) return "Предыдущие 7 дней";
        if (days <= 30) return "Предыдущие 30 дней";
        string monthYear = local.ToString("MMMM yyyy", Russian);
        if (monthYear.Length > 0)
            monthYear = char.ToUpper(monthYear[0], Russian) + monthYear.Substring(1);
        return monthYear;
    }

    public static string FormatShortDate(long unixMs)
    {
        if (unixMs <= 0 || unixMs > 253402300799999L) return "Без даты";
        DateTime local = DateTimeOffset.FromUnixTimeMilliseconds(unixMs).LocalDateTime;
        DateTime today = DateTime.Now.Date;
        if (local.Date == today) return local.ToString("HH:mm", Russian);
        if (local.Date == today.AddDays(-1)) return "Вчера";
        if ((today - local.Date).TotalDays < 7)
        {
            string wd = local.ToString("ddd", Russian);
            return wd.TrimEnd('.');
        }
        if (local.Year == today.Year) return local.ToString("d MMM", Russian);
        return local.ToString("dd.MM.yyyy", Russian);
    }

    public static string FormatFullDate(long unixMs)
    {
        if (unixMs <= 0 || unixMs > 253402300799999L) return "Без даты";
        DateTime local = DateTimeOffset.FromUnixTimeMilliseconds(unixMs).LocalDateTime;
        return local.ToString("d MMMM yyyy 'г.,' HH:mm", Russian);
    }
}
