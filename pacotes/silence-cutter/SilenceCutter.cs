// Silence Cutter — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class SilenceCutter : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegSilenceCutter");
        cmd.DisplayName = "Silence Cutter";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        double thresholdDb = -38.0;
        double minSilenceMs = 450.0;
        double paddingMs = 80.0;
        bool removeGaps = true;

        using (var form = new Form())
        {
            form.Text = "Silence Cutter";
            form.ClientSize = new Size(360, 215);
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.StartPosition = FormStartPosition.CenterScreen;
            form.MaximizeBox = false;

            var l1 = new Label { Text = "Limiar de silêncio (dBFS):", Left = 14, Top = 18, Width = 190 };
            var n1 = new NumericUpDown { Minimum = -80, Maximum = -6, Value = (decimal)thresholdDb, Left = 215, Top = 15, Width = 120 };
            var l2 = new Label { Text = "Duração mínima (ms):", Left = 14, Top = 54, Width = 190 };
            var n2 = new NumericUpDown { Minimum = 100, Maximum = 10000, Increment = 50, Value = (decimal)minSilenceMs, Left = 215, Top = 51, Width = 120 };
            var l3 = new Label { Text = "Margem / padding (ms):", Left = 14, Top = 90, Width = 190 };
            var n3 = new NumericUpDown { Minimum = 0, Maximum = 1000, Increment = 10, Value = (decimal)paddingMs, Left = 215, Top = 87, Width = 120 };
            var chk = new CheckBox { Text = "Fechar espaços vazios após cortar", Checked = true, Left = 14, Top = 126, Width = 320 };
            var ok = new Button { Text = "Cortar silêncios", DialogResult = DialogResult.OK, Left = 130, Top = 166, Width = 115, Height = 30 };
            var cancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Left = 252, Top = 166, Width = 84, Height = 30 };
            form.Controls.AddRange(new Control[] { l1, n1, l2, n2, l3, n3, chk, ok, cancel });
            form.AcceptButton = ok;
            form.CancelButton = cancel;
            if (form.ShowDialog() != DialogResult.OK) return;
            thresholdDb = (double)n1.Value;
            minSilenceMs = (double)n2.Value;
            paddingMs = (double)n3.Value;
            removeGaps = chk.Checked;
        }

        double ampThreshold = Math.Pow(10.0, thresholdDb / 20.0);
        var targets = new List<AudioEvent>();
        foreach (Track tr in vegas.Project.Tracks)
        {
            if (!(tr is AudioTrack)) continue;
            foreach (TrackEvent ev in tr.Events)
                if (ev is AudioEvent ae && ae.Selected && !ae.Locked) targets.Add(ae);
        }
        if (targets.Count == 0)
        {
            foreach (Track tr in vegas.Project.Tracks)
            {
                if (!(tr is AudioTrack)) continue;
                foreach (TrackEvent ev in tr.Events)
                    if (ev is AudioEvent ae && !ae.Locked) targets.Add(ae);
            }
        }
        if (targets.Count == 0)
        {
            vegas.ShowMessage("Silence Cutter: nenhum evento de áudio disponível.");
            return;
        }

        int cuts = 0;
        int wavAnalyzed = 0;
        using (new UndoBlock("Silence Cutter"))
        {
            foreach (var ae in targets)
            {
                string path = ae.ActiveTake != null ? ae.ActiveTake.MediaPath : "";
                var silentSpans = AnalyzeWavSilence(path, ae.ActiveTake != null ? ae.ActiveTake.Offset.ToMilliseconds() : 0.0, ae.Length.ToMilliseconds(), ampThreshold, minSilenceMs, paddingMs);
                if (silentSpans == null) continue;
                wavAnalyzed++;
                // Corta de trás para frente para preservar deslocamentos
                for (int i = silentSpans.Count - 1; i >= 0; i--)
                {
                    double sMs = silentSpans[i].Key;
                    double eMs = silentSpans[i].Value;
                    if (eMs <= sMs + 20.0 || sMs <= 10.0 || eMs >= ae.Length.ToMilliseconds() - 10.0) continue;
                    var mid = ae.Split(Timecode.FromMilliseconds(sMs));
                    if (mid != null)
                    {
                        var tail = mid.Split(Timecode.FromMilliseconds(eMs - sMs));
                        mid.Track.Events.Remove(mid);
                        cuts++;
                        if (removeGaps && tail != null)
                        {
                            double shift = eMs - sMs;
                            foreach (TrackEvent other in ae.Track.Events)
                            {
                                if (other.Start >= tail.Start && !other.Locked)
                                    other.Start = Timecode.FromMilliseconds(Math.Max(0.0, other.Start.ToMilliseconds() - shift));
                            }
                        }
                    }
                }
            }
        }

        if (wavAnalyzed == 0)
            vegas.ShowMessage("Silence Cutter: selecione eventos de áudio WAV PCM 16-bit para análise direta de silêncio.");
        else
            vegas.ShowMessage(string.Format("Silence Cutter: {0} trecho(s) de silêncio removido(s) em {1} evento(s).", cuts, wavAnalyzed));
    }

    private static List<KeyValuePair<double, double>> AnalyzeWavSilence(
        string path, double offsetMs, double durMs, double threshold, double minSilenceMs, double paddingMs)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path) || !path.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
            return null;
        try
        {
            using (var fs = File.OpenRead(path))
            using (var br = new BinaryReader(fs))
            {
                if (fs.Length < 44) return null;
                if (new string(br.ReadChars(4)) != "RIFF") return null;
                br.ReadInt32();
                if (new string(br.ReadChars(4)) != "WAVE") return null;
                int channels = 1, sampleRate = 48000, bits = 16;
                long dataPos = -1, dataLen = 0;
                while (fs.Position + 8 <= fs.Length)
                {
                    string chunk = new string(br.ReadChars(4));
                    int sz = br.ReadInt32();
                    if (sz < 0) break;
                    if (chunk == "fmt " && sz >= 16)
                    {
                        br.ReadInt16();
                        channels = Math.Max(1, (int)br.ReadInt16());
                        sampleRate = Math.Max(8000, br.ReadInt32());
                        br.ReadInt32();
                        br.ReadInt16();
                        bits = br.ReadInt16();
                        if (sz > 16) fs.Position += sz - 16;
                    }
                    else if (chunk == "data")
                    {
                        dataPos = fs.Position;
                        dataLen = Math.Min(sz, fs.Length - fs.Position);
                        break;
                    }
                    else
                    {
                        fs.Position = Math.Min(fs.Length, fs.Position + sz + (sz & 1));
                    }
                }
                if (dataPos < 0 || bits != 16) return null;
                int frameBytes = channels * 2;
                int winFrames = Math.Max(1, sampleRate / 50); // 20 ms
                long startFrame = (long)(offsetMs / 1000.0 * sampleRate);
                long totalFrames = Math.Min(dataLen / frameBytes - startFrame, (long)(durMs / 1000.0 * sampleRate));
                if (totalFrames <= winFrames) return new List<KeyValuePair<double, double>>();

                fs.Position = dataPos + startFrame * frameBytes;
                var buf = new byte[winFrames * frameBytes];
                var spans = new List<KeyValuePair<double, double>>();
                bool inSil = false;
                double silStart = 0.0;
                long done = 0;
                while (done < totalFrames)
                {
                    int want = (int)Math.Min(winFrames, totalFrames - done);
                    int got = fs.Read(buf, 0, want * frameBytes);
                    if (got < frameBytes) break;
                    int frames = got / frameBytes;
                    double sumSq = 0.0;
                    int samples = frames * channels;
                    for (int i = 0; i < got; i += 2)
                    {
                        short s = (short)(buf[i] | (buf[i + 1] << 8));
                        double n = s / 32768.0;
                        sumSq += n * n;
                    }
                    double rms = Math.Sqrt(sumSq / Math.Max(1, samples));
                    double tMs = done * 1000.0 / sampleRate;
                    if (rms < threshold)
                    {
                        if (!inSil) { inSil = true; silStart = tMs; }
                    }
                    else if (inSil)
                    {
                        inSil = false;
                        if (tMs - silStart >= minSilenceMs)
                        {
                            double a = silStart + paddingMs;
                            double b = tMs - paddingMs;
                            if (b > a + 20.0) spans.Add(new KeyValuePair<double, double>(a, b));
                        }
                    }
                    done += frames;
                }
                return spans;
            }
        }
        catch
        {
            return null;
        }
    }
}
