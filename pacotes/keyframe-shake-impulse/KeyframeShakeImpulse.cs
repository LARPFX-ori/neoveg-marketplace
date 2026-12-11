// Keyframe Shake & Impulse — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System;
using System.Drawing;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class KeyframeShakeImpulse : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegKeyframeShake");
        cmd.DisplayName = "Keyframe Shake & Impulse";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        double intensity = 25.0;
        double durationMs = 600.0;
        int steps = 10;
        using (var form = new Form())
        {
            form.Text = "Keyframe Shake & Impulse";
            form.ClientSize = new Size(340, 185);
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.StartPosition = FormStartPosition.CenterScreen;
            var l1 = new Label { Text = "Intensidade (px):", Left = 14, Top = 18, Width = 160 };
            var n1 = new NumericUpDown { Minimum = 2, Maximum = 200, Value = 25, Left = 185, Top = 15, Width = 120 };
            var l2 = new Label { Text = "Duração (ms):", Left = 14, Top = 54, Width = 160 };
            var n2 = new NumericUpDown { Minimum = 100, Maximum = 5000, Increment = 100, Value = 600, Left = 185, Top = 51, Width = 120 };
            var l3 = new Label { Text = "Quadros-chave:", Left = 14, Top = 90, Width = 160 };
            var n3 = new NumericUpDown { Minimum = 3, Maximum = 40, Value = 10, Left = 185, Top = 87, Width = 120 };
            var ok = new Button { Text = "Gerar shake", DialogResult = DialogResult.OK, Left = 136, Top = 136, Width = 96, Height = 30 };
            var cancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Left = 238, Top = 136, Width = 86, Height = 30 };
            form.Controls.AddRange(new Control[] { l1, n1, l2, n2, l3, n3, ok, cancel });
            form.AcceptButton = ok; form.CancelButton = cancel;
            if (form.ShowDialog() != DialogResult.OK) return;
            intensity = (double)n1.Value; durationMs = (double)n2.Value; steps = (int)n3.Value;
        }
        int applied = 0;
        var rng = new Random(2026);
        using (new UndoBlock("Keyframe Shake & Impulse"))
        {
            foreach (Track tr in vegas.Project.Tracks)
            {
                if (!tr.IsVideo()) continue;
                foreach (TrackEvent ev in tr.Events)
                {
                    if (!(ev is VideoEvent ve) || !ve.Selected || ve.Locked) continue;
                    double dur = Math.Min(durationMs, ve.Length.ToMilliseconds());
                    for (int i = 0; i <= steps; i++)
                    {
                        double frac = (double)i / steps;
                        double damp = 1.0 - frac;
                        var kf = new VideoMotionKeyframe(vegas.Project, Timecode.FromMilliseconds(dur * frac));
                        if (i < steps)
                        {
                            float dx = (float)((rng.NextDouble() * 2.0 - 1.0) * intensity * damp);
                            float dy = (float)((rng.NextDouble() * 2.0 - 1.0) * intensity * damp);
                            kf.ScaleBy(new VideoMotionVertex((float)(1.0 - 0.08 * damp), (float)(1.0 - 0.08 * damp)));
                            kf.MoveBy(new VideoMotionVertex(dx, dy));
                            kf.RotateBy((rng.NextDouble() * 2.0 - 1.0) * 0.05 * damp);
                        }
                        ve.VideoMotion.Keyframes.Add(kf);
                    }
                    applied++;
                }
            }
        }
        vegas.ShowMessage(string.Format("Keyframe Shake & Impulse: aplicado a {0} evento(s) de vídeo.", applied));
    }
}
