// Neoveg Java (Java 25 LTS) — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.
// Executa scripts Java (.java direto via JEP 330/458/512 e .jar) com ponte
// bidirecional de timeline (leitura JSON + ações atômicas em UndoBlock).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class NeovegJava : ICustomCommandModule
{
    private const int RecommendedJavaMajor = 25;
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmdRun = new CustomCommand(CommandCategory.Tools, "NeovegJavaRunScript");
        cmdRun.DisplayName = "Neoveg Java: Executar script (.java / .jar)...";
        cmdRun.Invoked += (s, e) => RunDialog();

        var cmdTemplate = new CustomCommand(CommandCategory.Tools, "NeovegJavaCreateTemplate");
        cmdTemplate.DisplayName = "Neoveg Java: Criar modelo Java 25 LTS...";
        cmdTemplate.Invoked += (s, e) => CreateTemplate();

        var cmdDiag = new CustomCommand(CommandCategory.Tools, "NeovegJavaDiagnoseJdk");
        cmdDiag.DisplayName = "Neoveg Java: Diagnosticar JDK (Java 25 LTS)";
        cmdDiag.Invoked += (s, e) => DiagnoseJdk();

        return new CustomCommand[] { cmdRun, cmdTemplate, cmdDiag };
    }

    private sealed class JdkInfo
    {
        public string JavaExe = "";
        public string JavacExe = "";
        public int MajorVersion;
        public string VersionText = "";
        public string SourceLabel = "";
    }

    private void RunDialog()
    {
        if (vegas == null || vegas.Project == null) return;

        JdkInfo jdk = DetectBestJdk();
        string scriptPath = "";
        string extraArgs = "";
        bool enablePreview = false;

        using (var form = new Form())
        {
            form.Text = "Neoveg Java — Executar Script (Java 25 LTS)";
            form.ClientSize = new Size(540, 265);
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.StartPosition = FormStartPosition.CenterScreen;
            form.MaximizeBox = false;

            string jdkStatus = string.IsNullOrEmpty(jdk.JavaExe)
                ? "JDK não encontrado. Instale o OpenJDK / Eclipse Temurin 25 LTS e defina JAVA_HOME ou PATH."
                : string.Format(
                    "JDK detectado: Java {0}{1} ({2})",
                    jdk.MajorVersion > 0 ? jdk.MajorVersion.ToString(CultureInfo.InvariantCulture) : "?",
                    jdk.MajorVersion >= RecommendedJavaMajor ? " LTS (recomendado)" : " (recomendado: Java 25 LTS)",
                    jdk.JavaExe);

            var lblJdk = new Label { Text = jdkStatus, Left = 14, Top = 12, Width = 512, Height = 34 };
            var lblFile = new Label { Text = "Arquivo (.java ou .jar):", Left = 14, Top = 54, Width = 155 };
            var txtFile = new TextBox { Left = 14, Top = 76, Width = 415 };
            var btnBrowse = new Button { Text = "Procurar...", Left = 436, Top = 74, Width = 90, Height = 26 };

            btnBrowse.Click += (s, e) =>
            {
                using (var dlg = new OpenFileDialog())
                {
                    dlg.Filter = "Scripts Java (*.java;*.jar)|*.java;*.jar|Código-fonte Java (*.java)|*.java|Pacote JAR (*.jar)|*.jar|Todos (*.*)|*.*";
                    if (dlg.ShowDialog() == DialogResult.OK)
                        txtFile.Text = dlg.FileName;
                }
            };

            var lblArgs = new Label { Text = "Argumentos opcionais passados ao script:", Left = 14, Top = 112, Width = 300 };
            var txtArgs = new TextBox { Left = 14, Top = 134, Width = 512 };

            var chkPreview = new CheckBox
            {
                Text = "Habilitar recursos preview da JVM (--enable-preview)",
                Left = 14,
                Top = 172,
                Width = 420
            };

            var btnRun = new Button { Text = "Executar script", DialogResult = DialogResult.OK, Left = 312, Top = 216, Width = 122, Height = 32 };
            var btnCancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Left = 440, Top = 216, Width = 86, Height = 32 };

            form.Controls.AddRange(new Control[] { lblJdk, lblFile, txtFile, btnBrowse, lblArgs, txtArgs, chkPreview, btnRun, btnCancel });
            form.AcceptButton = btnRun;
            form.CancelButton = btnCancel;
            if (form.ShowDialog() != DialogResult.OK) return;

            scriptPath = (txtFile.Text ?? "").Trim().Trim('"');
            extraArgs = (txtArgs.Text ?? "").Trim();
            enablePreview = chkPreview.Checked;
        }

        if (string.IsNullOrEmpty(jdk.JavaExe))
        {
            MessageBox.Show(
                "Nenhum JDK foi encontrado.\n\nInstale o Eclipse Temurin / OpenJDK 25 LTS (https://adoptium.net) e garanta que 'java' esteja no PATH ou defina NEOVEG_JAVA_HOME / JAVA_HOME.",
                "Neoveg Java",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        if (string.IsNullOrEmpty(scriptPath) || !File.Exists(scriptPath))
        {
            MessageBox.Show("Selecione um arquivo .java ou .jar existente.", "Neoveg Java", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        ExecuteJavaScript(jdk, scriptPath, extraArgs, enablePreview);
    }

    private void ExecuteJavaScript(JdkInfo jdk, string scriptPath, string extraArgs, bool enablePreview)
    {
        string tempRoot = Path.Combine(Path.GetTempPath(), "neoveg_java_run_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempRoot);
        string metaFile = Path.Combine(tempRoot, "project.json");
        string actionsFile = Path.Combine(tempRoot, "actions.tsv");

        try
        {
            File.WriteAllText(metaFile, BuildProjectSnapshotJson(vegas), new UTF8Encoding(false));
            File.WriteAllText(actionsFile, "", new UTF8Encoding(false));

            string sdkDir = EnsureCompiledSdkCache(jdk);
            bool isJar = scriptPath.EndsWith(".jar", StringComparison.OrdinalIgnoreCase);

            var argList = new StringBuilder();
            argList.Append("-Dfile.encoding=UTF-8 ");
            if (enablePreview) argList.Append("--enable-preview ");

            if (isJar)
            {
                argList.Append("-jar ").Append(QuoteArg(scriptPath));
            }
            else
            {
                if (!string.IsNullOrEmpty(sdkDir))
                    argList.Append("-cp ").Append(QuoteArg(sdkDir)).Append(' ');

                if (jdk.MajorVersion >= RecommendedJavaMajor)
                    argList.Append("--source 25 ");
                else if (jdk.MajorVersion >= 21)
                    argList.Append("--source ").Append(jdk.MajorVersion.ToString(CultureInfo.InvariantCulture)).Append(' ');

                argList.Append(QuoteArg(scriptPath));
            }

            if (!string.IsNullOrWhiteSpace(extraArgs))
                argList.Append(' ').Append(extraArgs);

            var psi = new ProcessStartInfo(jdk.JavaExe, argList.ToString())
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                WorkingDirectory = Path.GetDirectoryName(scriptPath) ?? tempRoot
            };
            psi.EnvironmentVariables["NEOVEG_PROJECT_JSON"] = metaFile;
            psi.EnvironmentVariables["NEOVEG_ACTIONS_FILE"] = actionsFile;
            psi.EnvironmentVariables["NEOVEG_JAVA_MAJOR"] = jdk.MajorVersion.ToString(CultureInfo.InvariantCulture);
            psi.EnvironmentVariables["NEOVEG_SDK_DIR"] = sdkDir ?? "";
            psi.EnvironmentVariables["NEOVEG_SCRIPT_PATH"] = scriptPath;

            string stdout = "";
            string stderr = "";
            int exitCode = -1;

            using (var proc = Process.Start(psi))
            {
                if (proc == null)
                {
                    MessageBox.Show("Não foi possível iniciar o processo Java: " + jdk.JavaExe, "Neoveg Java", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                stdout = proc.StandardOutput.ReadToEnd();
                stderr = proc.StandardError.ReadToEnd();
                proc.WaitForExit();
                exitCode = proc.ExitCode;
            }

            if (exitCode != 0)
            {
                string errText = string.Format(
                    "Script Java terminou com código {0}.\n\nSTDERR:\n{1}\n\nSTDOUT:\n{2}",
                    exitCode,
                    string.IsNullOrWhiteSpace(stderr) ? "(vazio)" : stderr.Trim(),
                    string.IsNullOrWhiteSpace(stdout) ? "(vazio)" : stdout.Trim());
                ShowScrollableText("Neoveg Java — Erro na execução", errText);
                return;
            }

            var messages = new List<string>();
            int applied = ApplyActions(actionsFile, messages);

            var report = new StringBuilder();
            if (applied > 0)
                report.AppendLine(string.Format("Ações aplicadas na timeline: {0}", applied));
            foreach (string msg in messages)
                report.AppendLine(msg);
            if (!string.IsNullOrWhiteSpace(stdout))
            {
                if (report.Length > 0) report.AppendLine();
                report.AppendLine("Saída do script (stdout):");
                report.AppendLine(stdout.Trim());
            }

            if (report.Length == 0)
                report.Append("Script Java concluído com sucesso.");

            if (report.Length > 260)
                ShowScrollableText("Neoveg Java — Resultado", report.ToString());
            else
                MessageBox.Show(report.ToString(), "Neoveg Java", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Falha ao executar script Java: " + ex.Message, "Neoveg Java", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            try { if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true); } catch { }
        }
    }

    private void CreateTemplate()
    {
        string targetDir = "";
        using (var dlg = new FolderBrowserDialog())
        {
            dlg.Description = "Escolha a pasta para criar o modelo de script Java 25 LTS (NeovegSdk.java + ExemploNeovegJava25.java)";
            if (dlg.ShowDialog() != DialogResult.OK) return;
            targetDir = dlg.SelectedPath;
        }
        if (string.IsNullOrEmpty(targetDir)) return;

        try
        {
            Directory.CreateDirectory(targetDir);
            string sdkPath = Path.Combine(targetDir, "NeovegSdk.java");
            string examplePath = Path.Combine(targetDir, "ExemploNeovegJava25.java");
            var utf8NoBom = new UTF8Encoding(false);
            File.WriteAllText(sdkPath, JavaSdkSource, utf8NoBom);
            File.WriteAllText(examplePath, Java25ExampleSource, utf8NoBom);

            MessageBox.Show(
                "Arquivos criados com sucesso:\n- " + sdkPath + "\n- " + examplePath +
                "\n\nExecute 'ExemploNeovegJava25.java' pelo menu Ferramentas > Extensões > Neoveg Java: Executar script (.java / .jar)...",
                "Neoveg Java (Java 25 LTS)",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Erro ao criar modelo Java 25 LTS: " + ex.Message, "Neoveg Java", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void DiagnoseJdk()
    {
        JdkInfo jdk = DetectBestJdk();
        var sb = new StringBuilder();
        sb.AppendLine("Diagnóstico do Neoveg Java (alvo recomendado: OpenJDK / Eclipse Temurin 25 LTS)");
        sb.AppendLine();
        if (string.IsNullOrEmpty(jdk.JavaExe))
        {
            sb.AppendLine("Status: NENHUM JDK ENCONTRADO");
            sb.AppendLine();
            sb.AppendLine("Como instalar:");
            sb.AppendLine("1. Baixe o Eclipse Temurin 25 LTS (OpenJDK 25) em https://adoptium.net");
            sb.AppendLine("2. Marque a opção para adicionar ao PATH e definir JAVA_HOME.");
            sb.AppendLine("3. Opcionalmente defina a variável de ambiente NEOVEG_JAVA_HOME apontando para a pasta do JDK 25.");
        }
        else
        {
            sb.AppendLine("Origem da detecção: " + jdk.SourceLabel);
            sb.AppendLine("Executável java:    " + jdk.JavaExe);
            sb.AppendLine("Compilador javac:   " + (string.IsNullOrEmpty(jdk.JavacExe) ? "(não encontrado — JRE apenas)" : jdk.JavacExe));
            sb.AppendLine("Versão principal:   Java " + jdk.MajorVersion.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("Compatibilidade:    " + (jdk.MajorVersion >= RecommendedJavaMajor
                ? "Ótima — Java 25 LTS+ com suporte completo a JEP 512 (arquivos compactos) e JEP 458."
                : "Parcial — scripts Java tradicionais funcionam, mas recomenda-se atualizar para Java 25 LTS."));
            sb.AppendLine();
            sb.AppendLine("Saída de 'java -version':");
            sb.AppendLine(jdk.VersionText);
        }
        ShowScrollableText("Neoveg Java — Diagnóstico do JDK", sb.ToString());
    }

    private int ApplyActions(string actionsFile, List<string> messages)
    {
        if (!File.Exists(actionsFile)) return 0;
        string[] lines = File.ReadAllLines(actionsFile, Encoding.UTF8);
        int applied = 0;
        var inv = CultureInfo.InvariantCulture;

        using (new UndoBlock("Neoveg Java"))
        {
            foreach (string raw in lines)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                string[] parts = raw.Split('\t');
                string cmd = parts[0].Trim().ToUpperInvariant();

                if (cmd == "MESSAGE" && parts.Length >= 2)
                {
                    messages.Add(parts[1]);
                }
                else if (cmd == "ADD_MARKER" && parts.Length >= 3 &&
                         double.TryParse(parts[1], NumberStyles.Float, inv, out double mMs))
                {
                    vegas.Project.Markers.Add(new Marker(Timecode.FromMilliseconds(Math.Max(0.0, mMs)), parts[2]));
                    applied++;
                }
                else if (cmd == "ADD_REGION" && parts.Length >= 4 &&
                         double.TryParse(parts[1], NumberStyles.Float, inv, out double rStart) &&
                         double.TryParse(parts[2], NumberStyles.Float, inv, out double rLen))
                {
                    vegas.Project.Regions.Add(new Region(
                        Timecode.FromMilliseconds(Math.Max(0.0, rStart)),
                        Timecode.FromMilliseconds(Math.Max(1.0, rLen)),
                        parts[3]));
                    applied++;
                }
                else if (cmd == "SET_CURSOR" && parts.Length >= 2 &&
                         double.TryParse(parts[1], NumberStyles.Float, inv, out double cMs))
                {
                    vegas.Transport.CursorPosition = Timecode.FromMilliseconds(Math.Max(0.0, cMs));
                    applied++;
                }
                else if (cmd == "SET_SELECTION" && parts.Length >= 3 &&
                         double.TryParse(parts[1], NumberStyles.Float, inv, out double sStart) &&
                         double.TryParse(parts[2], NumberStyles.Float, inv, out double sLen))
                {
                    vegas.Transport.SelectionStart = Timecode.FromMilliseconds(Math.Max(0.0, sStart));
                    vegas.Transport.SelectionLength = Timecode.FromMilliseconds(Math.Max(0.0, sLen));
                    applied++;
                }
                else if (parts.Length >= 4 &&
                         int.TryParse(parts[1], NumberStyles.Integer, inv, out int trIdx) &&
                         int.TryParse(parts[2], NumberStyles.Integer, inv, out int evIdx))
                {
                    TrackEvent ev = FindEvent(vegas.Project, trIdx, evIdx);
                    if (ev == null || ev.Locked) continue;

                    if (cmd == "RENAME_EVENT")
                    {
                        ev.Name = parts[3];
                        applied++;
                    }
                    else if (cmd == "MOVE_EVENT" && double.TryParse(parts[3], NumberStyles.Float, inv, out double startMs))
                    {
                        ev.Start = Timecode.FromMilliseconds(Math.Max(0.0, startMs));
                        applied++;
                    }
                    else if (cmd == "RESIZE_EVENT" && double.TryParse(parts[3], NumberStyles.Float, inv, out double lenMs))
                    {
                        ev.Length = Timecode.FromMilliseconds(Math.Max(10.0, lenMs));
                        applied++;
                    }
                    else if (cmd == "SET_FADE" && parts.Length >= 5 &&
                             double.TryParse(parts[3], NumberStyles.Float, inv, out double fIn) &&
                             double.TryParse(parts[4], NumberStyles.Float, inv, out double fOut))
                    {
                        ev.FadeIn.Length = Timecode.FromMilliseconds(Math.Max(0.0, fIn));
                        ev.FadeOut.Length = Timecode.FromMilliseconds(Math.Max(0.0, fOut));
                        applied++;
                    }
                    else if (cmd == "SET_MUTE")
                    {
                        ev.Mute = parts[3] == "1" || parts[3].Equals("true", StringComparison.OrdinalIgnoreCase);
                        applied++;
                    }
                    else if (cmd == "SET_SELECT")
                    {
                        ev.Selected = parts[3] == "1" || parts[3].Equals("true", StringComparison.OrdinalIgnoreCase);
                        applied++;
                    }
                    else if (cmd == "SPLIT_EVENT" && double.TryParse(parts[3], NumberStyles.Float, inv, out double offMs))
                    {
                        if (offMs > 1.0 && offMs < ev.Length.ToMilliseconds() - 1.0)
                        {
                            ev.Split(Timecode.FromMilliseconds(offMs));
                            applied++;
                        }
                    }
                }
            }
        }
        return applied;
    }

    private static TrackEvent FindEvent(Project proj, int trackIdx, int eventIdx)
    {
        if (proj == null || trackIdx < 0 || trackIdx >= proj.Tracks.Count) return null;
        Track tr = proj.Tracks[trackIdx];
        if (eventIdx < 0 || eventIdx >= tr.Events.Count) return null;
        return tr.Events[eventIdx];
    }

    private static string EnsureCompiledSdkCache(JdkInfo jdk)
    {
        if (string.IsNullOrEmpty(jdk.JavacExe)) return "";
        string cacheDir = Path.Combine(
            Path.GetTempPath(),
            "neoveg_java_sdk_v1_jdk" + jdk.MajorVersion.ToString(CultureInfo.InvariantCulture));
        string classFile = Path.Combine(cacheDir, "NeovegSdk.class");
        if (File.Exists(classFile)) return cacheDir;

        try
        {
            Directory.CreateDirectory(cacheDir);
            string srcFile = Path.Combine(cacheDir, "NeovegSdk.java");
            File.WriteAllText(srcFile, JavaSdkSource, new UTF8Encoding(false));

            var psi = new ProcessStartInfo(jdk.JavacExe, "-encoding UTF-8 -d " + QuoteArg(cacheDir) + " " + QuoteArg(srcFile))
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using (var proc = Process.Start(psi))
            {
                if (proc == null) return "";
                proc.StandardOutput.ReadToEnd();
                proc.StandardError.ReadToEnd();
                proc.WaitForExit();
                return proc.ExitCode == 0 && File.Exists(classFile) ? cacheDir : "";
            }
        }
        catch
        {
            return "";
        }
    }

    private static JdkInfo DetectBestJdk()
    {
        var candidates = new List<KeyValuePair<string, string>>();
        string exeName = Path.DirectorySeparatorChar == '\\' ? "java.exe" : "java";

        string envCustom = Environment.GetEnvironmentVariable("NEOVEG_JAVA_HOME");
        if (!string.IsNullOrWhiteSpace(envCustom))
            AddHomeCandidate(candidates, envCustom, "NEOVEG_JAVA_HOME", exeName);

        string envJavaHome = Environment.GetEnvironmentVariable("JAVA_HOME");
        if (!string.IsNullOrWhiteSpace(envJavaHome))
            AddHomeCandidate(candidates, envJavaHome, "JAVA_HOME", exeName);

        string[] scanRoots = Path.DirectorySeparatorChar == '\\'
            ? new[]
            {
                @"C:\Program Files\Eclipse Adoptium",
                @"C:\Program Files\Java",
                @"C:\Program Files\Microsoft",
                @"C:\Program Files\Zulu",
                @"C:\Program Files\Amazon Corretto",
                @"C:\Program Files\BellSoft"
            }
            : new[]
            {
                "/usr/lib/jvm",
                "/Library/Java/JavaVirtualMachines"
            };

        foreach (string root in scanRoots)
        {
            if (!Directory.Exists(root)) continue;
            try
            {
                foreach (string dir in Directory.GetDirectories(root))
                {
                    AddHomeCandidate(candidates, dir, "Instalação do sistema", exeName);
                    string macHome = Path.Combine(dir, "Contents", "Home");
                    if (Directory.Exists(macHome))
                        AddHomeCandidate(candidates, macHome, "Instalação macOS", exeName);
                }
            }
            catch { }
        }

        candidates.Add(new KeyValuePair<string, string>(exeName, "PATH"));

        JdkInfo best = new JdkInfo();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var cand in candidates)
        {
            if (!seen.Add(cand.Key)) continue;
            JdkInfo probed = ProbeJava(cand.Key, cand.Value);
            if (probed == null) continue;
            if (cand.Value == "NEOVEG_JAVA_HOME") return probed;
            if (IsBetterJdk(probed, best)) best = probed;
        }
        return best;
    }

    private static bool IsBetterJdk(JdkInfo candidate, JdkInfo currentBest)
    {
        if (string.IsNullOrEmpty(currentBest.JavaExe)) return true;
        bool cHasJavac = !string.IsNullOrEmpty(candidate.JavacExe);
        bool bHasJavac = !string.IsNullOrEmpty(currentBest.JavacExe);
        if (cHasJavac != bHasJavac) return cHasJavac;
        if (candidate.MajorVersion == RecommendedJavaMajor && currentBest.MajorVersion != RecommendedJavaMajor)
            return true;
        if (currentBest.MajorVersion == RecommendedJavaMajor && candidate.MajorVersion != RecommendedJavaMajor)
            return false;
        return candidate.MajorVersion > currentBest.MajorVersion;
    }

    private static void AddHomeCandidate(List<KeyValuePair<string, string>> list, string home, string label, string exeName)
    {
        string javaPath = Path.Combine(home.Trim().Trim('"'), "bin", exeName);
        if (File.Exists(javaPath))
            list.Add(new KeyValuePair<string, string>(javaPath, label));
    }

    private static JdkInfo ProbeJava(string javaExe, string label)
    {
        try
        {
            var psi = new ProcessStartInfo(javaExe, "-version")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using (var proc = Process.Start(psi))
            {
                if (proc == null) return null;
                string err = proc.StandardError.ReadToEnd();
                string outp = proc.StandardOutput.ReadToEnd();
                proc.WaitForExit();
                if (proc.ExitCode != 0) return null;

                string text = (string.IsNullOrWhiteSpace(err) ? outp : err).Trim();
                int major = ParseJavaMajor(text);
                string javacName = Path.DirectorySeparatorChar == '\\' ? "javac.exe" : "javac";
                string javac = "";
                if (Path.IsPathRooted(javaExe))
                {
                    string sibling = Path.Combine(Path.GetDirectoryName(javaExe) ?? "", javacName);
                    if (File.Exists(sibling)) javac = sibling;
                }
                else
                {
                    javac = ProbeCommandExists(javacName) ? javacName : "";
                }

                return new JdkInfo
                {
                    JavaExe = javaExe,
                    JavacExe = javac,
                    MajorVersion = major,
                    VersionText = text,
                    SourceLabel = label
                };
            }
        }
        catch
        {
            return null;
        }
    }

    private static bool ProbeCommandExists(string cmd)
    {
        try
        {
            var psi = new ProcessStartInfo(cmd, "-version")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using (var p = Process.Start(psi))
            {
                if (p == null) return false;
                p.StandardOutput.ReadToEnd();
                p.StandardError.ReadToEnd();
                p.WaitForExit();
                return p.ExitCode == 0;
            }
        }
        catch
        {
            return false;
        }
    }

    private static int ParseJavaMajor(string versionOutput)
    {
        Match m = Regex.Match(versionOutput ?? "", "version\\s+\"(\\d+)(?:\\.(\\d+))?");
        if (!m.Success) return 0;
        if (!int.TryParse(m.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int first))
            return 0;
        if (first == 1 && m.Groups[2].Success &&
            int.TryParse(m.Groups[2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int legacy))
            return legacy;
        return first;
    }

    private static string BuildProjectSnapshotJson(Vegas v)
    {
        var inv = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        Project p = v.Project;
        sb.Append('{');
        sb.Append("\"filePath\":\"").Append(EscapeJson(p.FilePath ?? "")).Append("\",");
        sb.AppendFormat(inv, "\"fps\":{0:0.###},\"width\":{1},\"height\":{2},\"sampleRate\":{3},",
            p.Video.FrameRate, p.Video.Width, p.Video.Height, p.Audio.SampleRate);
        sb.AppendFormat(inv, "\"lengthMs\":{0:0.###},\"cursorMs\":{1:0.###},\"selectionStartMs\":{2:0.###},\"selectionLengthMs\":{3:0.###},",
            p.Length.ToMilliseconds(),
            v.Transport.CursorPosition.ToMilliseconds(),
            v.Transport.SelectionStart.ToMilliseconds(),
            v.Transport.SelectionLength.ToMilliseconds());

        sb.Append("\"tracks\":[");
        for (int ti = 0; ti < p.Tracks.Count; ti++)
        {
            if (ti > 0) sb.Append(',');
            Track tr = p.Tracks[ti];
            sb.Append('{');
            sb.AppendFormat(inv, "\"index\":{0},\"type\":\"{1}\",\"name\":\"{2}\",\"mute\":{3},\"solo\":{4},\"selected\":{5},\"events\":[",
                ti,
                tr.IsVideo() ? "video" : "audio",
                EscapeJson(tr.Name ?? ""),
                tr.Mute ? "true" : "false",
                tr.Solo ? "true" : "false",
                tr.Selected ? "true" : "false");

            for (int ei = 0; ei < tr.Events.Count; ei++)
            {
                if (ei > 0) sb.Append(',');
                TrackEvent ev = tr.Events[ei];
                string mediaPath = ev.ActiveTake != null ? ev.ActiveTake.MediaPath : "";
                sb.Append('{');
                sb.AppendFormat(inv, "\"index\":{0},\"name\":\"{1}\",\"startMs\":{2:0.###},\"lengthMs\":{3:0.###},\"fadeInMs\":{4:0.###},\"fadeOutMs\":{5:0.###},\"mute\":{6},\"locked\":{7},\"selected\":{8},\"mediaPath\":\"{9}\"",
                    ei,
                    EscapeJson(ev.Name ?? ""),
                    ev.Start.ToMilliseconds(),
                    ev.Length.ToMilliseconds(),
                    ev.FadeIn.Length.ToMilliseconds(),
                    ev.FadeOut.Length.ToMilliseconds(),
                    ev.Mute ? "true" : "false",
                    ev.Locked ? "true" : "false",
                    ev.Selected ? "true" : "false",
                    EscapeJson(mediaPath));
                sb.Append('}');
            }
            sb.Append("]}");
        }
        sb.Append("],\"markers\":[");
        for (int mi = 0; mi < p.Markers.Count; mi++)
        {
            if (mi > 0) sb.Append(',');
            Marker m = p.Markers[mi];
            sb.AppendFormat(inv, "{{\"positionMs\":{0:0.###},\"label\":\"{1}\"}}",
                m.Position.ToMilliseconds(), EscapeJson(m.Label ?? ""));
        }
        sb.Append("],\"regions\":[");
        for (int ri = 0; ri < p.Regions.Count; ri++)
        {
            if (ri > 0) sb.Append(',');
            Region r = p.Regions[ri];
            sb.AppendFormat(inv, "{{\"positionMs\":{0:0.###},\"lengthMs\":{1:0.###},\"label\":\"{2}\"}}",
                r.Position.ToMilliseconds(), r.Length.ToMilliseconds(), EscapeJson(r.Label ?? ""));
        }
        sb.Append("]}");
        return sb.ToString();
    }

    private static string EscapeJson(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t");
    }

    private static string QuoteArg(string value)
    {
        return "\"" + (value ?? "").Replace("\"", "\\\"") + "\"";
    }

    private static void ShowScrollableText(string title, string body)
    {
        using (var form = new Form())
        {
            form.Text = title;
            form.ClientSize = new Size(560, 360);
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.StartPosition = FormStartPosition.CenterScreen;
            form.MaximizeBox = false;

            var txt = new TextBox
            {
                Left = 14,
                Top = 14,
                Width = 530,
                Height = 290,
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                Text = body ?? ""
            };
            var ok = new Button { Text = "Fechar", DialogResult = DialogResult.OK, Left = 454, Top = 316, Width = 90, Height = 30 };
            form.Controls.AddRange(new Control[] { txt, ok });
            form.AcceptButton = ok;
            form.ShowDialog();
        }
    }

    private const string JavaSdkSource = @"// NeovegSdk.java — SDK oficial em sala limpa para scripts Java 25 LTS no Neoveg.
// Licença: MIT. Sem dependências externas.

import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.ArrayList;
import java.util.List;
import java.util.Locale;

public final class NeovegSdk {
    private final String rawJson;
    private final Path actionsFile;
    private final List<String> pendingActions = new ArrayList<>();

    private NeovegSdk(String rawJson, Path actionsFile) {
        this.rawJson = rawJson;
        this.actionsFile = actionsFile;
    }

    public static NeovegSdk connect() throws IOException {
        String jsonPath = System.getenv(""NEOVEG_PROJECT_JSON"");
        String actPath = System.getenv(""NEOVEG_ACTIONS_FILE"");
        if (jsonPath == null || jsonPath.isBlank() || actPath == null || actPath.isBlank()) {
            throw new IllegalStateException(""Execute este script dentro do Neoveg (Ferramentas > Extensões > Neoveg Java)."");
        }
        String json = Files.readString(Path.of(jsonPath), StandardCharsets.UTF_8);
        return new NeovegSdk(json, Path.of(actPath));
    }

    public String rawProjectJson() { return rawJson; }
    public String filePath() { return readString(""filePath""); }
    public double fps() { return readNumber(""fps"", 30.0); }
    public int width() { return (int) Math.round(readNumber(""width"", 1920.0)); }
    public int height() { return (int) Math.round(readNumber(""height"", 1080.0)); }
    public double lengthMs() { return readNumber(""lengthMs"", 0.0); }
    public double cursorMs() { return readNumber(""cursorMs"", 0.0); }
    public double selectionStartMs() { return readNumber(""selectionStartMs"", 0.0); }
    public double selectionLengthMs() { return readNumber(""selectionLengthMs"", 0.0); }

    public int trackCount() {
        String token = (char) 34 + ""events"" + (char) 34 + "":["";
        int count = 0;
        int idx = 0;
        while ((idx = rawJson.indexOf(token, idx)) >= 0) {
            count++;
            idx += token.length();
        }
        return count;
    }

    public void addMarker(double positionMs, String label) {
        pendingActions.add(String.format(Locale.ROOT, ""ADD_MARKER\t%.3f\t%s"", positionMs, clean(label)));
    }

    public void addRegion(double startMs, double lengthMs, String label) {
        pendingActions.add(String.format(Locale.ROOT, ""ADD_REGION\t%.3f\t%.3f\t%s"", startMs, lengthMs, clean(label)));
    }

    public void setCursor(double positionMs) {
        pendingActions.add(String.format(Locale.ROOT, ""SET_CURSOR\t%.3f"", positionMs));
    }

    public void setSelection(double startMs, double lengthMs) {
        pendingActions.add(String.format(Locale.ROOT, ""SET_SELECTION\t%.3f\t%.3f"", startMs, lengthMs));
    }

    public void renameEvent(int trackIndex, int eventIndex, String newName) {
        pendingActions.add(String.format(Locale.ROOT, ""RENAME_EVENT\t%d\t%d\t%s"", trackIndex, eventIndex, clean(newName)));
    }

    public void moveEvent(int trackIndex, int eventIndex, double startMs) {
        pendingActions.add(String.format(Locale.ROOT, ""MOVE_EVENT\t%d\t%d\t%.3f"", trackIndex, eventIndex, startMs));
    }

    public void resizeEvent(int trackIndex, int eventIndex, double lengthMs) {
        pendingActions.add(String.format(Locale.ROOT, ""RESIZE_EVENT\t%d\t%d\t%.3f"", trackIndex, eventIndex, lengthMs));
    }

    public void setFade(int trackIndex, int eventIndex, double fadeInMs, double fadeOutMs) {
        pendingActions.add(String.format(Locale.ROOT, ""SET_FADE\t%d\t%d\t%.3f\t%.3f"", trackIndex, eventIndex, fadeInMs, fadeOutMs));
    }

    public void setMute(int trackIndex, int eventIndex, boolean mute) {
        pendingActions.add(String.format(Locale.ROOT, ""SET_MUTE\t%d\t%d\t%d"", trackIndex, eventIndex, mute ? 1 : 0));
    }

    public void setSelected(int trackIndex, int eventIndex, boolean selected) {
        pendingActions.add(String.format(Locale.ROOT, ""SET_SELECT\t%d\t%d\t%d"", trackIndex, eventIndex, selected ? 1 : 0));
    }

    public void splitEvent(int trackIndex, int eventIndex, double offsetMs) {
        pendingActions.add(String.format(Locale.ROOT, ""SPLIT_EVENT\t%d\t%d\t%.3f"", trackIndex, eventIndex, offsetMs));
    }

    public void showMessage(String message) {
        pendingActions.add(""MESSAGE\t"" + clean(message));
    }

    public void commit() throws IOException {
        Files.write(actionsFile, pendingActions, StandardCharsets.UTF_8);
    }

    private String readString(String key) {
        String token = (char) 34 + key + (char) 34 + "":"" + (char) 34;
        int start = rawJson.indexOf(token);
        if (start < 0) return """";
        int i = start + token.length();
        StringBuilder sb = new StringBuilder();
        while (i < rawJson.length()) {
            char c = rawJson.charAt(i++);
            if (c == '\\' && i < rawJson.length()) {
                char next = rawJson.charAt(i++);
                if (next == 'n') sb.append('\n');
                else if (next == 'r') sb.append('\r');
                else if (next == 't') sb.append('\t');
                else sb.append(next);
            } else if (c == (char) 34) {
                break;
            } else {
                sb.append(c);
            }
        }
        return sb.toString();
    }

    private double readNumber(String key, double fallback) {
        String token = (char) 34 + key + (char) 34 + "":"";
        int start = rawJson.indexOf(token);
        if (start < 0) return fallback;
        int i = start + token.length();
        int end = i;
        while (end < rawJson.length()) {
            char c = rawJson.charAt(end);
            if ((c >= '0' && c <= '9') || c == '-' || c == '.') end++;
            else break;
        }
        if (end <= i) return fallback;
        try {
            return Double.parseDouble(rawJson.substring(i, end));
        } catch (NumberFormatException ex) {
            return fallback;
        }
    }

    private static String clean(String value) {
        return value == null ? """" : value.replace('\t', ' ').replace('\r', ' ').replace('\n', ' ');
    }
}
";

    private const string Java25ExampleSource = @"// ExemploNeovegJava25.java — Script de exemplo em Java 25 LTS (JEP 512: arquivo compacto).
// Execute no Neoveg via: Ferramentas > Extensões > Neoveg Java: Executar script (.java / .jar)...

void main() throws Exception {
    var nv = NeovegSdk.connect();
    double pos = nv.cursorMs();

    nv.addMarker(pos, ""Marcador Java 25 LTS"");
    nv.showMessage(
        ""Java "" + Runtime.version() +
        "" conectado ao Neoveg! Resolução: "" + nv.width() + ""x"" + nv.height() +
        "" @ "" + nv.fps() + "" fps | Trilhas: "" + nv.trackCount()
    );

    nv.commit();
}
";
}
