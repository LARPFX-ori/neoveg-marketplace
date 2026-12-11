// Rightward Selector — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using ScriptPortal.Vegas;

public class RightwardSelector : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegRightwardSelector");
        cmd.DisplayName = "Rightward Selector";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        Timecode cur = vegas.Transport.CursorPosition;
        int selected = 0;
        int markersRight = 0;
        int regionsRight = 0;
        using (new UndoBlock("Rightward Selector"))
        {
            foreach (Track tr in vegas.Project.Tracks)
            {
                foreach (TrackEvent ev in tr.Events)
                {
                    bool right = ev.Start >= cur || ev.End > cur;
                    ev.Selected = right;
                    if (right) selected++;
                }
            }
        }
        foreach (Marker m in vegas.Project.Markers) if (m.Position >= cur) markersRight++;
        foreach (Region r in vegas.Project.Regions) if (r.Position >= cur) regionsRight++;
        vegas.ShowMessage(string.Format(
            "Rightward Selector: {0} evento(s) selecionado(s) ({1} marcador(es) e {2} região(ões) à direita).",
            selected, markersRight, regionsRight));
    }
}
