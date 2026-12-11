// Inventário de Extensões e Scripts — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.
// Inspiração conceitual: VP Extension Manager (RatinFX).

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class PackageInventoryManager : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegPackageInventoryManager");
        cmd.DisplayName = "Inventário de Extensões e Scripts";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        string baseDir = ResolveDataRoot();
        string extDir = Path.Combine(baseDir, "extensions");
        string scriptDir = Path.Combine(baseDir, "scripts");
        var entries = ScanAll(extDir, scriptDir);

        using (var form = new Form())
        {
            form.Text = "Inventário de Extensões e Scripts — Neoveg";
            form.ClientSize = new Size(560, 380);
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.StartPosition = FormStartPosition.CenterScreen;
            form.MaximizeBox = false;

            var lblRoot = new Label { Text = "Pasta base: " + baseDir, Left = 14, Top = 12, Width = 530 };
            var lblFilter = new Label { Text = "Filtrar:", Left = 14, Top = 40, Width = 55 };
            var txtFilter = new TextBox { Left = 72, Top = 37, Width = 310 };
            var cmbType = new ComboBox { Left = 392, Top = 37, Width = 152, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbType.Items.AddRange(new object[] { "Todos", "Extensões", "Scripts" });
            cmbType.SelectedIndex = 0;

            var list = new ListBox { Left = 14, Top = 70, Width = 530, Height = 230 };
            var lblStats = new Label { Left = 14, Top = 308, Width = 530, Text = "" };

            Action refresh = () =>
            {
                list.Items.Clear();
                string q = (txtFilter.Text ?? "").Trim().ToLowerInvariant();
                int mode = cmbType.SelectedIndex;
                int shown = 0;
                foreach (var item in entries)
                {
                    if (mode == 1 && !item.IsExtension) continue;
                    if (mode == 2 && item.IsExtension) continue;
                    if (q.Length > 0 && item.Display.ToLowerInvariant().IndexOf(q, StringComparison.Ordinal) < 0)
                        continue;
                    list.Items.Add(item.Display);
                    shown++;
                }
                lblStats.Text = string.Format("Exibindo {0} de {1} pacote(s) locais. Use Ferramentas > Gerenciador de Extensões e Scripts para instalar/atualizar.", shown, entries.Count);
            };

            txtFilter.TextChanged += (s, e) => refresh();
            cmbType.SelectedIndexChanged += (s, e) => refresh();
            refresh();

            var btnExport = new Button { Text = "Exportar relatório (.txt)", Left = 14, Top = 336, Width = 180, Height = 30 };
            var btnClose = new Button { Text = "Fechar", DialogResult = DialogResult.OK, Left = 448, Top = 336, Width = 96, Height = 30 };

            btnExport.Click += (s, e) =>
            {
                try
                {
                    string outPath = Path.Combine(baseDir, "inventario_extensoes_scripts.txt");
                    var sb = new StringBuilder();
                    sb.AppendLine("Inventário de Extensões e Scripts do Neoveg");
                    sb.AppendLine("Gerado em (UTC): " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"));
                    sb.AppendLine("Pasta base: " + baseDir);
                    sb.AppendLine();
                    foreach (var item in entries)
                        sb.AppendLine(item.Display + "  ->  " + item.FullPath);
                    File.WriteAllText(outPath, sb.ToString(), Encoding.UTF8);
                    MessageBox.Show("Relatório salvo em:\n" + outPath, "Inventário", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Erro ao salvar relatório: " + ex.Message, "Inventário", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };

            form.Controls.AddRange(new Control[] { lblRoot, lblFilter, txtFilter, cmbType, list, lblStats, btnExport, btnClose });
            form.AcceptButton = btnClose;
            form.ShowDialog();
        }
    }

    private sealed class ItemInfo
    {
        public bool IsExtension;
        public string Display;
        public string FullPath;
    }

    private static string ResolveDataRoot()
    {
        string exeDir = AppContext.BaseDirectory ?? ".";
        if (Directory.Exists(Path.Combine(exeDir, "extensions")) || Directory.Exists(Path.Combine(exeDir, "scripts")))
            return exeDir;
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        if (!string.IsNullOrEmpty(appData))
        {
            string candidate = Path.Combine(appData, "Neoveg");
            if (Directory.Exists(candidate)) return candidate;
        }
        return exeDir;
    }

    private static List<ItemInfo> ScanAll(string extDir, string scriptDir)
    {
        var result = new List<ItemInfo>();
        if (Directory.Exists(extDir))
        {
            foreach (string dir in Directory.GetDirectories(extDir))
            {
                string name = Path.GetFileName(dir);
                bool hasExtJson = File.Exists(Path.Combine(dir, "extensao.json"));
                bool hasPkgJson = File.Exists(Path.Combine(dir, "pacote.json"));
                string status = hasExtJson ? "OK (extensao.json)" : "Sem extensao.json";
                if (hasPkgJson) status += " + pacote.json";
                result.Add(new ItemInfo
                {
                    IsExtension = true,
                    Display = string.Format("[Extensão] {0} — {1}", name, status),
                    FullPath = dir
                });
            }
            foreach (string dll in Directory.GetFiles(extDir, "*.dll"))
            {
                result.Add(new ItemInfo
                {
                    IsExtension = true,
                    Display = "[Extensão DLL] " + Path.GetFileName(dll),
                    FullPath = dll
                });
            }
        }
        if (Directory.Exists(scriptDir))
        {
            foreach (string file in Directory.GetFiles(scriptDir, "*.cs", SearchOption.AllDirectories))
            {
                result.Add(new ItemInfo
                {
                    IsExtension = false,
                    Display = "[Script C#] " + Path.GetFileName(file),
                    FullPath = file
                });
            }
            foreach (string file in Directory.GetFiles(scriptDir, "*.py", SearchOption.AllDirectories))
            {
                result.Add(new ItemInfo
                {
                    IsExtension = false,
                    Display = "[Script Py] " + Path.GetFileName(file),
                    FullPath = file
                });
            }
        }
        result.Sort((a, b) => string.Compare(a.Display, b.Display, StringComparison.OrdinalIgnoreCase));
        return result;
    }
}
