// Colar Avançado e Interop REAPER — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.
// Inspiração conceitual: UltraPaste! (zzzzzz9125).

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class ClipboardReaperPaste : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmdImport = new CustomCommand(CommandCategory.Tools, "NeovegReaperPasteImport");
        cmdImport.DisplayName = "Colar Avançado / Importar REAPER (.rpp)";
        cmdImport.Invoked += (s, e) => RunImport();

        var cmdExport = new CustomCommand(CommandCategory.Tools, "NeovegReaperPasteExport");
        cmdExport.DisplayName = "Exportar seleção como trecho REAPER (.rpp)";
        cmdExport.Invoked += (s, e) => RunExport();

        return new CustomCommand[] { cmdImport, cmdExport };
    }

    private sealed class RppItem
    {
        public double PositionSec;
        public double LengthSec = 2.0;
        public double FadeInSec;
        public double FadeOutSec;
        public bool Mute;
        public string Name = "";
        public string FilePath = "";
    }

    private void RunImport()
    {
        if (vegas == null || vegas.Project == null) return;

        string rawText = "";
        bool offsetByCursor = true;
        double spacingSec = 0.0;

        using (var form = new Form())
        {
            form.Text = "Colar Avançado / Interop REAPER — Neoveg";
            form.ClientSize = new Size(540, 380);
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.StartPosition = FormStartPosition.CenterScreen;
            form.MaximizeBox = false;

            var lbl = new Label
            {
                Text = "Cole um trecho .rpp do REAPER (<ITEM> / MARKER) ou caminhos de mídia (um por linha):",
                Left = 14,
                Top = 12,
                Width = 510
            };
            var txt = new TextBox
            {
                Left = 14,
                Top = 38,
                Width = 510,
                Height = 235,
                Multiline = true,
                ScrollBars = ScrollBars.Vertical
            };
            var chkCursor = new CheckBox { Text = "Deslocar posições a partir do cursor atual da timeline", Checked = true, Left = 14, Top = 282, Width = 360 };
            var lGap = new Label { Text = "Espaço entre mídias (s):", Left = 380, Top = 285, Width = 145 };
            var nGap = new NumericUpDown { Left = 380, Top = 306, Width = 80, Minimum = 0, Maximum = 60, DecimalPlaces = 2, Value = 0 };

            var ok = new Button { Text = "Importar na timeline", DialogResult = DialogResult.OK, Left = 284, Top = 336, Width = 144, Height = 30 };
            var cancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Left = 436, Top = 336, Width = 88, Height = 30 };

            form.Controls.AddRange(new Control[] { lbl, txt, chkCursor, lGap, nGap, ok, cancel });
            form.AcceptButton = ok;
            form.CancelButton = cancel;
            if (form.ShowDialog() != DialogResult.OK) return;

            rawText = txt.Text ?? "";
            offsetByCursor = chkCursor.Checked;
            spacingSec = (double)nGap.Value;
        }

        if (string.IsNullOrWhiteSpace(rawText)) return;

        double baseMs = offsetByCursor ? vegas.Transport.CursorPosition.ToMilliseconds() : 0.0;
        int importedItems = 0;
        int importedMarkers = 0;

        using (new UndoBlock("Colar Avançado / Interop REAPER"))
        {
            if (rawText.IndexOf("<ITEM", StringComparison.OrdinalIgnoreCase) >= 0 ||
                rawText.IndexOf("MARKER ", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                var items = ParseRppItems(rawText, out var markers);
                AudioTrack targetAudio = FindOrCreateAudioTrack(vegas.Project);
                foreach (var m in markers)
                {
                    vegas.Project.Markers.Add(new Marker(Timecode.FromMilliseconds(baseMs + m.Key * 1000.0), m.Value));
                    importedMarkers++;
                }
                foreach (var it in items)
                {
                    var start = Timecode.FromMilliseconds(baseMs + it.PositionSec * 1000.0);
                    var len = Timecode.FromMilliseconds(Math.Max(50.0, it.LengthSec * 1000.0));
                    AudioEvent ev = targetAudio.AddAudioEvent(start, len);
                    ev.Name = it.Name;
                    ev.Mute = it.Mute;
                    ev.FadeIn.Length = Timecode.FromMilliseconds(Math.Max(0.0, it.FadeInSec * 1000.0));
                    ev.FadeOut.Length = Timecode.FromMilliseconds(Math.Max(0.0, it.FadeOutSec * 1000.0));
                    if (!string.IsNullOrEmpty(it.FilePath) && File.Exists(it.FilePath))
                    {
                        try
                        {
                            Media media = vegas.Project.MediaPool.AddMedia(it.FilePath);
                            if (media != null && media.Streams.Count > 0)
                            {
                                foreach (MediaStream ms in media.Streams)
                                {
                                    if (ms.MediaType == MediaType.Audio) { ev.AddTake(ms, true, it.Name); break; }
                                }
                            }
                        }
                        catch { }
                    }
                    importedItems++;
                }
            }
            else
            {
                // Lista de caminhos de arquivos (um por linha)
                VideoTrack vTrack = null;
                AudioTrack aTrack = null;
                double cursorMs = baseMs;
                string[] lines = rawText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string rawLine in lines)
                {
                    string path = rawLine.Trim().Trim('"');
                    if (!File.Exists(path)) continue;
                    try
                    {
                        Media media = vegas.Project.MediaPool.AddMedia(path);
                        if (media == null) continue;
                        double lenMs = media.Length.ToMilliseconds() > 0 ? media.Length.ToMilliseconds() : 3000.0;
                        bool addedAny = false;
                        foreach (MediaStream ms in media.Streams)
                        {
                            if (ms.MediaType == MediaType.Video)
                            {
                                if (vTrack == null) vTrack = FindOrCreateVideoTrack(vegas.Project);
                                var ve = vTrack.AddVideoEvent(Timecode.FromMilliseconds(cursorMs), Timecode.FromMilliseconds(lenMs));
                                ve.AddTake(ms, true, Path.GetFileName(path));
                                addedAny = true;
                            }
                            else if (ms.MediaType == MediaType.Audio)
                            {
                                if (aTrack == null) aTrack = FindOrCreateAudioTrack(vegas.Project);
                                var ae = aTrack.AddAudioEvent(Timecode.FromMilliseconds(cursorMs), Timecode.FromMilliseconds(lenMs));
                                ae.AddTake(ms, true, Path.GetFileName(path));
                                addedAny = true;
                            }
                        }
                        if (addedAny)
                        {
                            cursorMs += lenMs + spacingSec * 1000.0;
                            importedItems++;
                        }
                    }
                    catch { }
                }
            }
        }

        MessageBox.Show(
            string.Format("Importação concluída: {0} evento(s) e {1} marcador(es).", importedItems, importedMarkers),
            "Colar Avançado / REAPER",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private void RunExport()
    {
        if (vegas == null || vegas.Project == null) return;
        var inv = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        sb.AppendLine("<REAPER_PROJECT 0.1 \"Neoveg-Export\" 0");
        int mIdx = 1;
        foreach (Marker m in vegas.Project.Markers)
        {
            sb.AppendLine(string.Format(inv, "  MARKER {0} {1:F6} \"{2}\" 0", mIdx++, m.Position.ToMilliseconds() / 1000.0, (m.Label ?? "").Replace("\"", "'")));
        }
        int exported = 0;
        foreach (Track tr in vegas.Project.Tracks)
        {
            var sel = new List<TrackEvent>();
            foreach (TrackEvent ev in tr.Events)
                if (ev.Selected) sel.Add(ev);
            if (sel.Count == 0) continue;

            sb.AppendLine("  <TRACK");
            sb.AppendLine("    NAME \"" + (tr.Name ?? "").Replace("\"", "'") + "\"");
            foreach (TrackEvent ev in sel)
            {
                sb.AppendLine("    <ITEM");
                sb.AppendLine(string.Format(inv, "      POSITION {0:F6}", ev.Start.ToMilliseconds() / 1000.0));
                sb.AppendLine(string.Format(inv, "      LENGTH {0:F6}", ev.Length.ToMilliseconds() / 1000.0));
                sb.AppendLine(string.Format(inv, "      FADEIN 1 {0:F6} 0 1 0 0 0", ev.FadeIn.Length.ToMilliseconds() / 1000.0));
                sb.AppendLine(string.Format(inv, "      FADEOUT 1 {0:F6} 0 1 0 0 0", ev.FadeOut.Length.ToMilliseconds() / 1000.0));
                sb.AppendLine("      MUTE " + (ev.Mute ? "1 0" : "0 0"));
                sb.AppendLine("      NAME \"" + (ev.Name ?? "").Replace("\"", "'") + "\"");
                string mediaPath = ev.ActiveTake != null ? ev.ActiveTake.MediaPath : "";
                if (!string.IsNullOrEmpty(mediaPath))
                {
                    sb.AppendLine("      <SOURCE WAVE");
                    sb.AppendLine("        FILE \"" + mediaPath.Replace("\"", "'") + "\"");
                    sb.AppendLine("      >");
                }
                sb.AppendLine("    >");
                exported++;
            }
            sb.AppendLine("  >");
        }
        sb.AppendLine(">");

        using (var form = new Form())
        {
            form.Text = string.Format("Trecho REAPER (.rpp) — {0} evento(s)", exported);
            form.ClientSize = new Size(540, 360);
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.StartPosition = FormStartPosition.CenterScreen;
            form.MaximizeBox = false;

            var txt = new TextBox { Left = 14, Top = 14, Width = 510, Height = 290, Multiline = true, ScrollBars = ScrollBars.Vertical, Text = sb.ToString() };
            var ok = new Button { Text = "Fechar", DialogResult = DialogResult.OK, Left = 434, Top = 316, Width = 90, Height = 30 };
            form.Controls.AddRange(new Control[] { txt, ok });
            form.AcceptButton = ok;
            form.ShowDialog();
        }
    }

    private static List<RppItem> ParseRppItems(string text, out List<KeyValuePair<double, string>> markers)
    {
        var items = new List<RppItem>();
        markers = new List<KeyValuePair<double, string>>();
        var inv = CultureInfo.InvariantCulture;
        RppItem cur = null;

        foreach (string raw in text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string line = raw.Trim();
            if (line.StartsWith("MARKER ", StringComparison.OrdinalIgnoreCase))
            {
                string[] parts = line.Split(new[] { ' ' }, 4, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 3 && double.TryParse(parts[2], NumberStyles.Float, inv, out double pos))
                {
                    string label = parts.Length >= 4 ? parts[3].Trim('"') : "";
                    markers.Add(new KeyValuePair<double, string>(pos, label));
                }
            }
            else if (line.StartsWith("<ITEM", StringComparison.OrdinalIgnoreCase))
            {
                cur = new RppItem();
            }
            else if (cur != null)
            {
                if (line == ">")
                {
                    items.Add(cur);
                    cur = null;
                }
                else if (line.StartsWith("POSITION ", StringComparison.OrdinalIgnoreCase))
                {
                    double.TryParse(line.Substring(9).Trim(), NumberStyles.Float, inv, out cur.PositionSec);
                }
                else if (line.StartsWith("LENGTH ", StringComparison.OrdinalIgnoreCase))
                {
                    double.TryParse(line.Substring(7).Trim(), NumberStyles.Float, inv, out cur.LengthSec);
                }
                else if (line.StartsWith("FADEIN ", StringComparison.OrdinalIgnoreCase))
                {
                    string[] p = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (p.Length >= 3) double.TryParse(p[2], NumberStyles.Float, inv, out cur.FadeInSec);
                }
                else if (line.StartsWith("FADEOUT ", StringComparison.OrdinalIgnoreCase))
                {
                    string[] p = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (p.Length >= 3) double.TryParse(p[2], NumberStyles.Float, inv, out cur.FadeOutSec);
                }
                else if (line.StartsWith("MUTE ", StringComparison.OrdinalIgnoreCase))
                {
                    cur.Mute = line.Substring(5).Trim().StartsWith("1", StringComparison.Ordinal);
                }
                else if (line.StartsWith("NAME ", StringComparison.OrdinalIgnoreCase))
                {
                    cur.Name = line.Substring(5).Trim().Trim('"');
                }
                else if (line.StartsWith("FILE ", StringComparison.OrdinalIgnoreCase))
                {
                    cur.FilePath = line.Substring(5).Trim().Trim('"');
                }
            }
        }
        return items;
    }

    private static AudioTrack FindOrCreateAudioTrack(Project p)
    {
        foreach (Track tr in p.Tracks)
            if (tr is AudioTrack at && at.Selected) return at;
        foreach (Track tr in p.Tracks)
            if (tr is AudioTrack at) return at;
        return p.AddAudioTrack();
    }

    private static VideoTrack FindOrCreateVideoTrack(Project p)
    {
        foreach (Track tr in p.Tracks)
            if (tr is VideoTrack vt && vt.Selected) return vt;
        foreach (Track tr in p.Tracks)
            if (tr is VideoTrack vt) return vt;
        return p.AddVideoTrack();
    }
}
