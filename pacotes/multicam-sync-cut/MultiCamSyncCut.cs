// MultiCam Sync & Cut — Extensão oficial do Neoveg.
// Licença: Apache-2.0. Obra original em sala limpa.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class MultiCamSyncCut : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegMultiCamSyncCut");
        cmd.DisplayName = "MultiCam Sync & Cut";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        var vtracks = new List<VideoTrack>();
        foreach (Track tr in vegas.Project.Tracks)
            if (tr is VideoTrack vt && vt.Events.Count > 0) vtracks.Add(vt);
        if (vtracks.Count < 2)
        {
            vegas.ShowMessage("MultiCam Sync & Cut: adicione pelo menos 2 faixas de vídeo com eventos.");
            return;
        }

        double intervalSec = 4.0;
        bool useMarkers = vegas.Project.Markers.Count > 0;
        using (var form = new Form())
        {
            form.Text = "MultiCam Sync & Cut";
            form.ClientSize = new Size(340, 165);
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.StartPosition = FormStartPosition.CenterScreen;
            var chk = new CheckBox { Text = "Cortar nos marcadores existentes (M)", Checked = useMarkers, Left = 16, Top = 18, Width = 300 };
            var lbl = new Label { Text = "Ou intervalo automático (s):", Left = 16, Top = 54, Width = 190 };
            var num = new NumericUpDown { Minimum = 1, Maximum = 120, Value = 4, Left = 215, Top = 51, Width = 100 };
            var ok = new Button { Text = "Aplicar cortes", DialogResult = DialogResult.OK, Left = 120, Top = 110, Width = 105, Height = 30 };
            var cancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Left = 232, Top = 110, Width = 86, Height = 30 };
            form.Controls.AddRange(new Control[] { chk, lbl, num, ok, cancel });
            form.AcceptButton = ok;
            form.CancelButton = cancel;
            if (form.ShowDialog() != DialogResult.OK) return;
            useMarkers = chk.Checked;
            intervalSec = (double)num.Value;
        }

        var cutPoints = new List<Timecode>();
        if (useMarkers && vegas.Project.Markers.Count > 0)
        {
            foreach (Marker m in vegas.Project.Markers) cutPoints.Add(m.Position);
            cutPoints.Sort();
        }
        else
        {
            double lenMs = vegas.Project.Length.ToMilliseconds();
            for (double t = intervalSec * 1000.0; t < lenMs - 200.0; t += intervalSec * 1000.0)
                cutPoints.Add(Timecode.FromMilliseconds(t));
        }

        int splits = 0;
        using (new UndoBlock("MultiCam Sync & Cut"))
        {
            foreach (var vt in vtracks)
            {
                foreach (var pt in cutPoints)
                {
                    var snapshot = new List<TrackEvent>();
                    foreach (TrackEvent ev in vt.Events) snapshot.Add(ev);
                    foreach (var ev in snapshot)
                    {
                        if (!ev.Locked && pt > ev.Start && pt < ev.End)
                        {
                            ev.Split(pt - ev.Start);
                            splits++;
                        }
                    }
                }
            }
            // Alterna Mute entre ângulos em cada segmento
            var bounds = new List<Timecode> { new Timecode() };
            bounds.AddRange(cutPoints);
            bounds.Add(vegas.Project.Length);
            for (int seg = 0; seg < bounds.Count - 1; seg++)
            {
                int activeTrack = seg % vtracks.Count;
                Timecode mid = Timecode.FromMilliseconds((bounds[seg].ToMilliseconds() + bounds[seg + 1].ToMilliseconds()) * 0.5);
                for (int ti = 0; ti < vtracks.Count; ti++)
                {
                    foreach (TrackEvent ev in vtracks[ti].Events)
                        if (mid >= ev.Start && mid <= ev.End) ev.Mute = (ti != activeTrack);
                }
            }
        }
        vegas.ShowMessage(string.Format("MultiCam Sync & Cut: {0} corte(s) alternado(s) entre {1} câmera(s).", splits, vtracks.Count));
    }
}
