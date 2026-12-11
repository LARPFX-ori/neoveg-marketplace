// Gap Closer — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System;
using System.Collections.Generic;
using ScriptPortal.Vegas;

public class GapCloser : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegGapCloser");
        cmd.DisplayName = "Gap Closer";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        bool anySel = false;
        foreach (Track tr in vegas.Project.Tracks)
            foreach (TrackEvent ev in tr.Events)
                if (ev.Selected) { anySel = true; break; }

        int moved = 0;
        using (new UndoBlock("Gap Closer"))
        {
            foreach (Track tr in vegas.Project.Tracks)
            {
                var list = new List<TrackEvent>();
                foreach (TrackEvent ev in tr.Events)
                    if (!ev.Locked && (!anySel || ev.Selected)) list.Add(ev);
                if (list.Count < 2) continue;
                list.Sort((a, b) => a.Start.CompareTo(b.Start));
                Timecode cursor = list[0].End;
                for (int i = 1; i < list.Count; i++)
                {
                    var ev = list[i];
                    if (ev.Start > cursor)
                    {
                        ev.Start = cursor;
                        moved++;
                    }
                    if (ev.End > cursor) cursor = ev.End;
                }
            }
        }
        vegas.ShowMessage(string.Format("Gap Closer: {0} evento(s) aproximado(s) sem lacunas.", moved));
    }
}
