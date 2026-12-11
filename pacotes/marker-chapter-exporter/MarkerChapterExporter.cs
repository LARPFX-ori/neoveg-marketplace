// Marker & Chapter Exporter — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class MarkerChapterExporter : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegMarkerChapterExporter");
        cmd.DisplayName = "Marker & Chapter Exporter";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        int format = 0; // 0=YouTube TXT, 1=CSV, 2=EDL
        using (var form = new Form())
        {
            form.Text = "Marker & Chapter Exporter";
            form.ClientSize = new Size(340, 175);
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.StartPosition = FormStartPosition.CenterScreen;
            var r0 = new RadioButton { Text = "Capítulos do YouTube (.txt)", Checked = true, Left = 16, Top = 18, Width = 300 };
            var r1 = new RadioButton { Text = "Planilha de marcadores e regiões (.csv)", Left = 16, Top = 48, Width = 300 };
            var r2 = new RadioButton { Text = "Lista de corte EDL CMX 3600 (.edl)", Left = 16, Top = 78, Width = 300 };
            var ok = new Button { Text = "Exportar...", DialogResult = DialogResult.OK, Left = 138, Top = 122, Width = 92, Height = 30 };
            var cancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Left = 238, Top = 122, Width = 86, Height = 30 };
            form.Controls.AddRange(new Control[] { r0, r1, r2, ok, cancel });
            form.AcceptButton = ok;
            form.CancelButton = cancel;
            if (form.ShowDialog() != DialogResult.OK) return;
            format = r1.Checked ? 1 : (r2.Checked ? 2 : 0);
        }

        string ext = format == 1 ? ".csv" : (format == 2 ? ".edl" : ".txt");
        string content = format == 1 ? BuildCsv(vegas.Project) : (format == 2 ? BuildEdl(vegas.Project) : BuildYouTube(vegas.Project));
        string dir = !string.IsNullOrEmpty(vegas.Project.FilePath)
            ? (Path.GetDirectoryName(vegas.Project.FilePath) ?? "")
            : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        string baseName = !string.IsNullOrEmpty(vegas.Project.FilePath)
            ? Path.GetFileNameWithoutExtension(vegas.Project.FilePath)
            : "neoveg";
        string path = Path.Combine(dir, baseName + "_capitulos" + ext);
        File.WriteAllText(path, content, new UTF8Encoding(false));
        vegas.ShowMessage("Marker & Chapter Exporter: salvo em " + path);
    }

    private static string BuildYouTube(Project p)
    {
        var items = new List<KeyValuePair<long, string>>();
        foreach (Marker m in p.Markers)
            items.Add(new KeyValuePair<long, string>((long)Math.Max(0, Math.Floor(m.Position.ToMilliseconds() / 1000.0)), m.Label ?? ""));
        foreach (Region r in p.Regions)
            items.Add(new KeyValuePair<long, string>((long)Math.Max(0, Math.Floor(r.Position.ToMilliseconds() / 1000.0)), r.Label ?? ""));
        items.Sort((a, b) => a.Key.CompareTo(b.Key));
        var sb = new StringBuilder();
        long prev = -1;
        int idx = 0;
        if (items.Count == 0 || items[0].Key > 0) { sb.AppendLine("0:00 Início"); prev = 0; }
        foreach (var it in items)
        {
            if (it.Key == prev) continue;
            prev = it.Key;
            idx++;
            long h = it.Key / 3600, m = (it.Key / 60) % 60, s = it.Key % 60;
            string ts = h > 0 ? string.Format("{0}:{1:00}:{2:00}", h, m, s) : string.Format("{0}:{1:00}", m, s);
            string lbl = string.IsNullOrWhiteSpace(it.Value) ? ("Capítulo " + idx) : it.Value.Trim();
            sb.AppendLine(ts + " " + lbl);
        }
        return sb.ToString();
    }

    private static string BuildCsv(Project p)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Tipo,Inicio_ms,Duracao_ms,Rotulo");
        foreach (Marker m in p.Markers)
            sb.AppendFormat("Marcador,{0:0},0,\"{1}\"\n", m.Position.ToMilliseconds(), (m.Label ?? "").Replace("\"", "\"\""));
        foreach (Region r in p.Regions)
            sb.AppendFormat("Regiao,{0:0},{1:0},\"{2}\"\n", r.Position.ToMilliseconds(), r.Length.ToMilliseconds(), (r.Label ?? "").Replace("\"", "\"\""));
        return sb.ToString();
    }

    private static string BuildEdl(Project p)
    {
        var sb = new StringBuilder();
        sb.AppendLine("TITLE: NEOVEG CHAPTERS");
        sb.AppendLine("FCM: NON-DROP FRAME");
        int n = 1;
        foreach (Region r in p.Regions)
        {
            string s = Smpte(r.Position.ToMilliseconds());
            string e = Smpte(r.End.ToMilliseconds());
            sb.AppendFormat("{0:000}  AX       V     C        {1} {2} {1} {2}\n", n++, s, e);
            if (!string.IsNullOrWhiteSpace(r.Label)) sb.AppendLine("* FROM CLIP NAME: " + r.Label.Trim());
        }
        return sb.ToString();
    }

    private static string Smpte(double ms)
    {
        long totalFrames = (long)Math.Max(0, Math.Round(ms * 30.0 / 1000.0));
        long f = totalFrames % 30;
        long sec = totalFrames / 30;
        return string.Format("{0:00}:{1:00}:{2:00}:{3:00}", sec / 3600, (sec / 60) % 60, sec % 60, f);
    }
}
