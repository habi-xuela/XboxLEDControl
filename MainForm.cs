using System;
using System.Drawing;
using System.Windows.Forms;

namespace XboxLEDControl;

public sealed class MainForm : Form
{
    private readonly Label status = new() { AutoSize = true, Text = "Listo. Conecta el mando y pulsa «Apagar LED»." };
    private readonly Button offButton = new() { Text = "Apagar LED", Width = 130, Height = 38 };
    private readonly Button onButton = new() { Text = "Encender LED", Width = 130, Height = 38 };

    public MainForm()
    {
        Text = "Xbox LED Control";
        ClientSize = new Size(430, 160);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        var heading = new Label {
            Text = "Xbox Series X|S — control del botón Xbox",
            AutoSize = true, Font = new Font("Segoe UI", 11, FontStyle.Bold),
            Location = new Point(18, 18)
        };
        status.Location = new Point(20, 62);
        offButton.Location = new Point(20, 100);
        onButton.Location = new Point(165, 100);

        offButton.Click += async (_, _) => await SetLed(false);
        onButton.Click += async (_, _) => await SetLed(true);

        Controls.AddRange(new Control[] { heading, status, offButton, onButton });
    }

    private async System.Threading.Tasks.Task SetLed(bool enabled)
    {
        offButton.Enabled = onButton.Enabled = false;
        status.Text = "Buscando el mando en la interfaz Xbox GIP...";
        try
        {
            var result = await System.Threading.Tasks.Task.Run(() => GipLed.Set(enabled));
            status.Text = result;
        }
        catch (Exception ex)
        {
            status.Text = "No se pudo aplicar el cambio.";
            MessageBox.Show(this, ex.Message, "Xbox LED Control", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            offButton.Enabled = onButton.Enabled = true;
        }
    }
}
