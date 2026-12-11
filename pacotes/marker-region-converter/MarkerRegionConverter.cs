// Marker & Region Converter — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System.Collections.Generic;
using ScriptPortal.Vegas;

public class MarkerRegionConverter : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var root = new CustomCommand(CommandCategory.Tools, "NeovegMarkerRegionConverter");
        root.DisplayName = "Marker & Region Converter";
        var m2r = new CustomCommand(CommandCategory.Tools, "NeovegMarkersToRegions") { DisplayName = "Marcadores → Regiões" };
        m2r.Invoked += (s, e) => MarkersToRegions();
        var r2m = new CustomCommand(CommandCategory.Tools, "NeovegRegionsToMarkers") { DisplayName = "Regiões → Marcadores" };
        r2m.Invoked += (s, e) => RegionsToMarkers();
        root.AddChild(m2r);
        root.AddChild(r2m);
        return new CustomCommand[] { root };
    }

    private void MarkersToRegions()
    {
        if (vegas == null || vegas.Project == null) return;
        var list = new List<Marker>();
        foreach (Marker m in vegas.Project.Markers) list.Add(m);
        list.Sort((a, b) => a.Position.CompareTo(b.Position));
        if (list.Count == 0) { vegas.ShowMessage("Marker & Region Converter: nenhum marcador encontrado."); return; }
        int created = 0;
        using (new UndoBlock("Marcadores para Regiões"))
        {
            for (int i = 0; i < list.Count; i++)
            {
                Timecode start = list[i].Position;
                Timecode end = (i + 1 < list.Count) ? list[i + 1].Position : vegas.Project.Length;
                if (end > start)
                {
                    vegas.Project.Regions.Add(new Region(start, end - start, list[i].Label));
                    created++;
                }
            }
        }
        vegas.ShowMessage(string.Format("Marker & Region Converter: {0} região(ões) criada(s).", created));
    }

    private void RegionsToMarkers()
    {
        if (vegas == null || vegas.Project == null) return;
        int created = 0;
        using (new UndoBlock("Regiões para Marcadores"))
        {
            foreach (Region r in vegas.Project.Regions)
            {
                vegas.Project.Markers.Add(new Marker(r.Position, r.Label));
                created++;
            }
        }
        vegas.ShowMessage(string.Format("Marker & Region Converter: {0} marcador(es) criado(s).", created));
    }
}
