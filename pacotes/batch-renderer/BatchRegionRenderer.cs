// Batch Region & Track Renderer — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class BatchRegionRenderer : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegBatchRegionRenderer");
        cmd.DisplayName = "Batch Region & Track Renderer";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        var regs = new List<Region>();
        foreach (Region r in vegas.Project.Regions)
            if (r.Length > new Timecode()) regs.Add(r);
        if (regs.Count == 0)
        {
            vegas.ShowMessage("Batch Renderer: crie ao menos uma região (R) na timeline.");
            return;
        }
        RenderTemplate tpl = null;
        foreach (Renderer rd in vegas.Renderers)
        {
            foreach (RenderTemplate t in rd.Templates) { tpl = t; break; }
            if (tpl != null) break;
        }
        if (tpl == null)
        {
            vegas.ShowMessage("Batch Renderer: nenhum modelo de renderização disponível.");
            return;
        }
        string outDir = null;
        using (var dlg = new FolderBrowserDialog())
        {
            dlg.Description = "Pasta de destino para renderização em lote das regiões";
            if (dlg.ShowDialog() != DialogResult.OK) return;
            outDir = dlg.SelectedPath;
        }
        string ext = (tpl.Renderer != null ? tpl.Renderer.FileExtension : ".mp4") ?? ".mp4";
        if (!ext.StartsWith(".")) ext = "." + ext;
        int ok = 0;
        for (int i = 0; i < regs.Count; i++)
        {
            var r = regs[i];
            string clean = Sanitize(string.IsNullOrWhiteSpace(r.Label) ? string.Format("regiao_{0:00}", i + 1) : r.Label);
            var args = new RenderArgs
            {
                OutputFile = Path.Combine(outDir, clean + ext),
                RenderTemplate = tpl,
                Start = r.Position,
                Length = r.Length,
                UseSelection = false
            };
            if (vegas.Render(args) == RenderStatus.Complete) ok++;
        }
        vegas.ShowMessage(string.Format("Batch Renderer: {0}/{1} região(ões) renderizada(s) em {2}.", ok, regs.Count, outDir));
    }

    private static string Sanitize(string name)
    {
        foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
        return name.Trim();
    }
}
