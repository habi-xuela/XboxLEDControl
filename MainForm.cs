using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace XboxLEDControl;

public sealed class MainForm : Form
{
    private const string DefaultHint = "Selecciona un mando y envía la orden.";

    private readonly HeaderPanel header = new();
    private readonly CardPanel card = new();
    private readonly DarkSelect controllers = new() { Placeholder = "No se detectó ningún mando" };
    private readonly RoundButton refreshButton = new()
    {
        Text = "Buscar mandos", Kind = ButtonKind.Secondary, Icon = ButtonIcon.Refresh,
        LabelFont = Theme.SmallButtonFont,
    };
    private readonly RoundButton offButton = new()
    {
        Text = "Apagar LED", Kind = ButtonKind.Neutral, Icon = ButtonIcon.Xbox,
        LabelFont = Theme.BigButtonFont,
    };
    private readonly RoundButton onButton = new()
    {
        Text = "Encender LED", Kind = ButtonKind.Primary, Icon = ButtonIcon.Xbox,
        LabelFont = Theme.BigButtonFont,
    };
    private readonly StatusBar status = new();

    // Identificador GIP de cada elemento de la lista (mismo orden que el desplegable).
    private IReadOnlyList<ulong> deviceIds = Array.Empty<ulong>();

    public MainForm()
    {
        Text = "Xbox LED Control";
        Icon = Theme.AppIcon();
        BackColor = Theme.Window;
        ForeColor = Theme.Text;
        Font = new Font("Segoe UI", 9f);
        StartPosition = FormStartPosition.CenterScreen;
        DoubleBuffered = true;
        ClientSize = new Size(S(768), S(470));
        MinimumSize = Size;

        header.Height = S(140);

        card.Location = new Point(S(14), header.Height);
        card.Size = new Size(ClientSize.Width - S(28), ClientSize.Height - header.Height - S(14));
        card.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
        card.Paint += PaintCardHeading;
        card.Resize += (_, _) => LayoutCard();

        card.Controls.AddRange(new Control[] { controllers, refreshButton, offButton, onButton, status });
        Controls.Add(card);
        Controls.Add(header);

        status.Set(DefaultHint, StatusKind.Info);
        LayoutCard();

        refreshButton.Click += async (_, _) => await ScanAsync();
        offButton.Click += async (_, _) => await SetLed(false);
        onButton.Click += async (_, _) => await SetLed(true);

        Shown += async (_, _) => await ScanAsync();
    }

    private int S(int value) => (int)Math.Round(value * DeviceDpi / 96.0 * Theme.UiScale);

    private void LayoutCard()
    {
        int margin = S(20), gap = S(20);
        int inner = card.ClientSize.Width - margin * 2;

        int refreshW = S(217);
        int rowY = S(61), rowH = S(48);
        controllers.SetBounds(margin, rowY, inner - refreshW - gap, rowH);
        refreshButton.SetBounds(margin + inner - refreshW, rowY, refreshW, rowH);

        int btnGap = S(19), btnY = S(137), btnH = S(80);
        int btnW = (inner - btnGap) / 2;
        offButton.SetBounds(margin, btnY, btnW, btnH);
        onButton.SetBounds(margin + btnW + btnGap, btnY, inner - btnW - btnGap, btnH);

        int statusMargin = S(16);
        status.SetBounds(statusMargin, S(240), card.ClientSize.Width - statusMargin * 2, S(52));
    }

    private void PaintCardHeading(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Quality(g);
        float s = Theme.ScaleFor(this);
        float cy = 37 * s;
        Icons.Gamepad(g, new RectangleF(23 * s, cy - 15 * s, 45 * s, 31 * s), Theme.Text, 2.4f * s);
        Theme.DrawTextCentered(g, "Mandos detectados:", Theme.HeadingFont, Theme.Text, 87 * s, cy);
    }

    private async Task ScanAsync()
    {
        ulong? previous = controllers.SelectedIndex >= 0 && controllers.SelectedIndex < deviceIds.Count
            ? deviceIds[controllers.SelectedIndex] : null;

        refreshButton.Enabled = offButton.Enabled = onButton.Enabled = false;
        status.Set("Buscando mandos...", StatusKind.Busy);
        try
        {
            var found = await Task.Run(GipLed.Enumerate);
            deviceIds = found;

            var names = new List<string>();
            for (int i = 0; i < found.Count; i++)
                names.Add($"Xbox Wireless Controller ({i + 1})");
            controllers.SetItems(names);

            int keep = previous is null ? -1 : IndexOf(found, previous.Value);
            if (keep >= 0) controllers.SelectedIndex = keep;

            if (found.Count == 0)
                status.Set("No se detectó ningún mando. Enciéndelo y pulsa «Buscar mandos».", StatusKind.Warning);
            else
                status.Set(DefaultHint, StatusKind.Info);
        }
        catch (Exception ex)
        {
            deviceIds = Array.Empty<ulong>();
            controllers.SetItems(Array.Empty<string>());
            status.Set("No se pudo buscar mandos: " + ex.Message, StatusKind.Error);
        }
        finally
        {
            refreshButton.Enabled = offButton.Enabled = onButton.Enabled = true;
        }
    }

    private static int IndexOf(IReadOnlyList<ulong> list, ulong value)
    {
        for (int i = 0; i < list.Count; i++)
            if (list[i] == value) return i;
        return -1;
    }

    private async Task SetLed(bool enabled)
    {
        int index = controllers.SelectedIndex;
        if (index < 0 || index >= deviceIds.Count)
        {
            status.Set("No hay ningún mando seleccionado. Pulsa «Buscar mandos».", StatusKind.Warning);
            return;
        }

        ulong deviceId = deviceIds[index];
        offButton.Enabled = onButton.Enabled = refreshButton.Enabled = false;
        status.Set("Enviando la orden al mando seleccionado...", StatusKind.Busy);
        try
        {
            var result = await Task.Run(() => GipLed.Set(enabled, deviceId));
            status.Set(result, StatusKind.Success);
        }
        catch (Exception ex)
        {
            status.Set("No se pudo aplicar el cambio.", StatusKind.Error);
            MessageBox.Show(this, ex.Message, "Xbox LED Control", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            offButton.Enabled = onButton.Enabled = refreshButton.Enabled = true;
        }
    }

    // ---- Barra de título oscura (Windows 10 20H1+ / Windows 11) ----
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try
        {
            int on = 1;
            DwmSetWindowAttribute(Handle, 20, ref on, sizeof(int));          // modo oscuro
            int caption = 0x00080706;                                        // COLORREF 0x00BBGGRR
            DwmSetWindowAttribute(Handle, 35, ref caption, sizeof(int));     // color de la barra (Win11)
            int border = 0x00225418;
            DwmSetWindowAttribute(Handle, 34, ref border, sizeof(int));      // color del borde (Win11)
            int text = 0x00FFFFFF;
            DwmSetWindowAttribute(Handle, 36, ref text, sizeof(int));        // color del texto (Win11)
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            // Sistemas antiguos: se queda la barra de título clásica.
        }
    }
}
