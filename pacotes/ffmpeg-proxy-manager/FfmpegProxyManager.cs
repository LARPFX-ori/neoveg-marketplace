// FFmpeg Proxy Manager — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System;
using System.Diagnostics;
using System.IO;
using ScriptPortal.Vegas;

public class FfmpegProxyManager : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var root = new CustomCommand(CommandCategory.Tools, "NeovegFfmpegProxyManager");
        root.DisplayName = "FFmpeg Proxy Manager";
        var gen = new CustomCommand(CommandCategory.Tools, "NeovegProxyGenerate") { DisplayName = "Gerar proxies 720p e ativar" };
        gen.Invoked += (s, e) => GenerateProxies();
        root.AddChild(gen);
        return new CustomCommand[] { root };
    }

    private void GenerateProxies()
    {
        if (vegas == null || vegas.Project == null) return;
        string baseDir = !string.IsNullOrEmpty(vegas.Project.FilePath)
            ? (Path.GetDirectoryName(vegas.Project.FilePath) ?? Path.GetTempPath())
            : Path.GetTempPath();
        string proxyDir = Path.Combine(baseDir, "proxies_neoveg");
        Directory.CreateDirectory(proxyDir);
        int made = 0;
        using (new UndoBlock("FFmpeg Proxy Manager"))
        {
            foreach (Media m in vegas.Project.MediaPool)
            {
                if (m.IsGenerated() || !m.HasVideo() || !File.Exists(m.FilePath)) continue;
                string outFile = Path.Combine(proxyDir, Path.GetFileNameWithoutExtension(m.FilePath) + "_proxy.mp4");
                try
                {
                    var psi = new ProcessStartInfo("ffmpeg", string.Format(
                        "-y -i \"{0}\" -vf scale=-2:720 -c:v libx264 -preset ultrafast -crf 24 -c:a aac -b:a 128k \"{1}\"",
                        m.FilePath, outFile))
                    { UseShellExecute = false, CreateNoWindow = true };
                    using (var proc = Process.Start(psi))
                    {
                        if (proc == null) { vegas.ShowMessage("FFmpeg Proxy Manager: 'ffmpeg' não encontrado no PATH."); return; }
                        proc.WaitForExit();
                        if (proc.ExitCode == 0 && File.Exists(outFile))
                        {
                            var repl = vegas.Project.MediaPool.AddMedia(outFile);
                            if (repl != null) { m.ReplaceWith(repl); made++; }
                        }
                    }
                }
                catch (Exception ex)
                {
                    vegas.ShowMessage("FFmpeg Proxy Manager: erro ao chamar ffmpeg (" + ex.Message + ").");
                    return;
                }
            }
        }
        vegas.ShowMessage(string.Format("FFmpeg Proxy Manager: {0} proxy(ies) gerado(s) em {1}.", made, proxyDir));
    }
}
