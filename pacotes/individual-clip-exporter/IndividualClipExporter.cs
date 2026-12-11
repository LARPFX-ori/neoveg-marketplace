// Individual Clip Exporter — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class IndividualClipExporter : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegIndividualClipExporter");
        cmd.DisplayName = "Individual Clip Exporter";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        var selected = new List<TrackEvent>();
        foreach (Track tr in vegas.Project.Tracks)
            foreach (TrackEvent ev in tr.Events)
                if (ev.Selected && ev.Length > new Timecode()) selected.Add(ev);
        if (selected.Count == 0)
        {
            vegas.ShowMessage("Individual Clip Exporter: selecione um ou mais eventos na timeline.");
            return;
        }
        RenderTemplate tpl = null;
        foreach (Renderer rd in vegas.Renderers)
        {
            foreach (RenderTemplate t in rd.Templates) { tpl = t; break; }
            if (tpl != null) break;
        }
        if (tpl == null) { vegas.ShowMessage("Individual Clip Exporter: nenhum modelo de render disponível."); return; }
        string dir = null;
        using (var dlg = new FolderBrowserDialog())
        {
            dlg.Description = "Pasta para exportar cada evento selecionado";
            if (dlg.ShowDialog() != DialogResult.OK) return;
            dir = dlg.SelectedPath;
        }
        string ext = (tpl.Renderer != null ? tpl.Renderer.FileExtension : ".mp4") ?? ".mp4";
        if (!ext.StartsWith(".")) ext = "." + ext;
        int ok = 0;
        for (int i = 0; i < selected.Count; i++)
        {
            var ev = selected[i];
            string baseName = string.IsNullOrWhiteSpace(ev.Name) ? string.Format("clipe_{0:000}", i + 1) : ev.Name;
            foreach (char c in Path.GetInvalidFileNameChars()) baseName = baseName.Replace(c, '_');
            var args = new RenderArgs
            {
                OutputFile = Path.Combine(dir, string.Format("{0:000}_{1}{2}", i + 1, baseName.Trim(), ext)),
                RenderTemplate = tpl,
                Start = ev.Start,
                Length = ev.Length,
                UseSelection = false
            };
            if (vegas.Render(args) == RenderStatus.Complete) ok++;
        }
        vegas.ShowMessage(string.Format("Individual Clip Exporter: {0}/{1} clipe(s) exportado(s).", ok, selected.Count));
    }
}
