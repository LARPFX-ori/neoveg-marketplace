// Subtitle Studio (SRT/VTT) — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class SubtitleStudio : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var root = new CustomCommand(CommandCategory.Tools, "NeovegSubtitleStudio");
        root.DisplayName = "Subtitle Studio (SRT/VTT)";
        var imp = new CustomCommand(CommandCategory.Tools, "NeovegSubtitleImport") { DisplayName = "Importar SRT / VTT..." };
        imp.Invoked += (s, e) => ImportSubtitles();
        var exp = new CustomCommand(CommandCategory.Tools, "NeovegSubtitleExport") { DisplayName = "Exportar regiões como SRT..." };
        exp.Invoked += (s, e) => ExportSrt();
        root.AddChild(imp);
        root.AddChild(exp);
        return new CustomCommand[] { root };
    }

    private void ImportSubtitles()
    {
        if (vegas == null || vegas.Project == null) return;
        string path = null;
        using (var dlg = new OpenFileDialog())
        {
            dlg.Filter = "Legendas (*.srt;*.vtt)|*.srt;*.vtt|Todos (*.*)|*.*";
            if (dlg.ShowDialog() != DialogResult.OK) return;
            path = dlg.FileName;
        }
        if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
        var lines = File.ReadAllLines(path, Encoding.UTF8);
        int count = 0;
        using (new UndoBlock("Importar SRT/VTT"))
        {
            for (int i = 0; i < lines.Length; i++)
            {
                string ln = lines[i].Trim();
                int arrow = ln.IndexOf("-->", StringComparison.Ordinal);
                if (arrow < 0) continue;
                double sMs, eMs;
                if (!TryParseTs(ln.Substring(0, arrow), out sMs) || !TryParseTs(ln.Substring(arrow + 3), out eMs)) continue;
                var text = new List<string>();
                int j = i + 1;
                while (j < lines.Length && !string.IsNullOrWhiteSpace(lines[j]))
                {
                    text.Add(lines[j].Trim());
                    j++;
                }
                i = j;
                double dur = Math.Max(100.0, eMs - sMs);
                vegas.Project.Regions.Add(new Region(Timecode.FromMilliseconds(sMs), Timecode.FromMilliseconds(dur), string.Join(" ", text)));
                count++;
            }
        }
        vegas.ShowMessage(string.Format("Subtitle Studio: {0} legenda(s) importada(s) como regiões.", count));
    }

    private void ExportSrt()
    {
        if (vegas == null || vegas.Project == null) return;
        var regs = new List<Region>();
        foreach (Region r in vegas.Project.Regions) regs.Add(r);
        regs.Sort((a, b) => a.Position.CompareTo(b.Position));
        if (regs.Count == 0)
        {
            vegas.ShowMessage("Subtitle Studio: não há regiões na timeline para exportar.");
            return;
        }
        var sb = new StringBuilder();
        int idx = 1;
        foreach (var r in regs)
        {
            sb.AppendLine((idx++).ToString());
            sb.AppendFormat("{0} --> {1}\n", FormatSrt(r.Position.ToMilliseconds()), FormatSrt(r.End.ToMilliseconds()));
            sb.AppendLine(string.IsNullOrWhiteSpace(r.Label) ? "..." : r.Label.Trim());
            sb.AppendLine();
        }
        string dir = !string.IsNullOrEmpty(vegas.Project.FilePath)
            ? (Path.GetDirectoryName(vegas.Project.FilePath) ?? "")
            : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        string outPath = Path.Combine(dir, "legendas_neoveg.srt");
        File.WriteAllText(outPath, sb.ToString(), new UTF8Encoding(false));
        vegas.ShowMessage("Subtitle Studio: exportado em " + outPath);
    }

    private static bool TryParseTs(string raw, out double ms)
    {
        ms = 0;
        string s = raw.Trim().Split(' ')[0].Replace(',', '.');
        var parts = s.Split(':');
        if (parts.Length < 2 || parts.Length > 3) return false;
        double h = 0, m = 0, sec = 0;
        if (parts.Length == 3)
        {
            if (!double.TryParse(parts[0], out h) || !double.TryParse(parts[1], out m) || !double.TryParse(parts[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out sec))
                return false;
        }
        else
        {
            if (!double.TryParse(parts[0], out m) || !double.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out sec))
                return false;
        }
        ms = ((h * 3600.0) + (m * 60.0) + sec) * 1000.0;
        return true;
    }

    private static string FormatSrt(double ms)
    {
        long tot = (long)Math.Max(0, Math.Round(ms));
        long remMs = tot % 1000;
        long sec = tot / 1000;
        return string.Format("{0:00}:{1:00}:{2:00},{3:000}", sec / 3600, (sec / 60) % 60, sec % 60, remMs);
    }
}
