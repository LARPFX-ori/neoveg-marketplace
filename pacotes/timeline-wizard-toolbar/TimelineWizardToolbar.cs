// Timeline Wizard Toolbar — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System.Collections.Generic;
using ScriptPortal.Vegas;

public class TimelineWizardToolbar : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var root = new CustomCommand(CommandCategory.Tools, "NeovegTimelineWizard");
        root.DisplayName = "Timeline Wizard Toolbar";
        var c1 = new CustomCommand(CommandCategory.Tools, "NeovegWizardCloseGaps") { DisplayName = "Fechar lacunas" };
        c1.Invoked += (s, e) => CloseGaps();
        var c2 = new CustomCommand(CommandCategory.Tools, "NeovegWizardBatchFades") { DisplayName = "Fades de 0,25s na seleção" };
        c2.Invoked += (s, e) => BatchFades();
        var c3 = new CustomCommand(CommandCategory.Tools, "NeovegWizardResetEnv") { DisplayName = "Limpar pontos de envelope" };
        c3.Invoked += (s, e) => ClearEnvelopes();
        var c4 = new CustomCommand(CommandCategory.Tools, "NeovegWizardSelectEnd") { DisplayName = "Selecionar até o fim" };
        c4.Invoked += (s, e) => SelectToEnd();
        root.AddChild(c1); root.AddChild(c2); root.AddChild(c3); root.AddChild(c4);
        return new CustomCommand[] { root };
    }

    private void CloseGaps()
    {
        int n = 0;
        using (new UndoBlock("Wizard: Fechar lacunas"))
        {
            foreach (Track tr in vegas.Project.Tracks)
            {
                var list = new List<TrackEvent>();
                foreach (TrackEvent ev in tr.Events) if (!ev.Locked) list.Add(ev);
                list.Sort((a, b) => a.Start.CompareTo(b.Start));
                for (int i = 1; i < list.Count; i++)
                    if (list[i].Start > list[i - 1].End) { list[i].Start = list[i - 1].End; n++; }
            }
        }
        vegas.ShowMessage(string.Format("Timeline Wizard: {0} lacuna(s) fechada(s).", n));
    }

    private void BatchFades()
    {
        Timecode d = Timecode.FromMilliseconds(250.0);
        int n = 0;
        using (new UndoBlock("Wizard: Fades em lote"))
        {
            foreach (Track tr in vegas.Project.Tracks)
                foreach (TrackEvent ev in tr.Events)
                    if (ev.Selected && !ev.Locked && ev.Length > d + d)
                    { ev.FadeIn.Length = d; ev.FadeOut.Length = d; n++; }
        }
        vegas.ShowMessage(string.Format("Timeline Wizard: fades aplicados a {0} evento(s).", n));
    }

    private void ClearEnvelopes()
    {
        int n = 0;
        using (new UndoBlock("Wizard: Limpar envelopes"))
        {
            foreach (Track tr in vegas.Project.Tracks)
                foreach (Envelope env in tr.Envelopes)
                    while (env.Points.Count > 0) { env.Points.RemoveAt(env.Points.Count - 1); n++; }
        }
        vegas.ShowMessage(string.Format("Timeline Wizard: {0} ponto(s) de envelope removido(s).", n));
    }

    private void SelectToEnd()
    {
        Timecode cur = vegas.Transport.CursorPosition;
        int n = 0;
        foreach (Track tr in vegas.Project.Tracks)
            foreach (TrackEvent ev in tr.Events)
            { ev.Selected = ev.Start >= cur; if (ev.Selected) n++; }
        vegas.ShowMessage(string.Format("Timeline Wizard: {0} evento(s) selecionado(s).", n));
    }
}
