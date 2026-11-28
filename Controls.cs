using System.Drawing.Drawing2D;

namespace XboxLEDControl;

/// <summary>Cabecera con logotipo, título y el mando sobre el degradado verde.</summary>
internal sealed class HeaderPanel : Control
{
    // Imagen del mando (recorte del diseño), incrustada como recurso.
    private static readonly Image? ControllerArt = Assets.Load("header_controller.png");

    public HeaderPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Dock = DockStyle.Top;
        TabStop = false;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Quality(g);
        float s = Theme.ScaleFor(this);
        float W = Width, H = Height;
        var rect = new RectangleF(0, 0, W, H);

        // Fondo: negro → verde oscuro hacia la derecha
        using (var bg = new LinearGradientBrush(rect, Color.FromArgb(3, 5, 4), Color.FromArgb(10, 68, 14), 0f))
            g.FillRectangle(bg, rect);

        // Resplandor verde detrás del mando
        using (var glowPath = new GraphicsPath())
        {
            glowPath.AddEllipse(W * 0.40f, -H * 0.60f, W * 0.82f, H * 2.5f);
            using var glow = new PathGradientBrush(glowPath)
            {
                CenterPoint = new PointF(W * 0.80f, H * 0.95f),
                CenterColor = Color.FromArgb(255, 70, 232, 32),
                SurroundColors = new[] { Color.FromArgb(0, 20, 120, 10) },
            };
            g.FillRectangle(glow, rect);
        }

        // Mando (imagen), anclado a la derecha y desvanecido por la izquierda
        if (ControllerArt is not null)
        {
            float aw = 305.5f * s;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(ControllerArt, new RectangleF(W - aw, 0, aw, H));
        }

        // Línea verde inferior
        using (var line = new LinearGradientBrush(new RectangleF(0, H - 2 * s, W, 2 * s),
                   Color.Transparent, Color.Transparent, 0f))
        {
            line.InterpolationColors = new ColorBlend
            {
                Positions = new[] { 0f, 0.12f, 0.6f, 1f },
                Colors = new[]
                {
                    Color.FromArgb(20, Theme.Green), Color.FromArgb(210, Theme.Green),
                    Color.FromArgb(120, Theme.Green), Color.FromArgb(0, Theme.Green),
                },
            };
            g.FillRectangle(line, 0, H - 2 * s, W, 2 * s);
        }

        // Logotipo + separador vertical
        Icons.XboxLogo(g, new RectangleF(32 * s, H / 2f - 39 * s, 78 * s, 78 * s), Color.White);
        using (var divider = new Pen(Theme.Green, 2.5f * s))
            g.DrawLine(divider, 137 * s, 33 * s, 137 * s, 116 * s);

        // Título en dos colores
        float tx = 161 * s, ty = 38 * s;
        Theme.DrawText(g, "Xbox", Theme.TitleFont, Color.White, tx, ty);
        float xboxW = Theme.Measure(g, "Xbox", Theme.TitleFont).Width;
        float gap = Theme.TitleFont.SizeInPoints * (g.DpiX / 72f) * 0.27f;
        Theme.DrawText(g, "LED Control", Theme.TitleFont, Theme.Green, tx + xboxW + gap, ty);

        Theme.DrawText(g, "Controla el LED de tu mando Xbox", Theme.SubtitleFont,
            Color.FromArgb(235, 238, 240), tx, 86 * s);
    }
}

/// <summary>Panel oscuro de esquinas redondeadas.</summary>
internal sealed class CardPanel : Panel
{
    public CardPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Card;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Quality(g);
        float s = Theme.ScaleFor(this);
        g.Clear(Parent?.BackColor ?? Theme.Window);
        var rect = new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f);
        using var path = Theme.RoundRect(rect, 18 * s);
        using (var fill = new SolidBrush(Theme.Card)) g.FillPath(fill, path);
        using (var pen = new Pen(Theme.CardBorder, Math.Max(1f, 1.3f * s))) g.DrawPath(pen, path);
        base.OnPaint(e);
    }
}

internal enum ButtonKind { Primary, Neutral, Secondary }
internal enum ButtonIcon { None, Xbox, Refresh }

/// <summary>Botón con degradado, esquinas redondeadas e icono.</summary>
internal sealed class RoundButton : Button
{
    private bool hover, down;

    public ButtonKind Kind { get; set; } = ButtonKind.Neutral;
    public ButtonIcon Icon { get; set; } = ButtonIcon.None;
    public Font LabelFont { get; set; } = Theme.SmallButtonFont;

    public RoundButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        ForeColor = Theme.Text;
        Cursor = Cursors.Hand;
        UseVisualStyleBackColor = false;
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Quality(g);
        float s = Theme.ScaleFor(this);
        g.Clear(Parent?.BackColor ?? Theme.Card);

        Color top, bottom, border;
        switch (Kind)
        {
            case ButtonKind.Primary:
                top = Theme.GreenLight; bottom = Theme.GreenDark; border = Color.FromArgb(112, 242, 62); break;
            case ButtonKind.Neutral:
                top = Color.FromArgb(64, 69, 78); bottom = Color.FromArgb(38, 42, 49); border = Color.FromArgb(92, 98, 108); break;
            default:
                top = Color.FromArgb(54, 59, 68); bottom = Color.FromArgb(34, 38, 45); border = Color.FromArgb(80, 86, 96); break;
        }

        Color textColor = ForeColor;
        if (!Enabled)
        {
            top = Theme.Mix(top, Theme.Card, 0.6f);
            bottom = Theme.Mix(bottom, Theme.Card, 0.6f);
            border = Theme.Mix(border, Theme.Card, 0.6f);
            textColor = Theme.Mix(textColor, Theme.Card, 0.55f);
        }
        else if (down)
        {
            top = Theme.Mix(top, Color.Black, 0.25f); bottom = Theme.Mix(bottom, Color.Black, 0.25f);
        }
        else if (hover)
        {
            top = Theme.Mix(top, Color.White, 0.12f); bottom = Theme.Mix(bottom, Color.White, 0.08f);
        }

        var rect = new RectangleF(1f, 1f, Width - 3f, Height - 3f);
        using var path = Theme.RoundRect(rect, Math.Min(Height * 0.2f, 14 * s));
        using (var fill = new LinearGradientBrush(rect, top, bottom, 90f)) g.FillPath(fill, path);
        using (var pen = new Pen(border, Math.Max(1f, 1.4f * s))) g.DrawPath(pen, path);

        if (Focused && ShowFocusCues)
        {
            var inner = RectangleF.Inflate(rect, -4 * s, -4 * s);
            using var focusPath = Theme.RoundRect(inner, Math.Min(Height * 0.15f, 10 * s));
            using var focusPen = new Pen(Color.FromArgb(150, 255, 255, 255), Math.Max(1f, s)) { DashStyle = DashStyle.Dot };
            g.DrawPath(focusPen, focusPath);
        }

        // Contenido: icono + texto centrados
        float iconSize = Height * (Icon == ButtonIcon.Xbox ? 0.54f : 0.55f);
        float gap = Icon == ButtonIcon.None ? 0f : 18 * s;
        float textW = Theme.Measure(g, Text, LabelFont).Width;
        float iconW = Icon == ButtonIcon.None ? 0f : iconSize;
        float x = (Width - (iconW + gap + textW)) / 2f;
        float cy = Height / 2f - 0.5f;

        if (Icon == ButtonIcon.Xbox)
        {
            Icons.XboxLogo(g, new RectangleF(x, cy - iconSize / 2f, iconSize, iconSize), textColor);
        }
        else if (Icon == ButtonIcon.Refresh)
        {
            Icons.Refresh(g, new RectangleF(x, cy - iconSize / 2f, iconSize, iconSize), textColor, 2.6f * s);
        }
        Theme.DrawTextCentered(g, Text, LabelFont, textColor, x + iconW + gap, cy);
    }
}

/// <summary>Desplegable oscuro con icono de mando y chevron.</summary>
internal sealed class DarkSelect : Control
{
    private readonly List<string> items = new();
    private int selected = -1;
    private bool hover;
    private ContextMenuStrip? menu;

    public event EventHandler? SelectedIndexChanged;
    public string Placeholder { get; set; } = "";
    public string? SelectedText => selected >= 0 && selected < items.Count ? items[selected] : null;
    public int ItemCount => items.Count;

    public int SelectedIndex
    {
        get => selected;
        set
        {
            if (selected == value) return;
            selected = value;
            Invalidate();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public DarkSelect()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        TabStop = true;
        Cursor = Cursors.Hand;
        Font = Theme.FieldFont;
        ForeColor = Theme.Text;
    }

    public void SetItems(IEnumerable<string> source)
    {
        string? previous = SelectedText;
        items.Clear();
        items.AddRange(source);
        int index = previous is null ? -1 : items.IndexOf(previous);
        if (index < 0 && items.Count > 0) index = 0;
        selected = -1;
        SelectedIndex = index;
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
    protected override void OnClick(EventArgs e) { Focus(); ShowMenu(); base.OnClick(e); }

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Up or Keys.Down || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        switch (e.KeyCode)
        {
            case Keys.Down when selected < items.Count - 1: SelectedIndex = selected + 1; e.Handled = true; break;
            case Keys.Up when selected > 0: SelectedIndex = selected - 1; e.Handled = true; break;
            case Keys.Enter or Keys.Space or Keys.F4: ShowMenu(); e.Handled = true; break;
        }
    }

    private void ShowMenu()
    {
        if (items.Count == 0) return;
        menu?.Dispose();
        menu = new ContextMenuStrip
        {
            ShowImageMargin = false,
            BackColor = Theme.Field,
            ForeColor = Theme.Text,
            Font = Theme.FieldFont,
            Renderer = new DarkMenuRenderer(),
            MinimumSize = new Size(Width, 0),
        };
        for (int i = 0; i < items.Count; i++)
        {
            int index = i;
            var item = new ToolStripMenuItem(items[i])
            {
                ForeColor = Theme.Text,
                BackColor = Theme.Field,
                Padding = new Padding(10, 8, 10, 8),
            };
            item.Click += (_, _) => SelectedIndex = index;
            menu.Items.Add(item);
        }
        menu.Show(this, new Point(0, Height + 4));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Quality(g);
        float s = Theme.ScaleFor(this);
        g.Clear(Parent?.BackColor ?? Theme.Card);

        var rect = new RectangleF(1f, 1f, Width - 3f, Height - 3f);
        using var path = Theme.RoundRect(rect, 11 * s);
        using (var fill = new SolidBrush(Theme.Field)) g.FillPath(fill, path);
        Color border = Focused && ShowFocusCues ? Theme.GreenLight
            : hover ? Color.FromArgb(140, 146, 156) : Theme.FieldBorder;
        using (var pen = new Pen(border, Math.Max(1f, 1.6f * s))) g.DrawPath(pen, path);

        float cy = Height / 2f;
        Icons.Gamepad(g, new RectangleF(18 * s, cy - 12 * s, 31 * s, 24 * s), Theme.Text, 1.8f * s);

        string? text = SelectedText;
        Theme.DrawTextCentered(g, text ?? Placeholder, Font, text is null ? Theme.TextDim : ForeColor, 65 * s, cy);

        Icons.Chevron(g, new PointF(Width - 21 * s, cy), 6.5f * s, Theme.Text, 2f * s);
    }
}

internal sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
{
    public DarkMenuRenderer() : base(new DarkColors()) { RoundedEdges = false; }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor = Theme.Text;
        base.OnRenderItemText(e);
    }

    private sealed class DarkColors : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => Theme.Field;
        public override Color MenuBorder => Theme.FieldBorder;
        public override Color MenuItemBorder => Color.FromArgb(70, 160, 40);
        public override Color MenuItemSelected => Color.FromArgb(36, 62, 34);
        public override Color MenuItemSelectedGradientBegin => Color.FromArgb(36, 62, 34);
        public override Color MenuItemSelectedGradientEnd => Color.FromArgb(36, 62, 34);
        public override Color ImageMarginGradientBegin => Theme.Field;
        public override Color ImageMarginGradientMiddle => Theme.Field;
        public override Color ImageMarginGradientEnd => Theme.Field;
    }
}

/// <summary>Barra de estado redondeada con icono según el tipo de mensaje.</summary>
internal sealed class StatusBar : Control
{
    private StatusKind kind = StatusKind.Info;

    public StatusBar()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Font = Theme.StatusFont;
        ForeColor = Theme.Text;
        TabStop = false;
    }

    public void Set(string message, StatusKind statusKind)
    {
        kind = statusKind;
        Text = message;
        Invalidate();
    }

    protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Quality(g);
        float s = Theme.ScaleFor(this);
        g.Clear(Parent?.BackColor ?? Theme.Card);

        var rect = new RectangleF(1f, 1f, Width - 3f, Height - 3f);
        using var path = Theme.RoundRect(rect, 12 * s);
        using (var fill = new SolidBrush(Theme.Field)) g.FillPath(fill, path);
        using (var pen = new Pen(Theme.CardBorder, Math.Max(1f, 1.4f * s))) g.DrawPath(pen, path);

        float icon = 26 * s, cy = Height / 2f;
        Icons.Status(g, kind, new RectangleF(20 * s, cy - icon / 2f, icon, icon), 2f * s);
        Theme.DrawTextCentered(g, Text, Font, ForeColor, 20 * s + icon + 16 * s, cy);
    }
}
