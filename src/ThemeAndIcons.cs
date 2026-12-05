using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

public enum IconKind
{
    SidebarToggle,
    ListView,
    GalleryView,
    Compose,
    Trash,
    Pin,
    Lock,
    Unlock,
    Folder,
    AllNotes,
    Checklist,
    Tags,
    Search,
    Sort,
    Format,
    Highlight,
    BulletList,
    NumberList,
    Divider,
    Share,
    More,
    Sun,
    Moon,
    Focus,
    Plus,
    Close,
    Restore,
    Info,
    ChevronDown,
    Calendar,
    Strike,
    Palette,
    Template,
    Command,
    WindowPin,
    Timer,
    Copy,
    Check,
    Table,
    Sound
}

public sealed class ApplePalette
{
    public bool Dark;
    public Color Accent;
    public Color AccentHover;
    public Color AccentSoft;
    public Color ToolbarBg;
    public Color SidebarBg;
    public Color ListBg;
    public Color EditorBg;
    public Color CardBg;
    public Color InputBg;
    public Color SidebarSelected;
    public Color NoteSelected;
    public Color HoverBg;
    public Color TextPrimary;
    public Color TextSecondary;
    public Color TextMuted;
    public Color Divider;
    public Color HighlightBg;
    public Color Danger;

    public static ApplePalette ForDesign(string design, bool systemDark)
    {
        if (design == "apple-light" || (design == "system" && !systemDark)) return ForMode(false);
        if (design == "apple-dark" || (design == "system" && systemDark)) return ForMode(true);
        if (design == "paper-sepia")
        {
            return new ApplePalette
            {
                Dark = false,
                Accent = Color.FromArgb(184, 107, 39),
                AccentHover = Color.FromArgb(160, 88, 28),
                AccentSoft = Color.FromArgb(238, 218, 186),
                ToolbarBg = Color.FromArgb(245, 237, 224),
                SidebarBg = Color.FromArgb(239, 230, 213),
                ListBg = Color.FromArgb(247, 240, 226),
                EditorBg = Color.FromArgb(251, 246, 236),
                CardBg = Color.FromArgb(241, 232, 216),
                InputBg = Color.FromArgb(234, 223, 205),
                SidebarSelected = Color.FromArgb(224, 210, 186),
                NoteSelected = Color.FromArgb(238, 216, 180),
                HoverBg = Color.FromArgb(239, 229, 210),
                TextPrimary = Color.FromArgb(44, 35, 26),
                TextSecondary = Color.FromArgb(108, 92, 74),
                TextMuted = Color.FromArgb(142, 125, 106),
                Divider = Color.FromArgb(226, 214, 193),
                HighlightBg = Color.FromArgb(250, 227, 156),
                Danger = Color.FromArgb(196, 56, 56)
            };
        }
        if (design == "nordic-slate")
        {
            return new ApplePalette
            {
                Dark = true,
                Accent = Color.FromArgb(94, 168, 255),
                AccentHover = Color.FromArgb(124, 186, 255),
                AccentSoft = Color.FromArgb(34, 54, 82),
                ToolbarBg = Color.FromArgb(32, 38, 50),
                SidebarBg = Color.FromArgb(29, 34, 44),
                ListBg = Color.FromArgb(21, 25, 33),
                EditorBg = Color.FromArgb(24, 28, 36),
                CardBg = Color.FromArgb(36, 42, 54),
                InputBg = Color.FromArgb(36, 42, 54),
                SidebarSelected = Color.FromArgb(46, 55, 71),
                NoteSelected = Color.FromArgb(37, 58, 87),
                HoverBg = Color.FromArgb(36, 42, 54),
                TextPrimary = Color.FromArgb(236, 239, 244),
                TextSecondary = Color.FromArgb(165, 175, 192),
                TextMuted = Color.FromArgb(126, 137, 155),
                Divider = Color.FromArgb(44, 52, 68),
                HighlightBg = Color.FromArgb(52, 74, 108),
                Danger = Color.FromArgb(242, 102, 102)
            };
        }
        if (design == "forest-sage")
        {
            return new ApplePalette
            {
                Dark = true,
                Accent = Color.FromArgb(90, 201, 146),
                AccentHover = Color.FromArgb(118, 216, 168),
                AccentSoft = Color.FromArgb(30, 62, 48),
                ToolbarBg = Color.FromArgb(32, 42, 37),
                SidebarBg = Color.FromArgb(29, 38, 34),
                ListBg = Color.FromArgb(20, 26, 23),
                EditorBg = Color.FromArgb(23, 30, 27),
                CardBg = Color.FromArgb(36, 46, 41),
                InputBg = Color.FromArgb(36, 46, 41),
                SidebarSelected = Color.FromArgb(44, 58, 51),
                NoteSelected = Color.FromArgb(34, 66, 52),
                HoverBg = Color.FromArgb(36, 46, 41),
                TextPrimary = Color.FromArgb(236, 242, 238),
                TextSecondary = Color.FromArgb(165, 182, 172),
                TextMuted = Color.FromArgb(124, 142, 132),
                Divider = Color.FromArgb(43, 56, 50),
                HighlightBg = Color.FromArgb(44, 82, 64),
                Danger = Color.FromArgb(242, 102, 102)
            };
        }
        if (design == "midnight-oled")
        {
            return new ApplePalette
            {
                Dark = true,
                Accent = Color.FromArgb(255, 214, 10),
                AccentHover = Color.FromArgb(255, 226, 68),
                AccentSoft = Color.FromArgb(62, 50, 18),
                ToolbarBg = Color.FromArgb(22, 22, 26),
                SidebarBg = Color.FromArgb(20, 20, 23),
                ListBg = Color.FromArgb(10, 10, 12),
                EditorBg = Color.FromArgb(14, 14, 16),
                CardBg = Color.FromArgb(28, 28, 32),
                InputBg = Color.FromArgb(28, 28, 32),
                SidebarSelected = Color.FromArgb(42, 42, 48),
                NoteSelected = Color.FromArgb(69, 55, 18),
                HoverBg = Color.FromArgb(28, 28, 32),
                TextPrimary = Color.FromArgb(245, 245, 247),
                TextSecondary = Color.FromArgb(161, 161, 166),
                TextMuted = Color.FromArgb(132, 132, 138),
                Divider = Color.FromArgb(36, 36, 41),
                HighlightBg = Color.FromArgb(88, 72, 18),
                Danger = Color.FromArgb(255, 92, 92)
            };
        }
        return ForMode(systemDark);
    }

    public static ApplePalette ForMode(bool dark)
    {
        if (!dark)
        {
            return new ApplePalette
            {
                Dark = false,
                Accent = Color.FromArgb(217, 155, 0),
                AccentHover = Color.FromArgb(196, 138, 0),
                AccentSoft = Color.FromArgb(245, 230, 184),
                ToolbarBg = Color.FromArgb(251, 251, 251),
                SidebarBg = Color.FromArgb(243, 243, 245),
                ListBg = Color.FromArgb(255, 255, 255),
                EditorBg = Color.FromArgb(255, 255, 255),
                CardBg = Color.FromArgb(247, 247, 249),
                InputBg = Color.FromArgb(239, 239, 242),
                SidebarSelected = Color.FromArgb(227, 227, 232),
                NoteSelected = Color.FromArgb(251, 229, 162),
                HoverBg = Color.FromArgb(245, 245, 247),
                TextPrimary = Color.FromArgb(29, 29, 31),
                TextSecondary = Color.FromArgb(110, 110, 115),
                TextMuted = Color.FromArgb(142, 142, 147),
                Divider = Color.FromArgb(229, 229, 234),
                HighlightBg = Color.FromArgb(255, 243, 176),
                Danger = Color.FromArgb(215, 58, 73)
            };
        }
        return new ApplePalette
        {
            Dark = true,
            Accent = Color.FromArgb(255, 214, 10),
            AccentHover = Color.FromArgb(255, 224, 66),
            AccentSoft = Color.FromArgb(74, 63, 29),
            ToolbarBg = Color.FromArgb(38, 38, 41),
            SidebarBg = Color.FromArgb(35, 35, 38),
            ListBg = Color.FromArgb(28, 28, 30),
            EditorBg = Color.FromArgb(30, 30, 32),
            CardBg = Color.FromArgb(44, 44, 46),
            InputBg = Color.FromArgb(44, 44, 46),
            SidebarSelected = Color.FromArgb(58, 58, 61),
            NoteSelected = Color.FromArgb(107, 84, 22),
            HoverBg = Color.FromArgb(44, 44, 46),
            TextPrimary = Color.FromArgb(245, 245, 247),
            TextSecondary = Color.FromArgb(161, 161, 166),
            TextMuted = Color.FromArgb(142, 142, 147),
            Divider = Color.FromArgb(50, 50, 53),
            HighlightBg = Color.FromArgb(94, 77, 18),
            Danger = Color.FromArgb(255, 92, 92)
        };
    }
}

public static class VectorIcons
{
    public static GraphicsPath RoundedRect(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        float d = Math.Min(radius * 2f, Math.Min(rect.Width, rect.Height));
        if (d < 1.5f)
        {
            path.AddRectangle(rect);
            return path;
        }
        path.AddArc(rect.Left, rect.Top, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Top, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.Left, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void Draw(Graphics g, IconKind kind, RectangleF box, Color color, float strokeWidth)
    {
        SmoothingMode oldMode = g.SmoothingMode;
        PixelOffsetMode oldOffset = g.PixelOffsetMode;
        TextRenderingHint oldTextHint = g.TextRenderingHint;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        float x = box.X;
        float y = box.Y;
        float w = box.Width;
        float h = box.Height;
        float cx = x + w * 0.5f;
        float cy = y + h * 0.5f;

        using (var pen = new Pen(color, strokeWidth) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
        using (var brush = new SolidBrush(color))
        {
            switch (kind)
            {
                case IconKind.SidebarToggle:
                {
                    using (var gp = RoundedRect(new RectangleF(x + w * 0.08f, y + h * 0.16f, w * 0.84f, h * 0.68f), 2.5f))
                        g.DrawPath(pen, gp);
                    g.DrawLine(pen, x + w * 0.36f, y + h * 0.18f, x + w * 0.36f, y + h * 0.82f);
                    g.DrawLine(pen, x + w * 0.17f, y + h * 0.34f, x + w * 0.27f, y + h * 0.34f);
                    g.DrawLine(pen, x + w * 0.17f, y + h * 0.50f, x + w * 0.27f, y + h * 0.50f);
                    break;
                }
                case IconKind.ListView:
                {
                    for (int i = 0; i < 3; i++)
                    {
                        float ly = y + h * (0.26f + i * 0.24f);
                        g.FillEllipse(brush, x + w * 0.12f, ly - 1.3f, 2.6f, 2.6f);
                        g.DrawLine(pen, x + w * 0.32f, ly, x + w * 0.88f, ly);
                    }
                    break;
                }
                case IconKind.GalleryView:
                {
                    float cell = w * 0.34f;
                    float r = 2f;
                    using (var p1 = RoundedRect(new RectangleF(x + w * 0.11f, y + h * 0.11f, cell, cell), r)) g.DrawPath(pen, p1);
                    using (var p2 = RoundedRect(new RectangleF(x + w * 0.55f, y + h * 0.11f, cell, cell), r)) g.DrawPath(pen, p2);
                    using (var p3 = RoundedRect(new RectangleF(x + w * 0.11f, y + h * 0.55f, cell, cell), r)) g.DrawPath(pen, p3);
                    using (var p4 = RoundedRect(new RectangleF(x + w * 0.55f, y + h * 0.55f, cell, cell), r)) g.DrawPath(pen, p4);
                    break;
                }
                case IconKind.Compose:
                {
                    // Square with open top-right corner + diagonal pencil
                    g.DrawLine(pen, x + w * 0.52f, y + h * 0.16f, x + w * 0.22f, y + h * 0.16f);
                    g.DrawArc(pen, x + w * 0.14f, y + h * 0.16f, w * 0.16f, h * 0.16f, 180, 90);
                    g.DrawLine(pen, x + w * 0.14f, y + h * 0.24f, x + w * 0.14f, y + h * 0.78f);
                    g.DrawArc(pen, x + w * 0.14f, y + h * 0.70f, w * 0.16f, h * 0.16f, 90, 90);
                    g.DrawLine(pen, x + w * 0.22f, y + h * 0.86f, x + w * 0.76f, y + h * 0.86f);
                    g.DrawArc(pen, x + w * 0.68f, y + h * 0.70f, w * 0.16f, h * 0.16f, 0, 90);
                    g.DrawLine(pen, x + w * 0.84f, y + h * 0.78f, x + w * 0.84f, y + h * 0.48f);
                    // Pencil shaft
                    g.DrawLine(pen, x + w * 0.42f, y + h * 0.58f, x + w * 0.84f, y + h * 0.16f);
                    g.DrawLine(pen, x + w * 0.37f, y + h * 0.63f, x + w * 0.46f, y + h * 0.59f);
                    break;
                }
                case IconKind.Trash:
                {
                    g.DrawLine(pen, x + w * 0.18f, y + h * 0.25f, x + w * 0.82f, y + h * 0.25f);
                    g.DrawLine(pen, x + w * 0.37f, y + h * 0.15f, x + w * 0.63f, y + h * 0.15f);
                    g.DrawLine(pen, x + w * 0.37f, y + h * 0.15f, x + w * 0.35f, y + h * 0.25f);
                    g.DrawLine(pen, x + w * 0.63f, y + h * 0.15f, x + w * 0.65f, y + h * 0.25f);
                    g.DrawPolygon(pen, new PointF[] {
                        new PointF(x + w * 0.25f, y + h * 0.26f),
                        new PointF(x + w * 0.75f, y + h * 0.26f),
                        new PointF(x + w * 0.70f, y + h * 0.86f),
                        new PointF(x + w * 0.30f, y + h * 0.86f)
                    });
                    g.DrawLine(pen, x + w * 0.42f, y + h * 0.40f, x + w * 0.42f, y + h * 0.73f);
                    g.DrawLine(pen, x + w * 0.58f, y + h * 0.40f, x + w * 0.58f, y + h * 0.73f);
                    break;
                }
                case IconKind.Pin:
                {
                    g.DrawLine(pen, x + w * 0.30f, y + h * 0.16f, x + w * 0.70f, y + h * 0.16f);
                    g.DrawLine(pen, x + w * 0.36f, y + h * 0.16f, x + w * 0.34f, y + h * 0.45f);
                    g.DrawLine(pen, x + w * 0.64f, y + h * 0.16f, x + w * 0.66f, y + h * 0.45f);
                    g.DrawLine(pen, x + w * 0.22f, y + h * 0.56f, x + w * 0.78f, y + h * 0.56f);
                    g.DrawLine(pen, x + w * 0.34f, y + h * 0.45f, x + w * 0.22f, y + h * 0.56f);
                    g.DrawLine(pen, x + w * 0.66f, y + h * 0.45f, x + w * 0.78f, y + h * 0.56f);
                    g.DrawLine(pen, cx, y + h * 0.56f, cx, y + h * 0.89f);
                    break;
                }
                case IconKind.Lock:
                {
                    g.DrawArc(pen, x + w * 0.28f, y + h * 0.12f, w * 0.44f, h * 0.42f, 180, 180);
                    g.DrawLine(pen, x + w * 0.28f, y + h * 0.33f, x + w * 0.28f, y + h * 0.44f);
                    g.DrawLine(pen, x + w * 0.72f, y + h * 0.33f, x + w * 0.72f, y + h * 0.44f);
                    using (var body = RoundedRect(new RectangleF(x + w * 0.20f, y + h * 0.44f, w * 0.60f, h * 0.42f), 2.5f))
                        g.DrawPath(pen, body);
                    g.FillEllipse(brush, cx - 1.5f, y + h * 0.61f, 3f, 3f);
                    break;
                }
                case IconKind.Unlock:
                {
                    g.DrawArc(pen, x + w * 0.32f, y + h * 0.12f, w * 0.42f, h * 0.38f, 195, 165);
                    g.DrawLine(pen, x + w * 0.74f, y + h * 0.31f, x + w * 0.74f, y + h * 0.44f);
                    using (var body = RoundedRect(new RectangleF(x + w * 0.20f, y + h * 0.44f, w * 0.60f, h * 0.42f), 2.5f))
                        g.DrawPath(pen, body);
                    g.FillEllipse(brush, cx - 1.5f, y + h * 0.61f, 3f, 3f);
                    break;
                }
                case IconKind.Folder:
                {
                    var pts = new PointF[] {
                        new PointF(x + w * 0.10f, y + h * 0.24f),
                        new PointF(x + w * 0.40f, y + h * 0.24f),
                        new PointF(x + w * 0.48f, y + h * 0.33f),
                        new PointF(x + w * 0.90f, y + h * 0.33f),
                        new PointF(x + w * 0.90f, y + h * 0.80f),
                        new PointF(x + w * 0.10f, y + h * 0.80f)
                    };
                    g.DrawPolygon(pen, pts);
                    break;
                }
                case IconKind.AllNotes:
                {
                    using (var gp = RoundedRect(new RectangleF(x + w * 0.16f, y + h * 0.12f, w * 0.68f, h * 0.76f), 2.5f))
                        g.DrawPath(pen, gp);
                    g.DrawLine(pen, x + w * 0.30f, y + h * 0.34f, x + w * 0.70f, y + h * 0.34f);
                    g.DrawLine(pen, x + w * 0.30f, y + h * 0.51f, x + w * 0.70f, y + h * 0.51f);
                    g.DrawLine(pen, x + w * 0.30f, y + h * 0.68f, x + w * 0.56f, y + h * 0.68f);
                    break;
                }
                case IconKind.Checklist:
                {
                    g.DrawEllipse(pen, x + w * 0.13f, y + h * 0.14f, w * 0.74f, h * 0.74f);
                    g.DrawLines(pen, new PointF[] {
                        new PointF(x + w * 0.32f, y + h * 0.52f),
                        new PointF(x + w * 0.45f, y + h * 0.65f),
                        new PointF(x + w * 0.69f, y + h * 0.36f)
                    });
                    break;
                }
                case IconKind.Tags:
                {
                    g.DrawLine(pen, x + w * 0.36f, y + h * 0.15f, x + w * 0.28f, y + h * 0.85f);
                    g.DrawLine(pen, x + w * 0.68f, y + h * 0.15f, x + w * 0.60f, y + h * 0.85f);
                    g.DrawLine(pen, x + w * 0.15f, y + h * 0.36f, x + w * 0.85f, y + h * 0.36f);
                    g.DrawLine(pen, x + w * 0.13f, y + h * 0.64f, x + w * 0.83f, y + h * 0.64f);
                    break;
                }
                case IconKind.Search:
                {
                    g.DrawEllipse(pen, x + w * 0.14f, y + h * 0.14f, w * 0.54f, h * 0.54f);
                    g.DrawLine(pen, x + w * 0.61f, y + h * 0.61f, x + w * 0.86f, y + h * 0.86f);
                    break;
                }
                case IconKind.Sort:
                {
                    g.DrawLine(pen, x + w * 0.15f, y + h * 0.28f, x + w * 0.85f, y + h * 0.28f);
                    g.DrawLine(pen, x + w * 0.25f, y + h * 0.50f, x + w * 0.75f, y + h * 0.50f);
                    g.DrawLine(pen, x + w * 0.37f, y + h * 0.72f, x + w * 0.63f, y + h * 0.72f);
                    break;
                }
                case IconKind.Format:
                {
                    using (var f = new Font("Segoe UI Semibold", Math.Max(8f, h * 0.62f), FontStyle.Regular, GraphicsUnit.Pixel))
                    using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    {
                        g.DrawString("Аа", f, brush, box, sf);
                    }
                    break;
                }
                case IconKind.Highlight:
                {
                    g.DrawLine(pen, x + w * 0.22f, y + h * 0.78f, x + w * 0.78f, y + h * 0.78f);
                    g.DrawPolygon(pen, new PointF[] {
                        new PointF(x + w * 0.28f, y + h * 0.62f),
                        new PointF(x + w * 0.62f, y + h * 0.18f),
                        new PointF(x + w * 0.78f, y + h * 0.30f),
                        new PointF(x + w * 0.44f, y + h * 0.66f)
                    });
                    break;
                }
                case IconKind.BulletList:
                {
                    for (int i = 0; i < 3; i++)
                    {
                        float ly = y + h * (0.24f + i * 0.26f);
                        g.FillEllipse(brush, x + w * 0.13f, ly - 1.5f, 3f, 3f);
                        g.DrawLine(pen, x + w * 0.34f, ly, x + w * 0.87f, ly);
                    }
                    break;
                }
                case IconKind.NumberList:
                {
                    using (var nf = new Font("Segoe UI Semibold", Math.Max(7f, h * 0.34f), FontStyle.Regular, GraphicsUnit.Pixel))
                    {
                        g.DrawString("1", nf, brush, x + w * 0.08f, y + h * 0.10f);
                        g.DrawString("2", nf, brush, x + w * 0.08f, y + h * 0.46f);
                    }
                    g.DrawLine(pen, x + w * 0.38f, y + h * 0.28f, x + w * 0.87f, y + h * 0.28f);
                    g.DrawLine(pen, x + w * 0.38f, y + h * 0.64f, x + w * 0.87f, y + h * 0.64f);
                    break;
                }
                case IconKind.Divider:
                {
                    g.DrawLine(pen, x + w * 0.14f, cy, x + w * 0.86f, cy);
                    break;
                }
                case IconKind.Share:
                {
                    g.DrawLine(pen, cx, y + h * 0.60f, cx, y + h * 0.14f);
                    g.DrawLines(pen, new PointF[] {
                        new PointF(x + w * 0.32f, y + h * 0.32f),
                        new PointF(cx, y + h * 0.14f),
                        new PointF(x + w * 0.68f, y + h * 0.32f)
                    });
                    g.DrawLine(pen, x + w * 0.34f, y + h * 0.42f, x + w * 0.20f, y + h * 0.42f);
                    g.DrawLine(pen, x + w * 0.20f, y + h * 0.42f, x + w * 0.20f, y + h * 0.86f);
                    g.DrawLine(pen, x + w * 0.20f, y + h * 0.86f, x + w * 0.80f, y + h * 0.86f);
                    g.DrawLine(pen, x + w * 0.80f, y + h * 0.86f, x + w * 0.80f, y + h * 0.42f);
                    g.DrawLine(pen, x + w * 0.80f, y + h * 0.42f, x + w * 0.66f, y + h * 0.42f);
                    break;
                }
                case IconKind.More:
                {
                    float r = 1.6f;
                    g.FillEllipse(brush, x + w * 0.20f - r, cy - r, r * 2f, r * 2f);
                    g.FillEllipse(brush, cx - r, cy - r, r * 2f, r * 2f);
                    g.FillEllipse(brush, x + w * 0.80f - r, cy - r, r * 2f, r * 2f);
                    break;
                }
                case IconKind.Sun:
                {
                    float r = w * 0.20f;
                    g.DrawEllipse(pen, cx - r, cy - r, r * 2f, r * 2f);
                    for (int i = 0; i < 8; i++)
                    {
                        double a = i * Math.PI / 4.0;
                        float x1 = cx + (float)(Math.Cos(a) * w * 0.31f);
                        float y1 = cy + (float)(Math.Sin(a) * h * 0.31f);
                        float x2 = cx + (float)(Math.Cos(a) * w * 0.43f);
                        float y2 = cy + (float)(Math.Sin(a) * h * 0.43f);
                        g.DrawLine(pen, x1, y1, x2, y2);
                    }
                    break;
                }
                case IconKind.Moon:
                {
                    using (var path = new GraphicsPath())
                    {
                        path.AddArc(x + w * 0.18f, y + h * 0.14f, w * 0.68f, h * 0.72f, 40, 260);
                        path.AddArc(x + w * 0.36f, y + h * 0.16f, w * 0.52f, h * 0.54f, 260, -180);
                        path.CloseFigure();
                        g.DrawPath(pen, path);
                    }
                    break;
                }
                case IconKind.Focus:
                {
                    g.DrawLines(pen, new PointF[] { new PointF(x + w * 0.16f, y + h * 0.36f), new PointF(x + w * 0.16f, y + h * 0.16f), new PointF(x + w * 0.36f, y + h * 0.16f) });
                    g.DrawLines(pen, new PointF[] { new PointF(x + w * 0.64f, y + h * 0.16f), new PointF(x + w * 0.84f, y + h * 0.16f), new PointF(x + w * 0.84f, y + h * 0.36f) });
                    g.DrawLines(pen, new PointF[] { new PointF(x + w * 0.84f, y + h * 0.64f), new PointF(x + w * 0.84f, y + h * 0.84f), new PointF(x + w * 0.64f, y + h * 0.84f) });
                    g.DrawLines(pen, new PointF[] { new PointF(x + w * 0.36f, y + h * 0.84f), new PointF(x + w * 0.16f, y + h * 0.84f), new PointF(x + w * 0.16f, y + h * 0.64f) });
                    break;
                }
                case IconKind.Plus:
                {
                    g.DrawLine(pen, cx, y + h * 0.20f, cx, y + h * 0.80f);
                    g.DrawLine(pen, x + w * 0.20f, cy, x + w * 0.80f, cy);
                    break;
                }
                case IconKind.Close:
                {
                    g.DrawLine(pen, x + w * 0.25f, y + h * 0.25f, x + w * 0.75f, y + h * 0.75f);
                    g.DrawLine(pen, x + w * 0.75f, y + h * 0.25f, x + w * 0.25f, y + h * 0.75f);
                    break;
                }
                case IconKind.Restore:
                {
                    g.DrawArc(pen, x + w * 0.18f, y + h * 0.18f, w * 0.64f, h * 0.64f, 200, 270);
                    g.DrawLines(pen, new PointF[] {
                        new PointF(x + w * 0.16f, y + h * 0.20f),
                        new PointF(x + w * 0.20f, y + h * 0.42f),
                        new PointF(x + w * 0.40f, y + h * 0.36f)
                    });
                    break;
                }
                case IconKind.Info:
                {
                    g.DrawEllipse(pen, x + w * 0.14f, y + h * 0.14f, w * 0.72f, h * 0.72f);
                    g.FillEllipse(brush, cx - 1.2f, y + h * 0.29f, 2.4f, 2.4f);
                    g.DrawLine(pen, cx, y + h * 0.46f, cx, y + h * 0.70f);
                    break;
                }
                case IconKind.ChevronDown:
                {
                    g.DrawLines(pen, new PointF[] {
                        new PointF(x + w * 0.24f, y + h * 0.36f),
                        new PointF(cx, y + h * 0.64f),
                        new PointF(x + w * 0.76f, y + h * 0.36f)
                    });
                    break;
                }
                case IconKind.Calendar:
                {
                    using (var gp = RoundedRect(new RectangleF(x + w * 0.14f, y + h * 0.22f, w * 0.72f, h * 0.64f), 2f))
                        g.DrawPath(pen, gp);
                    g.DrawLine(pen, x + w * 0.32f, y + h * 0.13f, x + w * 0.32f, y + h * 0.28f);
                    g.DrawLine(pen, x + w * 0.68f, y + h * 0.13f, x + w * 0.68f, y + h * 0.28f);
                    g.DrawLine(pen, x + w * 0.16f, y + h * 0.42f, x + w * 0.84f, y + h * 0.42f);
                    break;
                }
                case IconKind.Strike:
                {
                    using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    using (var f = new Font("Segoe UI", Math.Max(8f, h * 0.68f), FontStyle.Regular, GraphicsUnit.Pixel))
                    {
                        g.DrawString("S", f, brush, box, sf);
                    }
                    g.DrawLine(pen, x + w * 0.18f, cy, x + w * 0.82f, cy);
                    break;
                }
                case IconKind.Palette:
                {
                    g.DrawEllipse(pen, x + w * 0.14f, y + h * 0.14f, w * 0.72f, h * 0.72f);
                    g.FillEllipse(brush, x + w * 0.34f, y + h * 0.30f, 2.6f, 2.6f);
                    g.FillEllipse(brush, x + w * 0.56f, y + h * 0.32f, 2.6f, 2.6f);
                    g.FillEllipse(brush, x + w * 0.32f, y + h * 0.54f, 2.6f, 2.6f);
                    g.FillEllipse(brush, x + w * 0.55f, y + h * 0.56f, 3.2f, 3.2f);
                    break;
                }
                case IconKind.Template:
                {
                    using (var gp = RoundedRect(new RectangleF(x + w * 0.16f, y + h * 0.14f, w * 0.68f, h * 0.72f), 2.5f))
                        g.DrawPath(pen, gp);
                    g.DrawLine(pen, x + w * 0.18f, y + h * 0.36f, x + w * 0.82f, y + h * 0.36f);
                    g.DrawLine(pen, x + w * 0.44f, y + h * 0.36f, x + w * 0.44f, y + h * 0.84f);
                    break;
                }
                case IconKind.Command:
                {
                    float r = w * 0.15f;
                    g.DrawEllipse(pen, x + w * 0.16f, y + h * 0.16f, r * 2f, r * 2f);
                    g.DrawEllipse(pen, x + w * 0.54f, y + h * 0.16f, r * 2f, r * 2f);
                    g.DrawEllipse(pen, x + w * 0.16f, y + h * 0.54f, r * 2f, r * 2f);
                    g.DrawEllipse(pen, x + w * 0.54f, y + h * 0.54f, r * 2f, r * 2f);
                    g.DrawLine(pen, x + w * 0.38f, y + h * 0.38f, x + w * 0.62f, y + h * 0.38f);
                    g.DrawLine(pen, x + w * 0.38f, y + h * 0.62f, x + w * 0.62f, y + h * 0.62f);
                    g.DrawLine(pen, x + w * 0.38f, y + h * 0.38f, x + w * 0.38f, y + h * 0.62f);
                    g.DrawLine(pen, x + w * 0.62f, y + h * 0.38f, x + w * 0.62f, y + h * 0.62f);
                    break;
                }
                case IconKind.WindowPin:
                {
                    using (var gp = RoundedRect(new RectangleF(x + w * 0.14f, y + h * 0.18f, w * 0.72f, h * 0.64f), 2f))
                        g.DrawPath(pen, gp);
                    g.DrawLine(pen, x + w * 0.16f, y + h * 0.36f, x + w * 0.84f, y + h * 0.36f);
                    g.FillEllipse(brush, cx - 2.2f, y + h * 0.54f, 4.4f, 4.4f);
                    break;
                }
                case IconKind.Timer:
                {
                    g.DrawEllipse(pen, x + w * 0.16f, y + h * 0.20f, w * 0.68f, h * 0.68f);
                    g.DrawLine(pen, x + w * 0.40f, y + h * 0.10f, x + w * 0.60f, y + h * 0.10f);
                    g.DrawLine(pen, cx, y + h * 0.54f, cx, y + h * 0.34f);
                    g.DrawLine(pen, cx, y + h * 0.54f, x + w * 0.64f, y + h * 0.60f);
                    break;
                }
                case IconKind.Copy:
                {
                    using (var back = RoundedRect(new RectangleF(x + w * 0.16f, y + h * 0.12f, w * 0.50f, h * 0.60f), 2f))
                        g.DrawPath(pen, back);
                    using (var front = RoundedRect(new RectangleF(x + w * 0.34f, y + h * 0.28f, w * 0.50f, h * 0.60f), 2f))
                        g.DrawPath(pen, front);
                    break;
                }
                case IconKind.Check:
                {
                    g.DrawLines(pen, new PointF[] {
                        new PointF(x + w * 0.20f, y + h * 0.52f),
                        new PointF(x + w * 0.42f, y + h * 0.74f),
                        new PointF(x + w * 0.80f, y + h * 0.28f)
                    });
                    break;
                }
                case IconKind.Table:
                {
                    using (var gp = RoundedRect(new RectangleF(x + w * 0.12f, y + h * 0.16f, w * 0.76f, h * 0.68f), 2f))
                        g.DrawPath(pen, gp);
                    g.DrawLine(pen, x + w * 0.14f, y + h * 0.39f, x + w * 0.86f, y + h * 0.39f);
                    g.DrawLine(pen, x + w * 0.14f, y + h * 0.62f, x + w * 0.86f, y + h * 0.62f);
                    g.DrawLine(pen, x + w * 0.38f, y + h * 0.18f, x + w * 0.38f, y + h * 0.82f);
                    g.DrawLine(pen, x + w * 0.64f, y + h * 0.18f, x + w * 0.64f, y + h * 0.82f);
                    break;
                }
                case IconKind.Sound:
                {
                    g.DrawPolygon(pen, new PointF[] {
                        new PointF(x + w * 0.16f, y + h * 0.38f),
                        new PointF(x + w * 0.34f, y + h * 0.38f),
                        new PointF(x + w * 0.54f, y + h * 0.20f),
                        new PointF(x + w * 0.54f, y + h * 0.80f),
                        new PointF(x + w * 0.34f, y + h * 0.62f),
                        new PointF(x + w * 0.16f, y + h * 0.62f)
                    });
                    g.DrawArc(pen, x + w * 0.52f, y + h * 0.32f, w * 0.22f, h * 0.36f, -55, 110);
                    g.DrawArc(pen, x + w * 0.56f, y + h * 0.20f, w * 0.30f, h * 0.60f, -55, 110);
                    break;
                }
            }
        }

        g.SmoothingMode = oldMode;
        g.PixelOffsetMode = oldOffset;
        g.TextRenderingHint = oldTextHint;
    }
}

public class IconButton : Button
{
    bool hovering;
    bool pressed;

    public IconKind? Icon { get; set; }
    public bool ShowChevron { get; set; }
    public bool Active { get; set; }
    public int Radius { get; set; }
    public int IconSize { get; set; }
    public Color NormalBack { get; set; }
    public Color HoverBack { get; set; }
    public Color ActiveBack { get; set; }
    public Color IconColor { get; set; }
    public Color ActiveIconColor { get; set; }

    public IconButton()
    {
        Radius = 7;
        IconSize = 16;
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
        TabStop = false;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovering = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovering = false; Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); } }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); pressed = false; Invalidate(); }
    protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); pressed = false; Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Color parentBg = Parent == null ? BackColor : Parent.BackColor;
        e.Graphics.Clear(parentBg);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        Color bg = NormalBack != Color.Empty ? NormalBack : BackColor;
        if (Active && ActiveBack != Color.Empty) bg = ActiveBack;
        else if ((hovering || pressed) && HoverBack != Color.Empty) bg = HoverBack;

        if (bg != parentBg && bg != Color.Transparent)
        {
            using (var path = VectorIcons.RoundedRect(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), Radius))
            using (var brush = new SolidBrush(bg))
            {
                e.Graphics.FillPath(brush, path);
            }
        }

        Color fg = Active && ActiveIconColor != Color.Empty ? ActiveIconColor : (IconColor != Color.Empty ? IconColor : ForeColor);
        bool hasText = !string.IsNullOrEmpty(Text);

        if (Icon.HasValue && !hasText)
        {
            float sz = IconSize;
            float ix = (Width - sz) * 0.5f - (ShowChevron ? 4f : 0f);
            float iy = (Height - sz) * 0.5f;
            VectorIcons.Draw(e.Graphics, Icon.Value, new RectangleF(ix, iy, sz, sz), fg, 1.55f);
            if (ShowChevron)
            {
                VectorIcons.Draw(e.Graphics, IconKind.ChevronDown, new RectangleF(ix + sz + 1f, (Height - 8f) * 0.5f, 8f, 8f), fg, 1.3f);
            }
        }
        else if (Icon.HasValue && hasText)
        {
            float sz = IconSize;
            float ix = 10f;
            float iy = (Height - sz) * 0.5f;
            VectorIcons.Draw(e.Graphics, Icon.Value, new RectangleF(ix, iy, sz, sz), fg, 1.5f);
            var textRect = new Rectangle((int)(ix + sz + 6), 0, Math.Max(10, Width - (int)(ix + sz + 12)), Height);
            TextRenderer.DrawText(e.Graphics, Text, Font, textRect, fg,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
        else if (hasText)
        {
            var textRect = Rectangle.Inflate(ClientRectangle, -4, 0);
            TextRenderer.DrawText(e.Graphics, Text, Font, textRect, fg,
                TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }

        if (Focused && ShowFocusCues)
        {
            ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(ClientRectangle, -3, -3), fg, bg);
        }
    }
}

public sealed class NavRowButton : Button
{
    bool hovering;
    public IconKind Icon { get; set; }
    public string CountText { get; set; }
    public bool SelectedRow { get; set; }
    public Color RowNormalBack { get; set; }
    public Color RowHoverBack { get; set; }
    public Color RowSelectedBack { get; set; }
    public Color IconTint { get; set; }
    public Color CountTint { get; set; }
    public Action<PaintEventArgs> CustomPaint { get; set; }

    public NavRowButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
        UseMnemonic = false;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovering = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovering = false; Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (CustomPaint != null)
        {
            CustomPaint(e);
            return;
        }
        Color parentBg = Parent == null ? RowNormalBack : Parent.BackColor;
        e.Graphics.Clear(parentBg);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        Color fill = SelectedRow ? RowSelectedBack : (hovering ? RowHoverBack : RowNormalBack);
        if (fill != parentBg)
        {
            using (var path = VectorIcons.RoundedRect(new RectangleF(1f, 0.5f, Width - 2f, Height - 1f), 7f))
            using (var brush = new SolidBrush(fill))
            {
                e.Graphics.FillPath(brush, path);
            }
        }
        if (SelectedRow)
        {
            using (var accentBar = VectorIcons.RoundedRect(new RectangleF(2.5f, 7f, 3f, Height - 14f), 1.5f))
            using (var ab = new SolidBrush(IconTint))
            {
                e.Graphics.FillPath(ab, accentBar);
            }
        }

        VectorIcons.Draw(e.Graphics, Icon, new RectangleF(10f, (Height - 15f) * 0.5f, 15f, 15f), IconTint, 1.5f);

        int countWidth = string.IsNullOrEmpty(CountText) ? 0 : 34;
        var titleRect = new Rectangle(32, 0, Math.Max(20, Width - 40 - countWidth), Height);
        TextRenderer.DrawText(e.Graphics, Text, Font, titleRect, ForeColor,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        if (!string.IsNullOrEmpty(CountText))
        {
            var countRect = new Rectangle(Width - countWidth - 8, 0, countWidth, Height);
            TextRenderer.DrawText(e.Graphics, CountText, Font, countRect, CountTint,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Right | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }

        if (Focused && ShowFocusCues)
        {
            ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(ClientRectangle, -3, -3), ForeColor, fill);
        }
    }
}

public sealed class RoundedPanel : Panel
{
    public int Radius { get; set; }
    public Color FillColor { get; set; }
    public Color BorderColor { get; set; }

    public RoundedPanel()
    {
        Radius = 8;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Color parentBg = Parent == null ? BackColor : Parent.BackColor;
        e.Graphics.Clear(parentBg);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Color fill = FillColor != Color.Empty ? FillColor : BackColor;
        using (var path = VectorIcons.RoundedRect(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Radius))
        using (var brush = new SolidBrush(fill))
        {
            e.Graphics.FillPath(brush, path);
            if (BorderColor != Color.Empty)
            {
                using (var pen = new Pen(BorderColor, 1f))
                    e.Graphics.DrawPath(pen, path);
            }
        }
    }
}

public sealed class ModernMenuRenderer : ToolStripProfessionalRenderer
{
    readonly ApplePalette palette;

    public ModernMenuRenderer(ApplePalette palette)
        : base(new ModernMenuColors(palette))
    {
        this.palette = palette;
        RoundedEdges = true;
    }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        var rect = new RectangleF(4f, 1f, e.Item.Width - 8f, e.Item.Height - 2f);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        if (e.Item.Selected && e.Item.Enabled)
        {
            using (var path = VectorIcons.RoundedRect(rect, 5f))
            using (var brush = new SolidBrush(palette.SidebarSelected))
            {
                e.Graphics.FillPath(brush, path);
            }
        }
    }

    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Rectangle r = e.ImageRectangle;
        using (var pen = new Pen(palette.Accent, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
        {
            e.Graphics.DrawLines(pen, new PointF[] {
                new PointF(r.Left + 3f, r.Top + r.Height * 0.52f),
                new PointF(r.Left + r.Width * 0.42f, r.Top + r.Height * 0.72f),
                new PointF(r.Right - 3f, r.Top + r.Height * 0.28f)
            });
        }
    }

    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        int y = e.Item.Height / 2;
        using (var pen = new Pen(palette.Divider))
        {
            e.Graphics.DrawLine(pen, 10, y, e.Item.Width - 10, y);
        }
    }
}

sealed class ModernMenuColors : ProfessionalColorTable
{
    readonly ApplePalette palette;
    public ModernMenuColors(ApplePalette palette) { this.palette = palette; }
    public override Color ToolStripDropDownBackground { get { return palette.CardBg; } }
    public override Color ImageMarginGradientBegin { get { return palette.CardBg; } }
    public override Color ImageMarginGradientMiddle { get { return palette.CardBg; } }
    public override Color ImageMarginGradientEnd { get { return palette.CardBg; } }
    public override Color MenuItemSelected { get { return palette.SidebarSelected; } }
    public override Color MenuItemBorder { get { return palette.SidebarSelected; } }
    public override Color MenuBorder { get { return palette.Divider; } }
    public override Color SeparatorDark { get { return palette.Divider; } }
    public override Color SeparatorLight { get { return palette.CardBg; } }
}

public static class AppFonts
{
    static readonly HashSet<string> Installed = LoadInstalled();

    static HashSet<string> LoadInstalled()
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (FontFamily ff in FontFamily.Families)
                set.Add(ff.Name);
        }
        catch { }
        return set;
    }

    static string Pick(params string[] candidates)
    {
        for (int i = 0; i < candidates.Length; i++)
        {
            if (Installed.Contains(candidates[i])) return candidates[i];
        }
        return "Segoe UI";
    }

    public static readonly string UiFamily = Pick("Segoe UI Variable Text", "Segoe UI");
    public static readonly string UiSemiboldFamily = Pick("Segoe UI Variable Text Semibold", "Segoe UI Semibold", "Segoe UI");
    public static readonly string DisplaySemiboldFamily = Pick("Segoe UI Variable Display Semib", "Segoe UI Variable Display", "Segoe UI Semibold", "Segoe UI");
    public static readonly string SmallFamily = Pick("Segoe UI Variable Small", "Segoe UI");
    public static readonly string SmallSemiboldFamily = Pick("Segoe UI Variable Small Semibol", "Segoe UI Variable Small", "Segoe UI Semibold", "Segoe UI");
    public static readonly string MonoFamily = Pick("Cascadia Mono", "Consolas");
    public static readonly string SerifFamily = Pick("Georgia", "Times New Roman", "Segoe UI");

    public static string BodyFamily(string choice)
    {
        if (choice == "serif") return SerifFamily;
        if (choice == "mono") return MonoFamily;
        return UiFamily;
    }

    public static Font TitleFont(string choice)
    {
        if (choice == "serif") return new Font(SerifFamily, 23f, FontStyle.Bold);
        if (choice == "mono") return new Font(MonoFamily, 21f, FontStyle.Bold);
        return new Font(DisplaySemiboldFamily, 24f, FontStyle.Regular);
    }

    public static Font BodyFont(string choice, int scale, FontStyle style)
    {
        float basePt = choice == "mono" ? 11.5f : (choice == "serif" ? 13f : 12.5f);
        float pt = basePt * scale / 100f;
        return new Font(BodyFamily(choice), pt, style);
    }

    public static Font HeadingFont(string choice, float size, FontStyle style)
    {
        if (choice == "serif") return new Font(SerifFamily, size, style);
        if (choice == "mono") return new Font(MonoFamily, Math.Max(10f, size - 1.5f), style);
        if (size >= 18f && (style & FontStyle.Bold) != 0)
            return new Font(DisplaySemiboldFamily, size, style & ~FontStyle.Bold);
        if ((style & FontStyle.Bold) != 0)
            return new Font(UiSemiboldFamily, size, style & ~FontStyle.Bold);
        return new Font(UiFamily, size, style);
    }
}

public sealed class ModernRichTextBox : RichTextBox
{
    static bool msfteditLoaded;

    protected override CreateParams CreateParams
    {
        get
        {
            if (!msfteditLoaded)
            {
                msfteditLoaded = NativeWindowHelper.LoadLibrary("msftedit.dll") != IntPtr.Zero;
            }
            CreateParams cp = base.CreateParams;
            if (msfteditLoaded) cp.ClassName = "RICHEDIT50W";
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        NativeWindowHelper.EnableRichTypography(Handle);
        NativeWindowHelper.SetLineSpacing(Handle, 28, 60);
    }

    public void ApplyReadingSpacing()
    {
        if (!IsHandleCreated) return;
        NativeWindowHelper.EnableRichTypography(Handle);
        NativeWindowHelper.SetLineSpacing(Handle, 28, 60);
    }
}

public static class NativeWindowHelper
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern IntPtr LoadLibrary(string lpFileName);

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    [DllImport("user32.dll")]
    public static extern bool SetProcessDPIAware();

    [DllImport("user32.dll")]
    static extern bool SetProcessDpiAwarenessContext(IntPtr value);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, string lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, ref CharacterFormat format);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, ref ParaFormat2 format);

    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct CharacterFormat
    {
        public uint Size, Mask, Effects;
        public int Height, Offset;
        public uint Color;
        public byte CharacterSet, Pitch;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string Face;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    struct ParaFormat2
    {
        public int cbSize;
        public uint dwMask;
        public ushort wNumbering;
        public ushort wEffects;
        public int dxStartIndent;
        public int dxRightIndent;
        public int dxOffset;
        public ushort wAlignment;
        public short cTabCount;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
        public int[] rgxTabs;
        public int dySpaceBefore;
        public int dySpaceAfter;
        public int dyLineSpacing;
        public short sStyle;
        public byte bLineSpacingRule;
        public byte bOutlineLevel;
        public ushort wShadingWeight;
        public ushort wShadingStyle;
        public ushort wNumberingStart;
        public ushort wNumberingStyle;
        public ushort wNumberingTab;
        public ushort wBorderSpace;
        public ushort wBorderWidth;
        public ushort wBorders;
    }

    public static void EnableBestDpiAwareness()
    {
        try
        {
            // DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = -4
            if (SetProcessDpiAwarenessContext(new IntPtr(-4))) return;
        }
        catch { }
        try { SetProcessDPIAware(); }
        catch { }
    }

    public static void EnableRichTypography(IntPtr handle)
    {
        if (handle == IntPtr.Zero) return;
        // EM_SETTYPOGRAPHYOPTIONS = 0x04CA, TO_ADVANCEDTYPOGRAPHY = 0x0001
        SendMessage(handle, 0x04CA, new IntPtr(1), new IntPtr(1));
    }

    public static void SetLineSpacing(IntPtr handle, int lineSpacingTwentieths, int spaceAfterTwips)
    {
        if (handle == IntPtr.Zero) return;
        var pf = new ParaFormat2();
        pf.cbSize = Marshal.SizeOf(typeof(ParaFormat2));
        pf.rgxTabs = new int[32];
        // PFM_SPACEAFTER = 0x80, PFM_LINESPACING = 0x100
        pf.dwMask = 0x00000180;
        pf.dySpaceAfter = spaceAfterTwips;
        pf.dyLineSpacing = lineSpacingTwentieths;
        pf.bLineSpacingRule = 5;
        // EM_SETPARAFORMAT = 0x0447
        SendMessage(handle, 0x0447, IntPtr.Zero, ref pf);
    }

    public static void ApplyDarkTitleBar(IntPtr handle, bool dark)
    {
        if (handle == IntPtr.Zero) return;
        int val = dark ? 1 : 0;
        if (DwmSetWindowAttribute(handle, 20, ref val, sizeof(int)) != 0)
            DwmSetWindowAttribute(handle, 19, ref val, sizeof(int));
    }

    public static void SetCueBanner(TextBox box, string cue)
    {
        box.HandleCreated += delegate
        {
            SendMessage(box.Handle, 0x1501, new IntPtr(1), cue);
        };
        if (box.IsHandleCreated)
            SendMessage(box.Handle, 0x1501, new IntPtr(1), cue);
    }
}
