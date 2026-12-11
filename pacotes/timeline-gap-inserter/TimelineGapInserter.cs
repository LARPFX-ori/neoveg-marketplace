// Timeline Gap Inserter — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System.Drawing;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class TimelineGapInserter : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegTimelineGapInserter");
        cmd.DisplayName = "Timeline Gap Inserter";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        double seconds = 2.0;
        using (var form = new Form())
        {
            form.Text = "Timeline Gap Inserter";
            form.ClientSize = new Size(320, 130);
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.StartPosition = FormStartPosition.CenterScreen;
            var lbl = new Label { Text = "Espaço a inserir no cursor (s):", Left = 14, Top = 22, Width = 185 };
            var num = new NumericUpDown { Minimum = 1, Maximum = 3600, DecimalPlaces = 2, Increment = 0.5m, Value = 2.0m, Left = 205, Top = 18, Width = 96 };
            var ok = new Button { Text = "Inserir", DialogResult = DialogResult.OK, Left = 122, Top = 74, Width = 86, Height = 30 };
            var cancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Left = 215, Top = 74, Width = 86, Height = 30 };
            form.Controls.AddRange(new Control[] { lbl, num, ok, cancel });
            form.AcceptButton = ok;
            form.CancelButton = cancel;
            if (form.ShowDialog() != DialogResult.OK) return;
            seconds = (double)num.Value;
        }

        Timecode cur = vegas.Transport.CursorPosition;
        Timecode delta = Timecode.FromSeconds(seconds);
        int shifted = 0;
        using (new UndoBlock("Timeline Gap Inserter"))
        {
            foreach (Track tr in vegas.Project.Tracks)
            {
                foreach (TrackEvent ev in tr.Events)
                {
                    if (!ev.Locked && ev.Start >= cur)
                    {
                        ev.Start = ev.Start + delta;
                        shifted++;
                    }
                }
                foreach (Envelope env in tr.Envelopes)
                {
                    for (int i = env.Points.Count - 1; i >= 0; i--)
                    {
                        if (env.Points[i].X >= cur) env.Points[i].X = env.Points[i].X + delta;
                    }
                }
            }
            foreach (Marker m in vegas.Project.Markers)
                if (m.Position >= cur) m.Position = m.Position + delta;
            foreach (Region r in vegas.Project.Regions)
                if (r.Position >= cur) r.Position = r.Position + delta;
        }
        vegas.ShowMessage(string.Format("Timeline Gap Inserter: espaço de {0:0.##}s inserido ({1} evento(s) deslocado(s)).", seconds, shifted));
    }
}
