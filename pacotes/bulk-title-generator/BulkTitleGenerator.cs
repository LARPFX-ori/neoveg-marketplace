// Bulk Title & Lower-Third Generator — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System;
using System.IO;
using System.Text;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class BulkTitleGenerator : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegBulkTitleGenerator");
        cmd.DisplayName = "Bulk Title & Lower-Third Generator";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        string path = null;
        using (var dlg = new OpenFileDialog())
        {
            dlg.Filter = "Texto / CSV (*.txt;*.csv)|*.txt;*.csv|Todos (*.*)|*.*";
            if (dlg.ShowDialog() != DialogResult.OK) return;
            path = dlg.FileName;
        }
        if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
        var lines = File.ReadAllLines(path, Encoding.UTF8);
        Timecode cur = vegas.Transport.CursorPosition;
        Timecode dur = Timecode.FromSeconds(4.0);
        Timecode gap = Timecode.FromSeconds(1.0);
        int created = 0;
        using (new UndoBlock("Bulk Title Generator"))
        {
            foreach (var raw in lines)
            {
                string title = raw.Trim();
                if (title.Length == 0) continue;
                vegas.Project.Regions.Add(new Region(cur, dur, title));
                vegas.Project.Markers.Add(new Marker(cur, title));
                cur = cur + dur + gap;
                created++;
            }
        }
        vegas.ShowMessage(string.Format("Bulk Title Generator: {0} título(s) posicionado(s) a partir do cursor.", created));
    }
}
