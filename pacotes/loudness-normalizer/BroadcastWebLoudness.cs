// Broadcast & Web Loudness — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System;
using System.Drawing;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class BroadcastWebLoudness : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegBroadcastLoudness");
        cmd.DisplayName = "Broadcast & Web Loudness";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        double targetDb = 0.0;
        using (var form = new Form())
        {
            form.Text = "Broadcast & Web Loudness";
            form.ClientSize = new Size(340, 175);
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.StartPosition = FormStartPosition.CenterScreen;
            var r1 = new RadioButton { Text = "Web / YouTube (-14 LUFS — ganho 0 dB)", Checked = true, Left = 14, Top = 18, Width = 310 };
            var r2 = new RadioButton { Text = "Streaming / Podcast (-16 LUFS — -2 dB)", Left = 14, Top = 48, Width = 310 };
            var r3 = new RadioButton { Text = "Broadcast TV EBU R128 (-23 LUFS — -9 dB)", Left = 14, Top = 78, Width = 310 };
            var ok = new Button { Text = "Aplicar", DialogResult = DialogResult.OK, Left = 144, Top = 122, Width = 88, Height = 30 };
            var cancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Left = 238, Top = 122, Width = 86, Height = 30 };
            form.Controls.AddRange(new Control[] { r1, r2, r3, ok, cancel });
            form.AcceptButton = ok; form.CancelButton = cancel;
            if (form.ShowDialog() != DialogResult.OK) return;
            targetDb = r3.Checked ? -9.0 : (r2.Checked ? -2.0 : 0.0);
        }
        double linear = Math.Pow(10.0, targetDb / 20.0);
        int tracks = 0;
        using (new UndoBlock("Broadcast & Web Loudness"))
        {
            foreach (Track tr in vegas.Project.Tracks)
            {
                if (!tr.IsAudio()) continue;
                Envelope env = tr.Envelopes.FindByType(EnvelopeType.Volume);
                if (env == null) { env = new Envelope(EnvelopeType.Volume); tr.Envelopes.Add(env); }
                env.Points.Add(new EnvelopePoint(new Timecode(), linear));
                tracks++;
            }
        }
        vegas.ShowMessage(string.Format("Broadcast & Web Loudness: perfil ({0:+0.#;-0.#;0} dB) aplicado a {1} faixa(s) de áudio.", targetDb, tracks));
    }
}
