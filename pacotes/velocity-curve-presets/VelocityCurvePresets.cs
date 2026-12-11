// Velocity Curve Presets — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class VelocityCurvePresets : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegVelocityCurvePresets");
        cmd.DisplayName = "Velocity Curve Presets";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        int preset = 0;
        using (var form = new Form())
        {
            form.Text = "Velocity Curve Presets";
            form.ClientSize = new Size(340, 200);
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.StartPosition = FormStartPosition.CenterScreen;
            var r0 = new RadioButton { Text = "Ramp Up (50% → 200%)", Checked = true, Left = 16, Top = 18, Width = 300 };
            var r1 = new RadioButton { Text = "Ramp Down (200% → 50%)", Left = 16, Top = 48, Width = 300 };
            var r2 = new RadioButton { Text = "Speed Pulse (100% → 250% → 100%)", Left = 16, Top = 78, Width = 300 };
            var r3 = new RadioButton { Text = "Freeze Frame no meio (100% → 0% → 100%)", Left = 16, Top = 108, Width = 300 };
            var ok = new Button { Text = "Aplicar", DialogResult = DialogResult.OK, Left = 144, Top = 150, Width = 86, Height = 30 };
            var cancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Left = 236, Top = 150, Width = 86, Height = 30 };
            form.Controls.AddRange(new Control[] { r0, r1, r2, r3, ok, cancel });
            form.AcceptButton = ok; form.CancelButton = cancel;
            if (form.ShowDialog() != DialogResult.OK) return;
            preset = r1.Checked ? 1 : (r2.Checked ? 2 : (r3.Checked ? 3 : 0));
        }

        int applied = 0;
        using (new UndoBlock("Velocity Curve Presets"))
        {
            foreach (Track tr in vegas.Project.Tracks)
            {
                if (!tr.IsVideo()) continue;
                foreach (TrackEvent ev in tr.Events)
                {
                    if (!ev.Selected || ev.Locked) continue;
                    Envelope env = ev.Envelopes.FindByType(EnvelopeType.Velocity);
                    if (env == null) { env = new Envelope(EnvelopeType.Velocity); ev.Envelopes.Add(env); }
                    double len = ev.Length.ToMilliseconds();
                    if (preset == 0)
                    {
                        env.Points.Add(new EnvelopePoint(new Timecode(), 0.5));
                        env.Points.Add(new EnvelopePoint(Timecode.FromMilliseconds(len), 2.0));
                    }
                    else if (preset == 1)
                    {
                        env.Points.Add(new EnvelopePoint(new Timecode(), 2.0));
                        env.Points.Add(new EnvelopePoint(Timecode.FromMilliseconds(len), 0.5));
                    }
                    else if (preset == 2)
                    {
                        env.Points.Add(new EnvelopePoint(new Timecode(), 1.0));
                        env.Points.Add(new EnvelopePoint(Timecode.FromMilliseconds(len * 0.5), 2.5));
                        env.Points.Add(new EnvelopePoint(Timecode.FromMilliseconds(len), 1.0));
                    }
                    else
                    {
                        env.Points.Add(new EnvelopePoint(new Timecode(), 1.0));
                        env.Points.Add(new EnvelopePoint(Timecode.FromMilliseconds(len * 0.4), 0.0));
                        env.Points.Add(new EnvelopePoint(Timecode.FromMilliseconds(len * 0.6), 0.0));
                        env.Points.Add(new EnvelopePoint(Timecode.FromMilliseconds(len), 1.0));
                    }
                    applied++;
                }
            }
        }
        vegas.ShowMessage(string.Format("Velocity Curve Presets: curva aplicada a {0} evento(s) de vídeo.", applied));
    }
}
