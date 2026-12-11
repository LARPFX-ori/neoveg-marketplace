// Estúdio Glitch & Datamosh — Script oficial do Neoveg (100% sala limpa, sem binários).
// Licença: MIT. Obra original em sala limpa.
// Inspiração conceitual: vegas-datamosh (delthas, licença MIT).

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class EntryPoint
{
    public void FromVegas(Vegas vegas)
    {
        if (vegas == null || vegas.Project == null) return;

        int mode = 0; // 0=Scramble, 1=Stutter Repeat, 2=Datamix Interleave, 3=Export FFmpeg recipe TXT
        int sliceFrames = 4;
        int seed = 42;
        bool useLoopSelection = false;

        using (var form = new Form())
        {
            form.Text = "Estúdio Glitch & Datamosh — Neoveg";
            form.ClientSize = new Size(430, 275);
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.StartPosition = FormStartPosition.CenterScreen;
            form.MaximizeBox = false;

            var lMode = new Label { Text = "Modo:", Left = 14, Top = 16, Width = 110 };
            var cmbMode = new ComboBox { Left = 130, Top = 13, Width = 282, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbMode.Items.AddRange(new object[]
            {
                "Scramble (embaralhar micro-fatias na timeline)",
                "Stutter Repeat (repetir micro-fatias em eco)",
                "Datamix A/B (intercalar fatias de eventos selecionados)",
                "Exportar roteiro TXT para FFmpeg local do usuário"
            });
            cmbMode.SelectedIndex = 0;

            var lSlice = new Label { Text = "Tamanho da fatia (quadros):", Left = 14, Top = 54, Width = 195 };
            var nSlice = new NumericUpDown { Left = 216, Top = 51, Width = 90, Minimum = 1, Maximum = 120, Value = sliceFrames };

            var lSeed = new Label { Text = "Semente aleatória (seed):", Left = 14, Top = 90, Width = 195 };
            var nSeed = new NumericUpDown { Left = 216, Top = 87, Width = 90, Minimum = 0, Maximum = 99999, Value = seed };

            var chkLoop = new CheckBox { Text = "Restringir cortes à região de seleção (Loop I/O) se ativa", Checked = true, Left = 14, Top = 128, Width = 395 };
            var lblNote = new Label
            {
                Text = "Nenhum binário externo (FFmpeg/Avidemux/Xvid) é incluído. Os modos 1–3 operam diretamente na timeline do Neoveg.",
                Left = 14,
                Top = 160,
                Width = 398,
                Height = 44
            };

            var ok = new Button { Text = "Executar", DialogResult = DialogResult.OK, Left = 214, Top = 224, Width = 104, Height = 30 };
            var cancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Left = 326, Top = 224, Width = 86, Height = 30 };

            form.Controls.AddRange(new Control[] { lMode, cmbMode, lSlice, nSlice, lSeed, nSeed, chkLoop, lblNote, ok, cancel });
            form.AcceptButton = ok;
            form.CancelButton = cancel;
            if (form.ShowDialog() != DialogResult.OK) return;

            mode = cmbMode.SelectedIndex;
            sliceFrames = (int)nSlice.Value;
            seed = (int)nSeed.Value;
            useLoopSelection = chkLoop.Checked;
        }

        if (mode == 3)
        {
            ExportFfmpegRecipe(vegas);
            return;
        }

        double fps = vegas.Project.Video.FrameRate > 0.0 ? vegas.Project.Video.FrameRate : 30.0;
        double sliceMs = Math.Max(10.0, sliceFrames * 1000.0 / fps);
        var rng = new Random(seed);
        int affected = 0;

        bool hasLoop = useLoopSelection && vegas.Transport.SelectionLength.ToMilliseconds() > sliceMs;
        double loopStart = vegas.Transport.SelectionStart.ToMilliseconds();
        double loopEnd = loopStart + vegas.Transport.SelectionLength.ToMilliseconds();

        using (new UndoBlock("Estúdio Glitch & Datamosh"))
        {
            foreach (Track tr in vegas.Project.Tracks)
            {
                var selected = new List<TrackEvent>();
                foreach (TrackEvent ev in tr.Events)
                {
                    if (ev.Selected && !ev.Locked) selected.Add(ev);
                }
                if (selected.Count == 0) continue;

                var slices = new List<TrackEvent>();
                foreach (TrackEvent ev in selected)
                {
                    TrackEvent cur = ev;
                    double curStart = cur.Start.ToMilliseconds();
                    double curEnd = cur.End.ToMilliseconds();
                    if (hasLoop)
                    {
                        if (curEnd <= loopStart || curStart >= loopEnd) continue;
                        if (curStart < loopStart)
                        {
                            TrackEvent right = cur.Split(Timecode.FromMilliseconds(loopStart - curStart));
                            if (right != null) cur = right;
                        }
                        if (cur.End.ToMilliseconds() > loopEnd)
                        {
                            cur.Split(Timecode.FromMilliseconds(loopEnd - cur.Start.ToMilliseconds()));
                        }
                    }

                    int guard = 0;
                    while (cur != null && cur.Length.ToMilliseconds() > sliceMs * 1.5 && guard < 120)
                    {
                        slices.Add(cur);
                        TrackEvent next = cur.Split(Timecode.FromMilliseconds(sliceMs));
                        cur = next;
                        guard++;
                    }
                    if (cur != null) slices.Add(cur);
                }

                if (slices.Count < 2) continue;

                if (mode == 0) // Scramble
                {
                    var starts = new List<Timecode>();
                    foreach (var s in slices) starts.Add(s.Start);
                    for (int i = slices.Count - 1; i > 0; i--)
                    {
                        int j = rng.Next(i + 1);
                        var tmp = slices[i];
                        slices[i] = slices[j];
                        slices[j] = tmp;
                    }
                    for (int i = 0; i < slices.Count; i++)
                        slices[i].Start = starts[i];
                    affected += slices.Count;
                }
                else if (mode == 1) // Stutter Repeat
                {
                    for (int i = 0; i < slices.Count; i += 2)
                    {
                        if (i + 1 < slices.Count)
                        {
                            Timecode targetStart = slices[i + 1].Start;
                            tr.Events.Remove(slices[i + 1]);
                            slices[i].Copy(tr, targetStart);
                            affected++;
                        }
                    }
                }
                else if (mode == 2) // Datamix A/B Interleave
                {
                    int half = slices.Count / 2;
                    var starts = new List<Timecode>();
                    foreach (var s in slices) starts.Add(s.Start);
                    var interleaved = new List<TrackEvent>();
                    for (int i = 0; i < half; i++)
                    {
                        interleaved.Add(slices[i]);
                        if (i + half < slices.Count) interleaved.Add(slices[i + half]);
                    }
                    if (slices.Count % 2 == 1) interleaved.Add(slices[slices.Count - 1]);
                    for (int i = 0; i < interleaved.Count; i++)
                        interleaved[i].Start = starts[i];
                    affected += interleaved.Count;
                }
            }
        }

        MessageBox.Show(
            affected > 0
                ? string.Format("Glitch aplicado em {0} fatia(s) na timeline.", affected)
                : "Selecione pelo menos um evento de duração suficiente para fatiar.",
            "Estúdio Glitch & Datamosh",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private static void ExportFfmpegRecipe(Vegas vegas)
    {
        double startSec = vegas.Transport.SelectionStart.ToMilliseconds() / 1000.0;
        double lenSec = vegas.Transport.SelectionLength.ToMilliseconds() / 1000.0;
        string baseDir = !string.IsNullOrEmpty(vegas.Project.FilePath)
            ? Path.GetDirectoryName(vegas.Project.FilePath)
            : Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        if (string.IsNullOrEmpty(baseDir)) baseDir = ".";

        string outFile = Path.Combine(baseDir, "neoveg_datamosh_roteiro.txt");
        var inv = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        sb.AppendLine("# Roteiro externo de Datamosh (use com sua própria instalação de FFmpeg)");
        sb.AppendLine("# Região I/O do projeto Neoveg:");
        sb.AppendLine(string.Format(inv, "#   Início: {0:F3}s | Duração: {1:F3}s", startSec, lenSec));
        sb.AppendLine();
        sb.AppendLine("# 1) Renderize o trecho no Neoveg para entrada.mp4");
        sb.AppendLine("# 2) Converta para fluxo MPEG-4 sem B-frames (GOP longo):");
        sb.AppendLine("ffmpeg -i entrada.mp4 -c:v mpeg4 -q:v 3 -g 9999 -bf 0 -an intermediario.avi");
        sb.AppendLine("# 3) Aplique sua ferramenta de remoção de I-frames em intermediario.avi e reimporte no Neoveg.");
        File.WriteAllText(outFile, sb.ToString(), Encoding.UTF8);
        MessageBox.Show("Roteiro salvo em:\n" + outFile, "Estúdio Glitch & Datamosh", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
