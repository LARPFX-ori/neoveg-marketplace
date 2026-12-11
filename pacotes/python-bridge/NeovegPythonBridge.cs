// Neoveg Python Bridge — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class NeovegPythonBridge : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegPythonBridge");
        cmd.DisplayName = "Neoveg Python Bridge";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        string pyScript = null;
        using (var dlg = new OpenFileDialog())
        {
            dlg.Filter = "Scripts Python (*.py)|*.py|Todos (*.*)|*.*";
            if (dlg.ShowDialog() != DialogResult.OK) return;
            pyScript = dlg.FileName;
        }
        if (string.IsNullOrEmpty(pyScript) || !File.Exists(pyScript)) return;
        string metaFile = Path.Combine(Path.GetTempPath(), "neoveg_project_meta.json");
        var sb = new StringBuilder();
        sb.Append("{");
        sb.AppendFormat("\"filePath\":\"{0}\",", (vegas.Project.FilePath ?? "").Replace("\\", "\\\\").Replace("\"", "\\\""));
        sb.AppendFormat("\"lengthMs\":{0:0},", vegas.Project.Length.ToMilliseconds());
        sb.AppendFormat("\"tracks\":{0},\"markers\":{1},\"regions\":{2}",
            vegas.Project.Tracks.Count, vegas.Project.Markers.Count, vegas.Project.Regions.Count);
        sb.Append("}");
        File.WriteAllText(metaFile, sb.ToString(), new UTF8Encoding(false));

        try
        {
            var psi = new ProcessStartInfo("python", string.Format("\"{0}\"", pyScript))
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            psi.EnvironmentVariables["NEOVEG_PROJECT_JSON"] = metaFile;
            using (var proc = Process.Start(psi))
            {
                if (proc == null) { vegas.ShowMessage("Neoveg Python Bridge: 'python' não encontrado no PATH."); return; }
                string stdout = proc.StandardOutput.ReadToEnd();
                string stderr = proc.StandardError.ReadToEnd();
                proc.WaitForExit();
                string summary = proc.ExitCode == 0
                    ? (string.IsNullOrWhiteSpace(stdout) ? "Script Python concluído com sucesso." : stdout.Trim())
                    : ("Erro (código " + proc.ExitCode + "): " + stderr.Trim());
                vegas.ShowMessage("Python Bridge: " + summary);
            }
        }
        catch (Exception ex)
        {
            vegas.ShowMessage("Neoveg Python Bridge: falha ao executar python (" + ex.Message + ").");
        }
    }
}
