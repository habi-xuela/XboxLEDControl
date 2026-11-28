using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace XboxLEDControl;

/// <summary>Carga imágenes incrustadas en el ejecutable.</summary>
internal static class Assets
{
    public static Image? Load(string name)
    {
        try
        {
            using var stream = typeof(Assets).Assembly.GetManifestResourceStream(name);
            if (stream is null) return null;
            using var raw = Image.FromStream(stream);
            return new Bitmap(raw); // copia: no depende del stream
        }
        catch { return null; }
    }
}

/// <summary>Colores, tipografías y utilidades de dibujo compartidas por toda la interfaz.</summary>
internal static class Theme
{
    // Superficies
    public static readonly Color Window = Color.FromArgb(9, 11, 13);
    public static readonly Color Card = Color.FromArgb(22, 25, 29);
    public static readonly Color CardBorder = Color.FromArgb(52, 57, 64);
    public static readonly Color Field = Color.FromArgb(17, 19, 22);
    public static readonly Color FieldBorder = Color.FromArgb(92, 98, 106);

    // Texto
    public static readonly Color Text = Color.FromArgb(246, 248, 250);
    public static readonly Color TextDim = Color.FromArgb(150, 156, 164);

    // Acentos
    public static readonly Color Green = Color.FromArgb(45, 222, 28);
    public static readonly Color GreenLight = Color.FromArgb(86, 222, 36);
    public static readonly Color GreenDark = Color.FromArgb(36, 150, 14);
    public static readonly Color Info = Color.FromArgb(30, 155, 240);
    public static readonly Color Warning = Color.FromArgb(245, 180, 40);
    public static readonly Color Danger = Color.FromArgb(240, 80, 80);

    /// <summary>Tamaño global de la interfaz respecto al diseño original (1.0 = 768×470).</summary>
    public const float UiScale = 0.85f;

    /// <summary>Factor de escala para un control: DPI de pantalla × <see cref="UiScale"/>.</summary>
    public static float ScaleFor(Control control) => control.DeviceDpi / 96f * UiScale;

    // Tipografías (Segoe UI viene con Windows 10/11)
    private static Font Face(string family, float points) =>
        new(family, points * UiScale, FontStyle.Regular, GraphicsUnit.Point);

    public static readonly Font TitleFont = Face("Segoe UI Semibold", 29f);
    public static readonly Font SubtitleFont = Face("Segoe UI", 12f);
    public static readonly Font HeadingFont = Face("Segoe UI Semibold", 13f);
    public static readonly Font FieldFont = Face("Segoe UI", 12f);
    public static readonly Font BigButtonFont = Face("Segoe UI Semibold", 16f);
    public static readonly Font SmallButtonFont = Face("Segoe UI Semibold", 12f);
    public static readonly Font StatusFont = Face("Segoe UI", 10.5f);

    private static readonly StringFormat TextFormat = new(StringFormat.GenericTypographic)
    {
        FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.NoClip,
        Trimming = StringTrimming.None,
    };

    public static void Quality(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
    }

    public static GraphicsPath RoundRect(RectangleF r, float radius)
    {
        var p = new GraphicsPath();
        float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        if (d <= 0) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static SizeF Measure(Graphics g, string text, Font font) =>
        g.MeasureString(text, font, PointF.Empty, TextFormat);

    /// <summary>Dibuja texto con el borde izquierdo en x y centrado verticalmente en yCenter.</summary>
    public static void DrawTextCentered(Graphics g, string text, Font font, Color color, float x, float yCenter)
    {
        using var brush = new SolidBrush(color);
        float h = Measure(g, text, font).Height;
        g.DrawString(text, font, brush, x, yCenter - h / 2f, TextFormat);
    }

    /// <summary>Dibuja texto con la esquina superior izquierda en (x, y).</summary>
    public static void DrawText(Graphics g, string text, Font font, Color color, float x, float y)
    {
        using var brush = new SolidBrush(color);
        g.DrawString(text, font, brush, x, y, TextFormat);
    }

    public static Color Mix(Color a, Color b, float t) => Color.FromArgb(
        (int)(a.A + (b.A - a.A) * t),
        (int)(a.R + (b.R - a.R) * t),
        (int)(a.G + (b.G - a.G) * t),
        (int)(a.B + (b.B - a.B) * t));

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr handle);

    /// <summary>Icono de la ventana: logotipo Xbox blanco.</summary>
    public static Icon AppIcon()
    {
        using var bmp = new Bitmap(64, 64);
        using (var g = Graphics.FromImage(bmp))
        {
            Quality(g);
            g.Clear(Color.Transparent);
            Icons.XboxLogo(g, new RectangleF(2, 2, 60, 60), Color.White);
        }
        IntPtr hIcon = bmp.GetHicon();
        try
        {
            using var temp = Icon.FromHandle(hIcon);
            return (Icon)temp.Clone();
        }
        finally { DestroyIcon(hIcon); }
    }
}
