// Voice Auto-Ducker — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class VoiceAutoDucker : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegVoiceAutoDucker");
        cmd.DisplayName = "Voice Auto-Ducker";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        var audioTracks = new List<AudioTrack>();
        foreach (Track tr in vegas.Project.Tracks)
            if (tr is AudioTrack at) audioTracks.Add(at);
        if (audioTracks.Count < 2)
        {
            vegas.ShowMessage("Voice Auto-Ducker: são necessárias pelo menos 2 faixas de áudio (Narração e Música).");
            return;
        }
        int voiceIdx = 0, musicIdx = 1;
        double duckGain = 0.25; // ~ -12 dB
        double rampMs = 250.0;
        using (var form = new Form())
        {
            form.Text = "Voice Auto-Ducker";
            form.ClientSize = new Size(370, 200);
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.StartPosition = FormStartPosition.CenterScreen;
            var l1 = new Label { Text = "Faixa de narração:", Left = 14, Top = 18, Width = 140 };
            var c1 = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Left = 160, Top = 14, Width = 190 };
            var l2 = new Label { Text = "Faixa de música:", Left = 14, Top = 52, Width = 140 };
            var c2 = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Left = 160, Top = 48, Width = 190 };
            for (int i = 0; i < audioTracks.Count; i++)
            {
                string nm = string.Format("{0}: {1}", i + 1, string.IsNullOrWhiteSpace(audioTracks[i].Name) ? "Áudio" : audioTracks[i].Name);
                c1.Items.Add(nm); c2.Items.Add(nm);
            }
            c1.SelectedIndex = 0; c2.SelectedIndex = 1;
            var l3 = new Label { Text = "Rampa (ms):", Left = 14, Top = 88, Width = 140 };
            var nRamp = new NumericUpDown { Minimum = 20, Maximum = 2000, Increment = 50, Value = 250, Left = 160, Top = 84, Width = 90 };
            var ok = new Button { Text = "Aplicar ducking", DialogResult = DialogResult.OK, Left = 152, Top = 146, Width = 108, Height = 30 };
            var cancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Left = 266, Top = 146, Width = 84, Height = 30 };
            form.Controls.AddRange(new Control[] { l1, c1, l2, c2, l3, nRamp, ok, cancel });
            form.AcceptButton = ok; form.CancelButton = cancel;
            if (form.ShowDialog() != DialogResult.OK) return;
            voiceIdx = Math.Max(0, c1.SelectedIndex);
            musicIdx = Math.Max(0, c2.SelectedIndex);
            rampMs = (double)nRamp.Value;
        }
        if (voiceIdx == musicIdx) { vegas.ShowMessage("Voice Auto-Ducker: escolha faixas diferentes para narração e música."); return; }

        var voice = audioTracks[voiceIdx];
        var music = audioTracks[musicIdx];
        int dips = 0;
        using (new UndoBlock("Voice Auto-Ducker"))
        {
            Envelope env = music.Envelopes.FindByType(EnvelopeType.Volume);
            if (env == null) { env = new Envelope(EnvelopeType.Volume); music.Envelopes.Add(env); }
            foreach (TrackEvent ev in voice.Events)
            {
                double s = ev.Start.ToMilliseconds();
                double e = ev.End.ToMilliseconds();
                env.Points.Add(new EnvelopePoint(Timecode.FromMilliseconds(Math.Max(0.0, s - rampMs)), 1.0));
                env.Points.Add(new EnvelopePoint(Timecode.FromMilliseconds(s), duckGain));
                env.Points.Add(new EnvelopePoint(Timecode.FromMilliseconds(e), duckGain));
                env.Points.Add(new EnvelopePoint(Timecode.FromMilliseconds(e + rampMs), 1.0));
                dips++;
            }
        }
        vegas.ShowMessage(string.Format("Voice Auto-Ducker: {0} redução(ões) de volume aplicada(s) em '{1}'.", dips, music.Name));
    }
}
