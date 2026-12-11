// Paleta Rápida de FX — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.
// Inspiração conceitual: VP Console (RatinFX).

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class QuickFxConsole : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegQuickFxConsole");
        cmd.DisplayName = "Paleta Rápida de FX (Console)";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private sealed class FxEntry
    {
        public PlugInNode Node;
        public bool IsVideo;
        public string Label;
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;

        var all = new List<FxEntry>();
        CollectPlugIns(vegas.VideoFX, true, all);
        CollectPlugIns(vegas.AudioFX, false, all);
        if (all.Count == 0)
        {
            MessageBox.Show("Nenhum efeito de vídeo ou áudio disponível na sessão atual.", "Paleta Rápida de FX", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var favorites = LoadFavorites();
        FxEntry chosen = null;
        bool applyToTrack = false;

        using (var form = new Form())
        {
            form.Text = "Paleta Rápida de FX — Neoveg";
            form.ClientSize = new Size(480, 390);
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.StartPosition = FormStartPosition.CenterScreen;
            form.MaximizeBox = false;

            var lblSearch = new Label { Text = "Buscar efeito:", Left = 14, Top = 14, Width = 92 };
            var txtSearch = new TextBox { Left = 108, Top = 11, Width = 230 };
            var cmbScope = new ComboBox { Left = 346, Top = 11, Width = 120, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbScope.Items.AddRange(new object[] { "Todos", "Vídeo FX", "Áudio FX", "Favoritos ★" });
            cmbScope.SelectedIndex = 0;

            var list = new ListBox { Left = 14, Top = 44, Width = 452, Height = 250 };
            var chkTrack = new CheckBox { Text = "Aplicar nas trilhas selecionadas (em vez dos eventos selecionados)", Left = 14, Top = 304, Width = 452 };

            var btnFav = new Button { Text = "★ Favoritar / Remover", Left = 14, Top = 342, Width = 155, Height = 30 };
            var btnApply = new Button { Text = "Aplicar efeito", DialogResult = DialogResult.OK, Left = 266, Top = 342, Width = 108, Height = 30 };
            var btnCancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Left = 380, Top = 342, Width = 86, Height = 30 };

            var visible = new List<FxEntry>();
            Action refresh = () =>
            {
                visible.Clear();
                list.Items.Clear();
                string q = (txtSearch.Text ?? "").Trim().ToLowerInvariant();
                int scope = cmbScope.SelectedIndex;
                foreach (var item in all)
                {
                    bool isFav = favorites.Contains(item.Node.UniqueID ?? item.Node.Name);
                    if (scope == 1 && !item.IsVideo) continue;
                    if (scope == 2 && item.IsVideo) continue;
                    if (scope == 3 && !isFav) continue;
                    if (q.Length > 0 && item.Label.ToLowerInvariant().IndexOf(q, StringComparison.Ordinal) < 0)
                        continue;
                    visible.Add(item);
                    list.Items.Add((isFav ? "★ " : "  ") + item.Label);
                }
                if (list.Items.Count > 0) list.SelectedIndex = 0;
            };

            txtSearch.TextChanged += (s, e) => refresh();
            cmbScope.SelectedIndexChanged += (s, e) => refresh();
            btnFav.Click += (s, e) =>
            {
                if (list.SelectedIndex < 0 || list.SelectedIndex >= visible.Count) return;
                string key = visible[list.SelectedIndex].Node.UniqueID ?? visible[list.SelectedIndex].Node.Name;
                if (!favorites.Remove(key)) favorites.Add(key);
                SaveFavorites(favorites);
                refresh();
            };

            refresh();
            form.Controls.AddRange(new Control[] { lblSearch, txtSearch, cmbScope, list, chkTrack, btnFav, btnApply, btnCancel });
            form.AcceptButton = btnApply;
            form.CancelButton = btnCancel;
            if (form.ShowDialog() != DialogResult.OK) return;
            if (list.SelectedIndex < 0 || list.SelectedIndex >= visible.Count) return;
            chosen = visible[list.SelectedIndex];
            applyToTrack = chkTrack.Checked;
        }

        if (chosen == null) return;
        int applied = 0;
        using (new UndoBlock("Paleta Rápida de FX: " + chosen.Node.Name))
        {
            if (applyToTrack)
            {
                foreach (Track tr in vegas.Project.Tracks)
                {
                    if (!tr.Selected) continue;
                    if (chosen.IsVideo && !(tr is VideoTrack)) continue;
                    if (!chosen.IsVideo && !(tr is AudioTrack)) continue;
                    tr.Effects.AddEffect(chosen.Node);
                    applied++;
                }
            }
            else
            {
                foreach (Track tr in vegas.Project.Tracks)
                {
                    foreach (TrackEvent ev in tr.Events)
                    {
                        if (!ev.Selected || ev.Locked) continue;
                        if (chosen.IsVideo && !ev.IsVideo()) continue;
                        if (!chosen.IsVideo && !ev.IsAudio()) continue;
                        ev.Effects.AddEffect(chosen.Node);
                        applied++;
                    }
                }
            }
        }

        if (applied == 0)
        {
            MessageBox.Show("Nenhum evento ou trilha compatível selecionado para aplicar \"" + chosen.Node.Name + "\".", "Paleta Rápida de FX", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private static void CollectPlugIns(PlugInNode root, bool isVideo, List<FxEntry> output)
    {
        if (root == null) return;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        CollectRecursive(root, isVideo, output, seen, 0);
        output.Sort((a, b) => string.Compare(a.Label, b.Label, StringComparison.OrdinalIgnoreCase));
    }

    private static void CollectRecursive(PlugInNode node, bool isVideo, List<FxEntry> output, HashSet<string> seen, int depth)
    {
        if (node == null || depth > 8) return;
        if (!node.IsContainer && !string.IsNullOrWhiteSpace(node.Name))
        {
            string key = (isVideo ? "V:" : "A:") + (string.IsNullOrEmpty(node.UniqueID) ? node.Name : node.UniqueID);
            if (seen.Add(key))
            {
                output.Add(new FxEntry
                {
                    Node = node,
                    IsVideo = isVideo,
                    Label = (isVideo ? "[Vídeo] " : "[Áudio] ") + node.Name
                });
            }
        }
        foreach (PlugInNode child in node)
            CollectRecursive(child, isVideo, output, seen, depth + 1);
    }

    private static string FavPath()
    {
        string dir = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        if (string.IsNullOrEmpty(dir)) dir = AppContext.BaseDirectory ?? ".";
        return Path.Combine(dir, "Neoveg", "quick_fx_console_favorites.txt");
    }

    private static HashSet<string> LoadFavorites()
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            string path = FavPath();
            if (File.Exists(path))
            {
                foreach (string line in File.ReadAllLines(path))
                {
                    string t = (line ?? "").Trim();
                    if (t.Length > 0) set.Add(t);
                }
            }
        }
        catch { }
        return set;
    }

    private static void SaveFavorites(HashSet<string> favs)
    {
        try
        {
            string path = FavPath();
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllLines(path, favs);
        }
        catch { }
    }
}
