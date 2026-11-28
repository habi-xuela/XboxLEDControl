using System.Drawing.Drawing2D;

namespace XboxLEDControl;

internal enum StatusKind { Info, Busy, Success, Warning, Error }

/// <summary>Iconos dibujados con GDI+.</summary>
internal static class Icons
{
    private static readonly Image? LogoImage = Assets.Load("xbox_logo.png");

    /// <summary>Logotipo Xbox real (blanco con la «X» transparente), teñido con el color indicado.</summary>
    public static void XboxLogo(Graphics g, RectangleF r, Color color)
    {
        if (LogoImage is null) return;
        var matrix = new System.Drawing.Imaging.ColorMatrix(new[]
        {
            new[] { color.R / 255f, 0f, 0f, 0f, 0f },
            new[] { 0f, color.G / 255f, 0f, 0f, 0f },
            new[] { 0f, 0f, color.B / 255f, 0f, 0f },
            new[] { 0f, 0f, 0f, color.A / 255f, 0f },
            new[] { 0f, 0f, 0f, 0f, 1f },
        });
        using var attrs = new System.Drawing.Imaging.ImageAttributes();
        attrs.SetColorMatrix(matrix);
        attrs.SetWrapMode(WrapMode.TileFlipXY);
        var state = g.Save();
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.DrawImage(LogoImage, Rectangle.Round(r), 0, 0, LogoImage.Width, LogoImage.Height, GraphicsUnit.Pixel, attrs);
        g.Restore(state);
    }

    /// <summary>Icono de mando (contorno).</summary>
    public static void Gamepad(Graphics g, RectangleF r, Color c, float stroke)
    {
        float w = r.Width, h = r.Height;
        PointF P(float x, float y) => new(r.X + x * w, r.Y + y * h);

        using var path = new GraphicsPath();
        path.AddLine(P(0.27f, 0.10f), P(0.73f, 0.10f));
        path.AddBezier(P(0.73f, 0.10f), P(0.90f, 0.10f), P(0.99f, 0.45f), P(0.99f, 0.72f));
        path.AddBezier(P(0.99f, 0.72f), P(0.99f, 0.97f), P(0.80f, 1.00f), P(0.72f, 0.84f));
        path.AddLine(P(0.72f, 0.84f), P(0.66f, 0.72f));
        path.AddLine(P(0.66f, 0.72f), P(0.34f, 0.72f));
        path.AddLine(P(0.34f, 0.72f), P(0.28f, 0.84f));
        path.AddBezier(P(0.28f, 0.84f), P(0.20f, 1.00f), P(0.01f, 0.97f), P(0.01f, 0.72f));
        path.AddBezier(P(0.01f, 0.72f), P(0.01f, 0.45f), P(0.10f, 0.10f), P(0.27f, 0.10f));
        path.CloseFigure();

        using var pen = new Pen(c, stroke) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawPath(pen, path);

        // Cruceta (+) y botones
        float cx = r.X + w * 0.28f, cy = r.Y + h * 0.40f, a = w * 0.07f;
        g.DrawLine(pen, cx - a, cy, cx + a, cy);
        g.DrawLine(pen, cx, cy - a, cx, cy + a);
        using var dot = new SolidBrush(c);
        float d = Math.Max(stroke * 1.2f, 2f);
        g.FillEllipse(dot, r.X + w * 0.70f - d / 2, r.Y + h * 0.31f - d / 2, d, d);
        g.FillEllipse(dot, r.X + w * 0.79f - d / 2, r.Y + h * 0.42f - d / 2, d, d);
    }

    /// <summary>Icono de actualizar: dos flechas circulares.</summary>
    public static void Refresh(Graphics g, RectangleF r, Color c, float stroke)
    {
        var box = RectangleF.Inflate(r, -stroke * 2f, -stroke * 2f);
        using var pen = new Pen(c, stroke);
        g.DrawArc(pen, box, 205, 125);
        g.DrawArc(pen, box, 25, 125);
        using var brush = new SolidBrush(c);
        Arrow(g, brush, box, 330, stroke * 2.4f);
        Arrow(g, brush, box, 150, stroke * 2.4f);
    }

    private static void Arrow(Graphics g, Brush b, RectangleF box, float deg, float size)
    {
        float rad = deg * MathF.PI / 180f;
        float cx = box.X + box.Width / 2f, cy = box.Y + box.Height / 2f, radius = box.Width / 2f;
        var end = new PointF(cx + radius * MathF.Cos(rad), cy + radius * MathF.Sin(rad));
        var tan = new PointF(-MathF.Sin(rad), MathF.Cos(rad)); // sentido horario
        var nor = new PointF(MathF.Cos(rad), MathF.Sin(rad));
        var tip = new PointF(end.X + tan.X * size * 1.1f, end.Y + tan.Y * size * 1.1f);
        var p1 = new PointF(end.X + nor.X * size * 0.75f, end.Y + nor.Y * size * 0.75f);
        var p2 = new PointF(end.X - nor.X * size * 0.75f, end.Y - nor.Y * size * 0.75f);
        g.FillPolygon(b, new[] { tip, p1, p2 });
    }

    /// <summary>Chevron (flecha hacia abajo) del desplegable.</summary>
    public static void Chevron(Graphics g, PointF center, float halfWidth, Color c, float stroke)
    {
        using var pen = new Pen(c, stroke) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        g.DrawLines(pen, new[]
        {
            new PointF(center.X - halfWidth, center.Y - halfWidth * 0.5f),
            new PointF(center.X, center.Y + halfWidth * 0.5f),
            new PointF(center.X + halfWidth, center.Y - halfWidth * 0.5f),
        });
    }

    /// <summary>Icono circular de estado (información, correcto, aviso, error).</summary>
    public static void Status(Graphics g, StatusKind kind, RectangleF r, float stroke)
    {
        Color c = kind switch
        {
            StatusKind.Success => Theme.Green,
            StatusKind.Warning => Theme.Warning,
            StatusKind.Error => Theme.Danger,
            _ => Theme.Info,
        };
        using var pen = new Pen(c, stroke) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        using var brush = new SolidBrush(c);
        g.DrawEllipse(pen, RectangleF.Inflate(r, -stroke / 2f, -stroke / 2f));

        float w = r.Width, h = r.Height, cx = r.X + w / 2f;
        float dot = stroke * 1.35f;
        switch (kind)
        {
            case StatusKind.Success:
                g.DrawLines(pen, new[]
                {
                    new PointF(r.X + w * 0.28f, r.Y + h * 0.52f),
                    new PointF(r.X + w * 0.44f, r.Y + h * 0.67f),
                    new PointF(r.X + w * 0.73f, r.Y + h * 0.35f),
                });
                break;
            case StatusKind.Warning:
            case StatusKind.Error:
                g.DrawLine(pen, cx, r.Y + h * 0.26f, cx, r.Y + h * 0.58f);
                g.FillEllipse(brush, cx - dot / 2f, r.Y + h * 0.73f - dot / 2f, dot, dot);
                break;
            default: // Info / Busy: «i»
                g.FillEllipse(brush, cx - dot / 2f, r.Y + h * 0.27f - dot / 2f, dot, dot);
                g.DrawLine(pen, cx, r.Y + h * 0.45f, cx, r.Y + h * 0.73f);
                break;
        }
    }
}
