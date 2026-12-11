// Whisper Transcriber — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using ScriptPortal.Vegas;

public class WhisperTranscriber : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegWhisperTranscriber");
        cmd.DisplayName = "Whisper Transcriber";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        string mediaPath = null;
        double evStartMs = 0.0;
        foreach (Track tr in vegas.Project.Tracks)
        {
            foreach (TrackEvent ev in tr.Events)
            {
                if (ev.Selected && ev.ActiveTake != null && File.Exists(ev.ActiveTake.MediaPath))
                {
                    mediaPath = ev.ActiveTake.MediaPath;
                    evStartMs = ev.Start.ToMilliseconds();
                    break;
                }
            }
            if (mediaPath != null) break;
        }
        if (string.IsNullOrEmpty(mediaPath))
        {
            vegas.ShowMessage("Whisper Transcriber: selecione um evento com arquivo de mídia válido.");
            return;
        }
        string outDir = Path.Combine(Path.GetTempPath(), "neoveg_whisper");
        Directory.CreateDirectory(outDir);
        try
        {
            var psi = new ProcessStartInfo("whisper", string.Format("\"{0}\" --output_format srt --output_dir \"{1}\"", mediaPath, outDir))
            {
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using (var proc = Process.Start(psi))
            {
                if (proc == null) { vegas.ShowMessage("Whisper Transcriber: comando 'whisper' não encontrado no PATH."); return; }
                proc.WaitForExit();
            }
            string srt = Path.Combine(outDir, Path.GetFileNameWithoutExtension(mediaPath) + ".srt");
            if (!File.Exists(srt))
            {
                vegas.ShowMessage("Whisper Transcriber: transcrição concluída sem gerar .srt em " + outDir);
                return;
            }
            int added = 0;
            var lines = File.ReadAllLines(srt, Encoding.UTF8);
            using (new UndoBlock("Whisper Transcriber"))
            {
                for (int i = 0; i < lines.Length; i++)
                {
                    int arrow = lines[i].IndexOf("-->", StringComparison.Ordinal);
                    if (arrow < 0) continue;
                    string a = lines[i].Substring(0, arrow).Trim().Replace(',', '.');
                    string b = lines[i].Substring(arrow + 3).Trim().Replace(',', '.');
                    TimeSpan tsA, tsB;
                    if (!TimeSpan.TryParse(a, out tsA) || !TimeSpan.TryParse(b, out tsB)) continue;
                    string txt = (i + 1 < lines.Length) ? lines[i + 1].Trim() : "";
                    double dur = Math.Max(100.0, (tsB - tsA).TotalMilliseconds);
                    vegas.Project.Regions.Add(new Region(Timecode.FromMilliseconds(evStartMs + tsA.TotalMilliseconds), Timecode.FromMilliseconds(dur), txt));
                    added++;
                }
            }
            vegas.ShowMessage(string.Format("Whisper Transcriber: {0} legenda(s) inserida(s).", added));
        }
        catch (Exception ex)
        {
            vegas.ShowMessage("Whisper Transcriber: instale o executável 'whisper' no PATH (" + ex.Message + ").");
        }
    }
}
