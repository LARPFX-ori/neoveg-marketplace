// Kit de Utilitários de Timeline — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.
// Inspiração conceitual: Bluff Extensions / VegasBluff (AlienArc, licença MIT).

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class TimelineUtilityToolkit : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cSort = new CustomCommand(CommandCategory.Tools, "NeovegUtilSortByTimestamp");
        cSort.DisplayName = "Utilitários: Ordenar eventos por data da mídia";
        cSort.Invoked += (s, e) => SortByTimestamp();

        var cSameMedia = new CustomCommand(CommandCategory.Tools, "NeovegUtilSelectSameMedia");
        cSameMedia.DisplayName = "Utilitários: Selecionar eventos da mesma mídia";
        cSameMedia.Invoked += (s, e) => SelectSameMedia();

        var cAlignMarker = new CustomCommand(CommandCategory.Tools, "NeovegUtilAlignToNearestMarker");
        cAlignMarker.DisplayName = "Utilitários: Alinhar seleção ao marcador mais próximo";
        cAlignMarker.Invoked += (s, e) => AlignToNearestMarker();

        var cAudit = new CustomCommand(CommandCategory.Tools, "NeovegUtilTimelineAudit");
        cAudit.DisplayName = "Utilitários: Resumo de auditoria da timeline";
        cAudit.Invoked += (s, e) => ShowTimelineAudit();

        return new CustomCommand[] { cSort, cSameMedia, cAlignMarker, cAudit };
    }

    private void SortByTimestamp()
    {
        if (vegas == null || vegas.Project == null) return;
        int moved = 0;

        using (new UndoBlock("Ordenar eventos por data da mídia"))
        {
            foreach (Track tr in vegas.Project.Tracks)
            {
                var sel = new List<TrackEvent>();
                foreach (TrackEvent ev in tr.Events)
                    if (ev.Selected && !ev.Locked) sel.Add(ev);
                if (sel.Count < 2) continue;

                Timecode anchor = sel[0].Start;
                foreach (TrackEvent ev in sel)
                    if (ev.Start < anchor) anchor = ev.Start;

                sel.Sort((a, b) =>
                {
                    DateTime ta = GetMediaTimestampUtc(a);
                    DateTime tb = GetMediaTimestampUtc(b);
                    int cmp = ta.CompareTo(tb);
                    if (cmp != 0) return cmp;
                    return string.Compare(a.Name ?? "", b.Name ?? "", StringComparison.OrdinalIgnoreCase);
                });

                Timecode cursor = anchor;
                foreach (TrackEvent ev in sel)
                {
                    ev.Start = cursor;
                    cursor = cursor + ev.Length;
                    moved++;
                }
            }
        }

        MessageBox.Show(
            moved > 0
                ? string.Format("{0} evento(s) ordenado(s) pela data de criação/modificação da mídia.", moved)
                : "Selecione 2 ou mais eventos desbloqueados na mesma trilha.",
            "Utilitários de Timeline",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private void SelectSameMedia()
    {
        if (vegas == null || vegas.Project == null) return;
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (Track tr in vegas.Project.Tracks)
        {
            foreach (TrackEvent ev in tr.Events)
            {
                if (ev.Selected && ev.ActiveTake != null && !string.IsNullOrEmpty(ev.ActiveTake.MediaPath))
                    paths.Add(ev.ActiveTake.MediaPath);
            }
        }
        if (paths.Count == 0)
        {
            MessageBox.Show("Selecione ao menos um evento com mídia vinculada.", "Utilitários de Timeline", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        int total = 0;
        foreach (Track tr in vegas.Project.Tracks)
        {
            foreach (TrackEvent ev in tr.Events)
            {
                if (ev.ActiveTake != null && paths.Contains(ev.ActiveTake.MediaPath))
                {
                    ev.Selected = true;
                    total++;
                }
            }
        }
        MessageBox.Show(string.Format("{0} evento(s) selecionado(s) com a mesma mídia.", total), "Utilitários de Timeline", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void AlignToNearestMarker()
    {
        if (vegas == null || vegas.Project == null || vegas.Project.Markers.Count == 0)
        {
            MessageBox.Show("Adicione pelo menos um marcador na timeline antes de alinhar.", "Utilitários de Timeline", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        int aligned = 0;
        using (new UndoBlock("Alinhar seleção ao marcador mais próximo"))
        {
            foreach (Track tr in vegas.Project.Tracks)
            {
                foreach (TrackEvent ev in tr.Events)
                {
                    if (!ev.Selected || ev.Locked) continue;
                    double evMs = ev.Start.ToMilliseconds();
                    Marker best = null;
                    double bestDist = double.MaxValue;
                    foreach (Marker m in vegas.Project.Markers)
                    {
                        double d = Math.Abs(m.Position.ToMilliseconds() - evMs);
                        if (d < bestDist) { bestDist = d; best = m; }
                    }
                    if (best != null)
                    {
                        ev.Start = best.Position;
                        aligned++;
                    }
                }
            }
        }
        MessageBox.Show(string.Format("{0} evento(s) alinhado(s) ao marcador mais próximo.", aligned), "Utilitários de Timeline", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void ShowTimelineAudit()
    {
        if (vegas == null || vegas.Project == null) return;
        int vTracks = 0, aTracks = 0, totalEvents = 0, selectedEvents = 0, mutedEvents = 0, lockedEvents = 0;
        double maxEndMs = 0.0;

        foreach (Track tr in vegas.Project.Tracks)
        {
            if (tr is VideoTrack) vTracks++;
            else if (tr is AudioTrack) aTracks++;
            foreach (TrackEvent ev in tr.Events)
            {
                totalEvents++;
                if (ev.Selected) selectedEvents++;
                if (ev.Mute) mutedEvents++;
                if (ev.Locked) lockedEvents++;
                double endMs = ev.End.ToMilliseconds();
                if (endMs > maxEndMs) maxEndMs = endMs;
            }
        }

        var sb = new StringBuilder();
        sb.AppendLine(string.Format("Trilhas: {0} vídeo, {1} áudio", vTracks, aTracks));
        sb.AppendLine(string.Format("Eventos: {0} total ({1} selecionados, {2} mudos, {3} travados)", totalEvents, selectedEvents, mutedEvents, lockedEvents));
        sb.AppendLine(string.Format("Marcadores: {0} | Regiões: {1}", vegas.Project.Markers.Count, vegas.Project.Regions.Count));
        sb.AppendLine(string.Format("Duração total da timeline: {0}", Timecode.FromMilliseconds(maxEndMs).ToString()));
        MessageBox.Show(sb.ToString(), "Auditoria da Timeline — Neoveg", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private static DateTime GetMediaTimestampUtc(TrackEvent ev)
    {
        string path = ev.ActiveTake != null ? ev.ActiveTake.MediaPath : "";
        if (!string.IsNullOrEmpty(path) && File.Exists(path))
        {
            try
            {
                DateTime created = File.GetCreationTimeUtc(path);
                DateTime written = File.GetLastWriteTimeUtc(path);
                return written < created ? written : created;
            }
            catch { }
        }
        return DateTime.MaxValue;
    }
}
