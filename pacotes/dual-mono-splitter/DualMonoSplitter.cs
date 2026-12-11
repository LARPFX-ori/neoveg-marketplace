// Dual-Mono Channel Splitter — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System.Collections.Generic;
using ScriptPortal.Vegas;

public class DualMonoSplitter : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegDualMonoSplitter");
        cmd.DisplayName = "Dual-Mono Channel Splitter";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        bool onlySel = false;
        foreach (Track tr in vegas.Project.Tracks)
            if (tr.IsAudio())
                foreach (TrackEvent ev in tr.Events)
                    if (ev.Selected) { onlySel = true; break; }

        var byTrack = new List<KeyValuePair<AudioTrack, List<AudioEvent>>>();
        foreach (Track tr in vegas.Project.Tracks)
        {
            if (!(tr is AudioTrack at)) continue;
            var list = new List<AudioEvent>();
            foreach (TrackEvent ev in at.Events)
                if (ev is AudioEvent ae && (!onlySel || ae.Selected) && ae.Takes.Count > 0) list.Add(ae);
            if (list.Count > 0) byTrack.Add(new KeyValuePair<AudioTrack, List<AudioEvent>>(at, list));
        }
        if (byTrack.Count == 0) { vegas.ShowMessage("Dual-Mono Splitter: nenhum evento de áudio encontrado."); return; }

        int count = 0;
        using (new UndoBlock("Dual-Mono Channel Splitter"))
        {
            foreach (var pair in byTrack)
            {
                var left = pair.Key;
                var right = new AudioTrack { Name = (string.IsNullOrWhiteSpace(left.Name) ? "Áudio" : left.Name.Trim()) + " (Dir)" };
                vegas.Project.Tracks.Insert(vegas.Project.Tracks.IndexOf(left) + 1, right);
                foreach (var le in pair.Value)
                {
                    le.Channels = ChannelRemapping.DisableRight;
                    var re = (AudioEvent)le.Copy(right, le.Start);
                    re.Channels = ChannelRemapping.DisableLeft;
                    re.Selected = le.Selected;
                    if (le.IsGrouped) le.Group.Add(re);
                    else
                    {
                        var g = new TrackEventGroup(vegas.Project);
                        vegas.Project.TrackEventGroups.Add(g);
                        g.Add(le); g.Add(re);
                    }
                    count++;
                }
            }
        }
        vegas.ShowMessage(string.Format("Dual-Mono Splitter: {0} evento(s) dividido(s) em L/R mono.", count));
    }
}
