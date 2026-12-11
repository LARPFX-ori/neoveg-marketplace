// Broadcast Workflow Automator — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System;
using ScriptPortal.Vegas;

public class BroadcastWorkflowAutomator : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegBroadcastAutomator");
        cmd.DisplayName = "Broadcast Workflow Automator";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        int quantized = 0, faded = 0, audioTracks = 0;
        Timecode fadeDur = Timecode.FromMilliseconds(500.0);
        using (new UndoBlock("Broadcast Workflow Automator"))
        {
            foreach (Track tr in vegas.Project.Tracks)
            {
                TrackEvent first = null, last = null;
                foreach (TrackEvent ev in tr.Events)
                {
                    if (!ev.Locked)
                    {
                        double fps = ev.Start.FrameRate > 0 ? ev.Start.FrameRate : 30.0;
                        Timecode qs = Timecode.FromFrames((long)Math.Max(0, Math.Round(ev.Start.ToMilliseconds() * fps / 1000.0)));
                        if (ev.Start != qs) { ev.Start = qs; quantized++; }
                    }
                    if (first == null || ev.Start < first.Start) first = ev;
                    if (last == null || ev.End > last.End) last = ev;
                }
                if (first != null && !first.Locked && first.Length > fadeDur) { first.FadeIn.Length = fadeDur; faded++; }
                if (last != null && !last.Locked && last.Length > fadeDur) { last.FadeOut.Length = fadeDur; faded++; }
                if (tr.IsAudio())
                {
                    Envelope env = tr.Envelopes.FindByType(EnvelopeType.Volume);
                    if (env == null) { env = new Envelope(EnvelopeType.Volume); tr.Envelopes.Add(env); }
                    env.Points.Add(new EnvelopePoint(new Timecode(), Math.Pow(10.0, -3.0 / 20.0)));
                    audioTracks++;
                }
            }
        }
        vegas.ShowMessage(string.Format(
            "Broadcast Automator: {0} evento(s) quantizado(s), {1} fade(s) de 0,5s e {2} faixa(s) de áudio nivelada(s).",
            quantized, faded, audioTracks));
    }
}
