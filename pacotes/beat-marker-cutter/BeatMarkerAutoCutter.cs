// Beat & Marker Auto-Cutter — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class BeatMarkerAutoCutter : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegBeatMarkerCutter");
        cmd.DisplayName = "Beat & Marker Auto-Cutter";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        bool useMarkers = vegas.Project.Markers.Count > 0;
        double bpm = 120.0;
        int beatsPerCut = 4;
        using (var form = new Form())
        {
            form.Text = "Beat & Marker Auto-Cutter";
            form.ClientSize = new Size(340, 190);
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.StartPosition = FormStartPosition.CenterScreen;
            var chk = new CheckBox { Text = "Cortar nos marcadores (M) existentes", Checked = useMarkers, Left = 14, Top = 16, Width = 300 };
            var l1 = new Label { Text = "Ou grade BPM:", Left = 14, Top = 52, Width = 150 };
            var n1 = new NumericUpDown { Minimum = 40, Maximum = 240, Value = 120, Left = 180, Top = 48, Width = 120 };
            var l2 = new Label { Text = "Batidas por corte:", Left = 14, Top = 88, Width = 150 };
            var n2 = new NumericUpDown { Minimum = 1, Maximum = 32, Value = 4, Left = 180, Top = 84, Width = 120 };
            var ok = new Button { Text = "Fatiar", DialogResult = DialogResult.OK, Left = 144, Top = 138, Width = 86, Height = 30 };
            var cancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Left = 236, Top = 138, Width = 86, Height = 30 };
            form.Controls.AddRange(new Control[] { chk, l1, n1, l2, n2, ok, cancel });
            form.AcceptButton = ok; form.CancelButton = cancel;
            if (form.ShowDialog() != DialogResult.OK) return;
            useMarkers = chk.Checked;
            bpm = (double)n1.Value;
            beatsPerCut = (int)n2.Value;
        }
        var cuts = new List<Timecode>();
        if (useMarkers && vegas.Project.Markers.Count > 0)
        {
            foreach (Marker m in vegas.Project.Markers) cuts.Add(m.Position);
            cuts.Sort();
        }
        else
        {
            double stepMs = (60000.0 / bpm) * beatsPerCut;
            double endMs = vegas.Project.Length.ToMilliseconds();
            for (double t = stepMs; t < endMs - 50.0; t += stepMs) cuts.Add(Timecode.FromMilliseconds(t));
        }

        int splits = 0;
        using (new UndoBlock("Beat & Marker Auto-Cutter"))
        {
            foreach (Track tr in vegas.Project.Tracks)
            {
                foreach (var pt in cuts)
                {
                    var snap = new List<TrackEvent>();
                    foreach (TrackEvent ev in tr.Events) snap.Add(ev);
                    foreach (var ev in snap)
                    {
                        if (!ev.Locked && ev.Selected && pt > ev.Start && pt < ev.End)
                        {
                            ev.Split(pt - ev.Start);
                            splits++;
                        }
                    }
                }
            }
        }
        vegas.ShowMessage(string.Format("Beat & Marker Auto-Cutter: {0} corte(s) aplicado(s) nos eventos selecionados.", splits));
    }
}
