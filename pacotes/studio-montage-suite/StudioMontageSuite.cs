// Studio Montage & Quad-Cam Suite — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System;
using System.Collections.Generic;
using ScriptPortal.Vegas;

public class StudioMontageSuite : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var root = new CustomCommand(CommandCategory.Tools, "NeovegStudioMontageSuite");
        root.DisplayName = "Studio Montage & Quad-Cam Suite";
        var c1 = new CustomCommand(CommandCategory.Tools, "NeovegMontageCrossfade") { DisplayName = "Montagem com crossfade (0,5s)" };
        c1.Invoked += (s, e) => BuildCrossfadeMontage();
        var c2 = new CustomCommand(CommandCategory.Tools, "NeovegQuadCamLayout") { DisplayName = "Layout Quad-Cam (2x2)" };
        c2.Invoked += (s, e) => BuildQuadCam();
        var c3 = new CustomCommand(CommandCategory.Tools, "NeovegLowerThirdCue") { DisplayName = "Inserir guia de Lower-Third no cursor" };
        c3.Invoked += (s, e) => InsertLowerThirdCue();
        root.AddChild(c1); root.AddChild(c2); root.AddChild(c3);
        return new CustomCommand[] { root };
    }

    private void BuildCrossfadeMontage()
    {
        if (vegas == null || vegas.Project == null) return;
        Timecode overlap = Timecode.FromMilliseconds(500.0);
        int touched = 0;
        using (new UndoBlock("Montagem com Crossfade"))
        {
            foreach (Track tr in vegas.Project.Tracks)
            {
                var evs = new List<TrackEvent>();
                foreach (TrackEvent ev in tr.Events) if (!ev.Locked) evs.Add(ev);
                evs.Sort((a, b) => a.Start.CompareTo(b.Start));
                if (evs.Count < 2) continue;
                Timecode cur = evs[0].End;
                for (int i = 1; i < evs.Count; i++)
                {
                    Timecode nextStart = cur > overlap ? (cur - overlap) : new Timecode();
                    evs[i].Start = nextStart;
                    cur = evs[i].End;
                    touched++;
                }
            }
        }
        vegas.ShowMessage(string.Format("Studio Montage: {0} transição(ões) de 0,5s criada(s).", touched));
    }

    private void BuildQuadCam()
    {
        if (vegas == null || vegas.Project == null) return;
        var vtracks = new List<VideoTrack>();
        foreach (Track tr in vegas.Project.Tracks)
            if (tr is VideoTrack vt && vt.Events.Count > 0) vtracks.Add(vt);
        int pw = Math.Max(1, vegas.Project.Video.Width);
        int ph = Math.Max(1, vegas.Project.Video.Height);
        int n = Math.Min(4, vtracks.Count);
        using (new UndoBlock("Quad-Cam 2x2"))
        {
            for (int i = 0; i < n; i++)
            {
                float ox = (i % 2 == 0) ? -pw * 0.5f : pw * 0.5f;
                float oy = (i / 2 == 0) ? -ph * 0.5f : ph * 0.5f;
                foreach (TrackEvent ev in vtracks[i].Events)
                    if (ev is VideoEvent ve && !ve.Locked && ve.VideoMotion.Keyframes.Count > 0)
                    {
                        var kf = ve.VideoMotion.Keyframes[0];
                        kf.ScaleBy(new VideoMotionVertex(2f, 2f));
                        kf.MoveBy(new VideoMotionVertex(-ox, -oy));
                    }
            }
        }
        vegas.ShowMessage(string.Format("Quad-Cam 2x2 aplicado a {0} faixa(s) de vídeo.", n));
    }

    private void InsertLowerThirdCue()
    {
        if (vegas == null || vegas.Project == null) return;
        using (new UndoBlock("Lower-Third Cue"))
        {
            vegas.Project.Regions.Add(new Region(vegas.Transport.CursorPosition, Timecode.FromSeconds(5.0), "LOWER THIRD — Nome | Cargo"));
        }
        vegas.ShowMessage("Studio Montage: região de Lower-Third (5s) adicionada no cursor.");
    }
}
