// Fades Personalizados — Script oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.
// Inspiração conceitual: Custom Fades (RatinFX).

using System;
using System.Drawing;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class EntryPoint
{
    public void FromVegas(Vegas vegas)
    {
        if (vegas == null || vegas.Project == null) return;

        double fadeInVal = 15.0;
        double fadeOutVal = 15.0;
        bool useFrames = true;
        bool applyVideo = true;
        bool applyAudio = true;
        bool clampHalf = true;

        using (var form = new Form())
        {
            form.Text = "Fades Personalizados — Neoveg";
            form.ClientSize = new Size(370, 265);
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.StartPosition = FormStartPosition.CenterScreen;
            form.MaximizeBox = false;

            var lUnit = new Label { Text = "Unidade:", Left = 14, Top = 16, Width = 140 };
            var cmbUnit = new ComboBox { Left = 165, Top = 13, Width = 185, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbUnit.Items.AddRange(new object[] { "Quadros (frames)", "Milissegundos (ms)" });
            cmbUnit.SelectedIndex = 0;

            var lIn = new Label { Text = "Duração Fade In:", Left = 14, Top = 52, Width = 140 };
            var nIn = new NumericUpDown { Left = 165, Top = 49, Width = 120, Minimum = 0, Maximum = 60000, DecimalPlaces = 1, Value = (decimal)fadeInVal };

            var lOut = new Label { Text = "Duração Fade Out:", Left = 14, Top = 88, Width = 140 };
            var nOut = new NumericUpDown { Left = 165, Top = 85, Width = 120, Minimum = 0, Maximum = 60000, DecimalPlaces = 1, Value = (decimal)fadeOutVal };

            var chkVid = new CheckBox { Text = "Aplicar em eventos de vídeo", Checked = true, Left = 14, Top = 126, Width = 330 };
            var chkAud = new CheckBox { Text = "Aplicar em eventos de áudio", Checked = true, Left = 14, Top = 154, Width = 330 };
            var chkClamp = new CheckBox { Text = "Limitar cada fade a no máximo 50% do evento", Checked = true, Left = 14, Top = 182, Width = 340 };

            var ok = new Button { Text = "Aplicar fades", DialogResult = DialogResult.OK, Left = 148, Top = 220, Width = 110, Height = 30 };
            var cancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Left = 266, Top = 220, Width = 84, Height = 30 };

            form.Controls.AddRange(new Control[] { lUnit, cmbUnit, lIn, nIn, lOut, nOut, chkVid, chkAud, chkClamp, ok, cancel });
            form.AcceptButton = ok;
            form.CancelButton = cancel;
            if (form.ShowDialog() != DialogResult.OK) return;

            useFrames = cmbUnit.SelectedIndex == 0;
            fadeInVal = (double)nIn.Value;
            fadeOutVal = (double)nOut.Value;
            applyVideo = chkVid.Checked;
            applyAudio = chkAud.Checked;
            clampHalf = chkClamp.Checked;
        }

        double fps = vegas.Project.Video.FrameRate > 0.0 ? vegas.Project.Video.FrameRate : 30.0;
        double inMs = useFrames ? (fadeInVal * 1000.0 / fps) : fadeInVal;
        double outMs = useFrames ? (fadeOutVal * 1000.0 / fps) : fadeOutVal;
        int count = 0;

        using (new UndoBlock("Fades Personalizados"))
        {
            foreach (Track tr in vegas.Project.Tracks)
            {
                foreach (TrackEvent ev in tr.Events)
                {
                    if (!ev.Selected || ev.Locked) continue;
                    if (ev.IsVideo() && !applyVideo) continue;
                    if (ev.IsAudio() && !applyAudio) continue;

                    double maxMs = clampHalf ? (ev.Length.ToMilliseconds() * 0.5) : ev.Length.ToMilliseconds();
                    ev.FadeIn.Length = Timecode.FromMilliseconds(Math.Max(0.0, Math.Min(inMs, maxMs)));
                    ev.FadeOut.Length = Timecode.FromMilliseconds(Math.Max(0.0, Math.Min(outMs, maxMs)));
                    count++;
                }
            }
        }

        if (count == 0)
            MessageBox.Show("Selecione pelo menos um evento desbloqueado na timeline.", "Fades Personalizados", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
