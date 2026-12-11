// Dynamic Word Captions — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System;
using System.Collections.Generic;
using ScriptPortal.Vegas;

public class DynamicWordCaptions : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegDynamicWordCaptions");
        cmd.DisplayName = "Dynamic Word Captions";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        var sourceRegions = new List<Region>();
        foreach (Region r in vegas.Project.Regions)
            if (!string.IsNullOrWhiteSpace(r.Label) && r.Length.ToMilliseconds() > 50.0)
                sourceRegions.Add(r);
        if (sourceRegions.Count == 0)
        {
            vegas.ShowMessage("Dynamic Word Captions: importe ou crie regiões com texto de legenda primeiro.");
            return;
        }
        int created = 0;
        using (new UndoBlock("Dynamic Word Captions"))
        {
            foreach (var r in sourceRegions)
            {
                var words = r.Label.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length == 0) continue;
                int totalChars = 0;
                foreach (var w in words) totalChars += Math.Max(1, w.Length);
                double startMs = r.Position.ToMilliseconds();
                double totalMs = r.Length.ToMilliseconds();
                double cur = startMs;
                foreach (var w in words)
                {
                    double share = totalMs * Math.Max(1, w.Length) / totalChars;
                    vegas.Project.Markers.Add(new Marker(Timecode.FromMilliseconds(cur), w.ToUpperInvariant()));
                    cur += share;
                    created++;
                }
            }
        }
        vegas.ShowMessage(string.Format("Dynamic Word Captions: {0} marcador(es) palavra a palavra criado(s).", created));
    }
}
