// Roundtrip Exchange Sanitizer — Extensão oficial do Neoveg.
// Licença: Apache-2.0. Obra original em sala limpa.

using System;
using System.Collections.Generic;
using ScriptPortal.Vegas;

public class RoundtripExchangeSanitizer : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegRoundtripSanitizer");
        cmd.DisplayName = "Roundtrip Exchange Sanitizer";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        int quantized = 0, removedTracks = 0, offlineMedia = 0;
        using (new UndoBlock("Roundtrip Exchange Sanitizer"))
        {
            var empty = new List<Track>();
            foreach (Track tr in vegas.Project.Tracks)
            {
                if (tr.Events.Count == 0) { empty.Add(tr); continue; }
                foreach (TrackEvent ev in tr.Events)
                {
                    if (ev.Locked) continue;
                    double fps = ev.Start.FrameRate > 0 ? ev.Start.FrameRate : 30.0;
                    Timecode qs = Timecode.FromFrames((long)Math.Max(0, Math.Round(ev.Start.ToMilliseconds() * fps / 1000.0)));
                    Timecode qe = Timecode.FromFrames((long)Math.Max(1, Math.Round(ev.End.ToMilliseconds() * fps / 1000.0)));
                    if (qe <= qs) qe = qs + Timecode.FromFrames(1);
                    if (ev.Start != qs || ev.Length != qe - qs)
                    {
                        ev.Start = qs;
                        ev.Length = qe - qs;
                        quantized++;
                    }
                    if (string.IsNullOrWhiteSpace(ev.Name)) ev.Name = "Clipe_" + (ev.Index + 1);
                }
            }
            foreach (var tr in empty) { vegas.Project.Tracks.Remove(tr); removedTracks++; }
        }
        foreach (Media m in vegas.Project.MediaPool)
            if (!m.IsGenerated() && m.IsOffline()) offlineMedia++;
        vegas.ShowMessage(string.Format(
            "Roundtrip Sanitizer: {0} evento(s) quantizado(s), {1} faixa(s) vazia(s) removida(s), {2} mídia(s) offline.",
            quantized, removedTracks, offlineMedia));
    }
}
