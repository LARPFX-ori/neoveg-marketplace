// Live Watch-Folder Ingest — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class LiveWatchFolderIngest : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegLiveWatchFolder");
        cmd.DisplayName = "Live Watch-Folder Ingest";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        string folder = null;
        using (var dlg = new FolderBrowserDialog())
        {
            dlg.Description = "Escolha a pasta monitorada (ex.: gravações OBS) para importar novos arquivos";
            if (dlg.ShowDialog() != DialogResult.OK) return;
            folder = dlg.SelectedPath;
        }
        var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { ".mp4", ".mkv", ".mov", ".avi", ".webm", ".wav", ".mp3", ".flac", ".png", ".jpg", ".jpeg" };
        int imported = 0;
        using (new UndoBlock("Live Watch-Folder Ingest"))
        {
            foreach (var file in Directory.GetFiles(folder))
            {
                if (!allowed.Contains(Path.GetExtension(file))) continue;
                if (vegas.Project.MediaPool.Find(file) != null) continue;
                if (vegas.Project.MediaPool.AddMedia(file) != null) imported++;
            }
        }
        vegas.ShowMessage(string.Format("Live Watch-Folder Ingest: {0} novo(s) arquivo(s) importado(s).", imported));
    }
}
