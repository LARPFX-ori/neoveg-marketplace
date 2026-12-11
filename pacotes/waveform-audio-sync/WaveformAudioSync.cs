// Waveform Audio Sync — Extensão oficial do Neoveg.
// Licença: Apache-2.0. Obra original em sala limpa.

using System;
using System.Collections.Generic;
using System.IO;
using ScriptPortal.Vegas;

public class WaveformAudioSync : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegWaveformAudioSync");
        cmd.DisplayName = "Waveform Audio Sync";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        var selected = new List<AudioEvent>();
        foreach (Track tr in vegas.Project.Tracks)
            if (tr is AudioTrack)
                foreach (TrackEvent ev in tr.Events)
                    if (ev is AudioEvent ae && ae.Selected && !ae.Locked) selected.Add(ae);
        if (selected.Count < 2)
        {
            vegas.ShowMessage("Waveform Audio Sync: selecione ao menos 2 eventos de áudio WAV (guia + gravador externo).");
            return;
        }
        var refEv = selected[0];
        var refEnv = ReadWavEnvelope(refEv.ActiveTake != null ? refEv.ActiveTake.MediaPath : "");
        if (refEnv == null)
        {
            vegas.ShowMessage("Waveform Audio Sync: o evento de referência precisa ser um arquivo WAV PCM 16-bit.");
            return;
        }
        int aligned = 0;
        var movedGroups = new HashSet<TrackEventGroup>();
        using (new UndoBlock("Waveform Audio Sync"))
        {
            for (int i = 1; i < selected.Count; i++)
            {
                var ev = selected[i];
                if (ev.IsGrouped && movedGroups.Contains(ev.Group)) continue;
                var env = ReadWavEnvelope(ev.ActiveTake != null ? ev.ActiveTake.MediaPath : "");
                if (env == null) continue;
                int lagBins = BestLag(refEnv, env, 1500); // até +/- 15s (10 ms/bin)
                double targetMs = Math.Max(0.0, refEv.Start.ToMilliseconds() + lagBins * 10.0);
                double deltaMs = targetMs - ev.Start.ToMilliseconds();
                if (ev.IsGrouped)
                {
                    movedGroups.Add(ev.Group);
                    foreach (TrackEvent member in ev.Group)
                        if (!member.Locked)
                            member.Start = Timecode.FromMilliseconds(Math.Max(0.0, member.Start.ToMilliseconds() + deltaMs));
                }
                else
                {
                    ev.Start = Timecode.FromMilliseconds(targetMs);
                }
                aligned++;
            }
        }
        vegas.ShowMessage(string.Format("Waveform Audio Sync: {0} evento(s) alinhado(s) à referência.", aligned));
    }

    private static double[] ReadWavEnvelope(string path)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path) || !path.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
            return null;
        try
        {
            using (var fs = File.OpenRead(path))
            using (var br = new BinaryReader(fs))
            {
                if (fs.Length < 44 || new string(br.ReadChars(4)) != "RIFF") return null;
                br.ReadInt32();
                if (new string(br.ReadChars(4)) != "WAVE") return null;
                int ch = 1, sr = 48000, bits = 16;
                long dataLen = 0;
                while (fs.Position + 8 <= fs.Length)
                {
                    string id = new string(br.ReadChars(4));
                    int sz = br.ReadInt32();
                    if (sz < 0) break;
                    if (id == "fmt " && sz >= 16)
                    {
                        br.ReadInt16(); ch = Math.Max(1, (int)br.ReadInt16()); sr = Math.Max(8000, br.ReadInt32());
                        br.ReadInt32(); br.ReadInt16(); bits = br.ReadInt16();
                        if (sz > 16) fs.Position += sz - 16;
                    }
                    else if (id == "data") { dataLen = Math.Min(sz, fs.Length - fs.Position); break; }
                    else fs.Position = Math.Min(fs.Length, fs.Position + sz + (sz & 1));
                }
                if (bits != 16 || dataLen <= 0) return null;
                int binFrames = Math.Max(1, sr / 100); // 10 ms
                int frameBytes = ch * 2;
                int maxBins = (int)Math.Min(12000, dataLen / (frameBytes * binFrames));
                var env = new double[maxBins];
                var buf = new byte[binFrames * frameBytes];
                for (int b = 0; b < maxBins; b++)
                {
                    int got = fs.Read(buf, 0, buf.Length);
                    if (got < frameBytes) break;
                    double acc = 0.0;
                    for (int k = 0; k < got; k += 2)
                    {
                        short s = (short)(buf[k] | (buf[k + 1] << 8));
                        acc += Math.Abs(s / 32768.0);
                    }
                    env[b] = acc / (got / 2);
                }
                return env;
            }
        }
        catch { return null; }
    }

    private static int BestLag(double[] a, double[] b, int maxLag)
    {
        int bestLag = 0;
        double bestScore = double.NegativeInfinity;
        int lim = Math.Min(maxLag, Math.Max(a.Length, b.Length));
        for (int lag = -lim; lag <= lim; lag++)
        {
            double score = 0.0;
            int n = 0;
            int i0 = Math.Max(0, lag);
            int i1 = Math.Min(a.Length, b.Length + lag);
            for (int i = i0; i < i1; i++) { score += a[i] * b[i - lag]; n++; }
            if (n > 20 && score > bestScore) { bestScore = score; bestLag = lag; }
        }
        return bestLag;
    }
}
