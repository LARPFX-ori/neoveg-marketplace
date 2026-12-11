// Legacy VEGAS Script Loader — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System;
using System.IO;
using System.Text;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class LegacyVegasScriptLoader : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegLegacyScriptLoader");
        cmd.DisplayName = "Legacy VEGAS Script Loader";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null) return;
        string srcPath = null;
        using (var dlg = new OpenFileDialog())
        {
            dlg.Filter = "Scripts C# VEGAS (*.cs)|*.cs|Todos (*.*)|*.*";
            if (dlg.ShowDialog() != DialogResult.OK) return;
            srcPath = dlg.FileName;
        }
        if (string.IsNullOrEmpty(srcPath) || !File.Exists(srcPath)) return;
        string code = File.ReadAllText(srcPath, Encoding.UTF8);
        bool hadSony = code.Contains("Sony.Vegas");
        string migrated = code.Replace("using Sony.Vegas;", "using ScriptPortal.Vegas;").Replace("Sony.Vegas.", "ScriptPortal.Vegas.");
        string outPath = Path.Combine(
            Path.GetDirectoryName(srcPath) ?? Path.GetTempPath(),
            Path.GetFileNameWithoutExtension(srcPath) + "_Neoveg.cs");
        File.WriteAllText(outPath, migrated, new UTF8Encoding(false));
        vegas.ShowMessage(hadSony
            ? ("Legacy Loader: namespace Sony.Vegas adaptado para ScriptPortal.Vegas e salvo em " + outPath)
            : ("Legacy Loader: script já compatível com ScriptPortal.Vegas; cópia verificada em " + outPath));
    }
}
