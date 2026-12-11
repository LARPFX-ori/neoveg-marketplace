// Track Cleaner — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System.Collections.Generic;
using ScriptPortal.Vegas;

public class TrackCleaner : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegTrackCleaner");
        cmd.DisplayName = "Track Cleaner";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        var empty = new List<Track>();
        foreach (Track tr in vegas.Project.Tracks)
        {
            bool hasEnvPoints = false;
            foreach (Envelope env in tr.Envelopes)
                if (env.Points.Count > 0) { hasEnvPoints = true; break; }
            if (tr.Events.Count == 0 && !hasEnvPoints) empty.Add(tr);
        }
        if (empty.Count == 0)
        {
            vegas.ShowMessage("Track Cleaner: nenhuma faixa vazia encontrada.");
            return;
        }
        using (new UndoBlock("Track Cleaner"))
        {
            foreach (var tr in empty) vegas.Project.Tracks.Remove(tr);
        }
        vegas.ShowMessage(string.Format("Track Cleaner: {0} faixa(s) vazia(s) removida(s).", empty.Count));
    }
}
