// Smart Media Relinker — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class SmartMediaRelinker : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegSmartMediaRelinker");
        cmd.DisplayName = "Smart Media Relinker";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        var offline = new List<Media>();
        foreach (Media m in vegas.Project.MediaPool)
            if (!m.IsGenerated() && m.IsOffline()) offline.Add(m);
        if (offline.Count == 0)
        {
            vegas.ShowMessage("Smart Media Relinker: todas as mídias do projeto já estão online.");
            return;
        }
        string root = null;
        using (var dlg = new FolderBrowserDialog())
        {
            dlg.Description = "Escolha a pasta raiz para buscar mídias offline";
            if (dlg.ShowDialog() != DialogResult.OK) return;
            root = dlg.SelectedPath;
        }
        var index = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (var f in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
            {
                string fn = Path.GetFileName(f);
                if (!index.ContainsKey(fn)) index[fn] = f;
            }
        }
        catch { }

        int relinked = 0;
        using (new UndoBlock("Smart Media Relinker"))
        {
            foreach (var m in offline)
            {
                string fn = Path.GetFileName(m.FilePath);
                string found;
                if (!string.IsNullOrEmpty(fn) && index.TryGetValue(fn, out found))
                {
                    var repl = vegas.Project.MediaPool.AddMedia(found);
                    if (repl != null) { m.ReplaceWith(repl); relinked++; }
                }
            }
        }
        vegas.ShowMessage(string.Format("Smart Media Relinker: {0}/{1} mídia(s) reconectada(s).", relinked, offline.Count));
    }
}
