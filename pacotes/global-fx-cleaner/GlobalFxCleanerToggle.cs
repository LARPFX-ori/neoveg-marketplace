// Global FX Cleaner & Toggle — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class GlobalFxCleanerToggle : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegGlobalFxCleaner");
        cmd.DisplayName = "Global FX Cleaner & Toggle";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        int mode = 0; // 0=bypass, 1=enable, 2=remove
        bool onlySelected = false;
        using (var form = new Form())
        {
            form.Text = "Global FX Cleaner & Toggle";
            form.ClientSize = new Size(340, 200);
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.StartPosition = FormStartPosition.CenterScreen;
            var r0 = new RadioButton { Text = "Ignorar (Bypass) todos os efeitos", Checked = true, Left = 16, Top = 18, Width = 300 };
            var r1 = new RadioButton { Text = "Reativar todos os efeitos", Left = 16, Top = 48, Width = 300 };
            var r2 = new RadioButton { Text = "Remover todos os efeitos", Left = 16, Top = 78, Width = 300 };
            var chk = new CheckBox { Text = "Apenas eventos selecionados", Checked = false, Left = 16, Top = 112, Width = 300 };
            var ok = new Button { Text = "Executar", DialogResult = DialogResult.OK, Left = 144, Top = 152, Width = 86, Height = 30 };
            var cancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Left = 236, Top = 152, Width = 86, Height = 30 };
            form.Controls.AddRange(new Control[] { r0, r1, r2, chk, ok, cancel });
            form.AcceptButton = ok; form.CancelButton = cancel;
            if (form.ShowDialog() != DialogResult.OK) return;
            mode = r1.Checked ? 1 : (r2.Checked ? 2 : 0);
            onlySelected = chk.Checked;
        }

        int count = 0;
        using (new UndoBlock("Global FX Cleaner & Toggle"))
        {
            foreach (Track tr in vegas.Project.Tracks)
            {
                if (!onlySelected) count += ApplyEffects(tr.Effects, mode);
                foreach (TrackEvent ev in tr.Events)
                {
                    if (ev.Locked || (onlySelected && !ev.Selected)) continue;
                    count += ApplyEffects(ev.Effects, mode);
                }
            }
        }
        vegas.ShowMessage(string.Format("Global FX Cleaner: {0} efeito(s) processado(s).", count));
    }

    private static int ApplyEffects(Effects list, int mode)
    {
        if (mode == 2)
        {
            var copy = new List<Effect>();
            foreach (Effect fx in list) copy.Add(fx);
            foreach (var fx in copy) list.Remove(fx);
            return copy.Count;
        }
        int n = 0;
        foreach (Effect fx in list) { fx.Bypass = (mode == 0); n++; }
        return n;
    }
}
