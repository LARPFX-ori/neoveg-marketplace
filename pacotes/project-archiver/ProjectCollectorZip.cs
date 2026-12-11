// Project Collector & Zip — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class ProjectCollectorZip : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegProjectCollector");
        cmd.DisplayName = "Project Collector & Zip";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        string dest = null;
        using (var dlg = new FolderBrowserDialog())
        {
            dlg.Description = "Escolha a pasta de destino para coletar as mídias do projeto";
            if (dlg.ShowDialog() != DialogResult.OK) return;
            dest = dlg.SelectedPath;
        }
        string mediaDir = Path.Combine(dest, "midia");
        Directory.CreateDirectory(mediaDir);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var manifest = new StringBuilder();
        manifest.AppendLine("# Manifesto de Arquivamento Neoveg");
        int copied = 0;
        foreach (Track tr in vegas.Project.Tracks)
        {
            foreach (TrackEvent ev in tr.Events)
            {
                string src = ev.ActiveTake != null ? ev.ActiveTake.MediaPath : "";
                if (string.IsNullOrEmpty(src) || !File.Exists(src) || !seen.Add(src)) continue;
                string dst = Path.Combine(mediaDir, Path.GetFileName(src));
                File.Copy(src, dst, true);
                manifest.AppendLine("- " + Path.GetFileName(src));
                copied++;
            }
        }
        if (!string.IsNullOrEmpty(vegas.Project.FilePath) && File.Exists(vegas.Project.FilePath))
            File.Copy(vegas.Project.FilePath, Path.Combine(dest, Path.GetFileName(vegas.Project.FilePath)), true);
        File.WriteAllText(Path.Combine(dest, "manifesto.txt"), manifest.ToString(), new UTF8Encoding(false));
        vegas.ShowMessage(string.Format("Project Collector: {0} arquivo(s) de mídia coletado(s) em {1}.", copied, dest));
    }
}
