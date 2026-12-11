// Frame Boundary Snapper — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System;
using ScriptPortal.Vegas;

public class FrameBoundarySnapper : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegFrameBoundarySnapper");
        cmd.DisplayName = "Frame Boundary Snapper";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        int fixedCount = 0;
        using (new UndoBlock("Frame Boundary Snapper"))
        {
            foreach (Track tr in vegas.Project.Tracks)
            {
                foreach (TrackEvent ev in tr.Events)
                {
                    if (ev.Locked) continue;
                    Timecode qStart = Quantize(ev.Start);
                    Timecode qEnd = Quantize(ev.End);
                    if (qEnd <= qStart) qEnd = qStart + Timecode.FromFrames(1);
                    Timecode qLen = qEnd - qStart;
                    if (ev.Start != qStart || ev.Length != qLen)
                    {
                        ev.Start = qStart;
                        ev.Length = qLen;
                        fixedCount++;
                    }
                }
            }
            foreach (Marker m in vegas.Project.Markers)
            {
                Timecode q = Quantize(m.Position);
                if (m.Position != q) { m.Position = q; fixedCount++; }
            }
            foreach (Region r in vegas.Project.Regions)
            {
                Timecode q = Quantize(r.Position);
                Timecode qEnd = Quantize(r.End);
                if (qEnd <= q) qEnd = q + Timecode.FromFrames(1);
                if (r.Position != q || r.Length != qEnd - q)
                {
                    r.Position = q;
                    r.Length = qEnd - q;
                    fixedCount++;
                }
            }
        }
        vegas.ShowMessage(string.Format("Frame Boundary Snapper: {0} item(ns) alinhado(s) à grade de quadros.", fixedCount));
    }

    private static Timecode Quantize(Timecode t)
    {
        double fps = t.FrameRate > 0.0 ? t.FrameRate : 30.0;
        long frames = (long)Math.Max(0, Math.Round(t.ToMilliseconds() * fps / 1000.0));
        return Timecode.FromFrames(frames);
    }
}
