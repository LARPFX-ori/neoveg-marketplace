// Encurtar ou Estender Eventos — Script oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.
// Inspiração conceitual: Shorten / Extend Media (RatinFX).

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class EntryPoint
{
    public void FromVegas(Vegas vegas)
    {
        if (vegas == null || vegas.Project == null) return;

        double deltaVal = -5.0;
        bool useFrames = true;
        bool adjustStart = false;
        bool rippleTrack = false;

        using (var form = new Form())
        {
            form.Text = "Encurtar ou Estender Eventos — Neoveg";
            form.ClientSize = new Size(385, 255);
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.StartPosition = FormStartPosition.CenterScreen;
            form.MaximizeBox = false;

            var lDelta = new Label { Text = "Variação (- encurta, + estende):", Left = 14, Top = 16, Width = 205 };
            var nDelta = new NumericUpDown { Left = 228, Top = 13, Width = 135, Minimum = -10000, Maximum = 10000, DecimalPlaces = 2, Value = (decimal)deltaVal };

            var lUnit = new Label { Text = "Unidade:", Left = 14, Top = 52, Width = 140 };
            var cmbUnit = new ComboBox { Left = 165, Top = 49, Width = 198, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbUnit.Items.AddRange(new object[] { "Quadros (frames)", "Segundos (s)" });
            cmbUnit.SelectedIndex = 0;

            var lEdge = new Label { Text = "Borda alterada:", Left = 14, Top = 88, Width = 140 };
            var cmbEdge = new ComboBox { Left = 165, Top = 85, Width = 198, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbEdge.Items.AddRange(new object[] { "Borda final (comprimento)", "Borda inicial (desloca início)" });
            cmbEdge.SelectedIndex = 0;

            var chkRipple = new CheckBox { Text = "Reagrupar eventos consecutivos da trilha (fechar lacunas)", Left = 14, Top = 128, Width = 355 };
            var lblHint = new Label { Text = "A duração mínima garantida é de 1 quadro por evento.", Left = 14, Top = 160, Width = 355 };

            var ok = new Button { Text = "Aplicar", DialogResult = DialogResult.OK, Left = 178, Top = 205, Width = 96, Height = 30 };
            var cancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Left = 280, Top = 205, Width = 84, Height = 30 };

            form.Controls.AddRange(new Control[] { lDelta, nDelta, lUnit, cmbUnit, lEdge, cmbEdge, chkRipple, lblHint, ok, cancel });
            form.AcceptButton = ok;
            form.CancelButton = cancel;
            if (form.ShowDialog() != DialogResult.OK) return;

            deltaVal = (double)nDelta.Value;
            useFrames = cmbUnit.SelectedIndex == 0;
            adjustStart = cmbEdge.SelectedIndex == 1;
            rippleTrack = chkRipple.Checked;
        }

        double fps = vegas.Project.Video.FrameRate > 0.0 ? vegas.Project.Video.FrameRate : 30.0;
        double frameMs = 1000.0 / fps;
        double deltaMs = useFrames ? (deltaVal * frameMs) : (deltaVal * 1000.0);
        int modified = 0;

        using (new UndoBlock("Encurtar ou Estender Eventos"))
        {
            foreach (Track tr in vegas.Project.Tracks)
            {
                var touched = new List<TrackEvent>();
                foreach (TrackEvent ev in tr.Events)
                {
                    if (!ev.Selected || ev.Locked) continue;
                    double curLen = ev.Length.ToMilliseconds();
                    double newLen = Math.Max(frameMs, curLen + deltaMs);
                    if (adjustStart)
                    {
                        double endMs = ev.End.ToMilliseconds();
                        double newStart = Math.Max(0.0, endMs - newLen);
                        ev.Start = Timecode.FromMilliseconds(newStart);
                        ev.Length = Timecode.FromMilliseconds(Math.Max(frameMs, endMs - newStart));
                    }
                    else
                    {
                        ev.Length = Timecode.FromMilliseconds(newLen);
                    }
                    touched.Add(ev);
                    modified++;
                }

                if (rippleTrack && touched.Count > 1)
                {
                    touched.Sort((a, b) => a.Start.CompareTo(b.Start));
                    Timecode cursor = touched[0].End;
                    for (int i = 1; i < touched.Count; i++)
                    {
                        touched[i].Start = cursor;
                        cursor = touched[i].End;
                    }
                }
            }
        }

        if (modified == 0)
            MessageBox.Show("Selecione pelo menos um evento desbloqueado na timeline.", "Encurtar/Estender", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
