// FFmpeg Direct Pipe Out — Extensão oficial do Neoveg.
// Licença: Apache-2.0. Obra original em sala limpa.

using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class FfmpegPipeOut : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegFfmpegPipeOut");
        cmd.DisplayName = "FFmpeg Direct Pipe Out";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        string extraArgs = "-c:v libx264 -crf 18 -pix_fmt yuv420p -c:a aac -b:a 192k";
        string outFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "neoveg_pipe_out.mp4");
        using (var form = new Form())
        {
            form.Text = "FFmpeg Direct Pipe Out";
            form.ClientSize = new Size(460, 175);
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.StartPosition = FormStartPosition.CenterScreen;
            var l1 = new Label { Text = "Arquivo final:", Left = 14, Top = 16, Width = 120 };
            var t1 = new TextBox { Text = outFile, Left = 14, Top = 36, Width = 430 };
            var l2 = new Label { Text = "Argumentos FFmpeg:", Left = 14, Top = 68, Width = 160 };
            var t2 = new TextBox { Text = extraArgs, Left = 14, Top = 88, Width = 430 };
            var ok = new Button { Text = "Exportar", DialogResult = DialogResult.OK, Left = 260, Top = 128, Width = 88, Height = 30 };
            var cancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Left = 356, Top = 128, Width = 88, Height = 30 };
            form.Controls.AddRange(new Control[] { l1, t1, l2, t2, ok, cancel });
            form.AcceptButton = ok;
            form.CancelButton = cancel;
            if (form.ShowDialog() != DialogResult.OK) return;
            outFile = t1.Text.Trim();
            extraArgs = t2.Text.Trim();
        }
        RenderTemplate tpl = null;
        foreach (Renderer rd in vegas.Renderers)
        {
            foreach (RenderTemplate t in rd.Templates) { tpl = t; break; }
            if (tpl != null) break;
        }
        if (tpl == null) { vegas.ShowMessage("FFmpeg Direct Pipe Out: sem modelo de render disponível."); return; }
        string tmp = Path.Combine(Path.GetTempPath(), "neoveg_stage_" + Guid.NewGuid().ToString("N") + ".mp4");
        try
        {
            var st = vegas.Render(new RenderArgs
            {
                OutputFile = tmp,
                RenderTemplate = tpl,
                Start = new Timecode(),
                Length = vegas.Project.Length,
                UseSelection = vegas.Transport.SelectionLength > new Timecode()
            });
            if (st != RenderStatus.Complete) { vegas.ShowMessage("FFmpeg Direct Pipe Out: falha na renderização intermediária."); return; }
            var psi = new ProcessStartInfo("ffmpeg", string.Format("-y -i \"{0}\" {1} \"{2}\"", tmp, extraArgs, outFile))
            { UseShellExecute = false, CreateNoWindow = true };
            using (var p = Process.Start(psi))
            {
                if (p == null) { vegas.ShowMessage("FFmpeg Direct Pipe Out: 'ffmpeg' não encontrado no PATH."); return; }
                p.WaitForExit();
                vegas.ShowMessage(p.ExitCode == 0 ? ("Exportado com sucesso: " + outFile) : ("FFmpeg terminou com código " + p.ExitCode));
            }
        }
        finally
        {
            try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
        }
    }
}
