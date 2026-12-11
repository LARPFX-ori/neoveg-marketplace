// Selective Attribute Copier — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class SelectiveAttributeCopier : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegSelectiveAttrCopier");
        cmd.DisplayName = "Selective Attribute Copier";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        var sel = new List<TrackEvent>();
        foreach (Track tr in vegas.Project.Tracks)
            foreach (TrackEvent ev in tr.Events)
                if (ev.Selected) sel.Add(ev);
        if (sel.Count < 2)
        {
            vegas.ShowMessage("Selective Attribute Copier: selecione o evento de origem e ao menos um destino.");
            return;
        }
        bool copyFx = true, copyFades = true, copyRate = false, copyMute = false;
        using (var form = new Form())
        {
            form.Text = "Selective Attribute Copier";
            form.ClientSize = new Size(340, 200);
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.StartPosition = FormStartPosition.CenterScreen;
            var c1 = new CheckBox { Text = "Efeitos (FX)", Checked = true, Left = 16, Top = 18, Width = 290 };
            var c2 = new CheckBox { Text = "Fades (entrada e saída)", Checked = true, Left = 16, Top = 48, Width = 290 };
            var c3 = new CheckBox { Text = "Taxa de reprodução (Playback Rate)", Checked = false, Left = 16, Top = 78, Width = 290 };
            var c4 = new CheckBox { Text = "Estado de Mudo (Mute)", Checked = false, Left = 16, Top = 108, Width = 290 };
            var ok = new Button { Text = "Aplicar", DialogResult = DialogResult.OK, Left = 144, Top = 150, Width = 86, Height = 30 };
            var cancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Left = 236, Top = 150, Width = 86, Height = 30 };
            form.Controls.AddRange(new Control[] { c1, c2, c3, c4, ok, cancel });
            form.AcceptButton = ok; form.CancelButton = cancel;
            if (form.ShowDialog() != DialogResult.OK) return;
            copyFx = c1.Checked; copyFades = c2.Checked; copyRate = c3.Checked; copyMute = c4.Checked;
        }
        var src = sel[0];
        int updated = 0;
        using (new UndoBlock("Selective Attribute Copier"))
        {
            for (int i = 1; i < sel.Count; i++)
            {
                var dst = sel[i];
                if (dst.Locked || dst.MediaType != src.MediaType) continue;
                if (copyFades)
                {
                    dst.FadeIn.Length = src.FadeIn.Length;
                    dst.FadeOut.Length = src.FadeOut.Length;
                }
                if (copyRate) dst.AdjustPlaybackRate(src.PlaybackRate, false);
                if (copyMute) dst.Mute = src.Mute;
                if (copyFx)
                {
                    foreach (Effect fx in src.Effects)
                    {
                        if (fx.PlugIn != null)
                        {
                            var ne = new Effect(fx.PlugIn) { Bypass = fx.Bypass };
                            dst.Effects.Add(ne);
                        }
                    }
                }
                updated++;
            }
        }
        vegas.ShowMessage(string.Format("Selective Attribute Copier: atributos aplicados a {0} evento(s).", updated));
    }
}
