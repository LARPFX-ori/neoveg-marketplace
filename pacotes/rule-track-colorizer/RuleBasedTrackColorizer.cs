// Rule-Based Track Colorizer — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System;
using ScriptPortal.Vegas;

public class RuleBasedTrackColorizer : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegRuleTrackColorizer");
        cmd.DisplayName = "Rule-Based Track Colorizer";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        int tagged = 0;
        using (new UndoBlock("Rule-Based Track Colorizer"))
        {
            foreach (Track tr in vegas.Project.Tracks)
            {
                string raw = (tr.Name ?? "").Trim();
                if (raw.StartsWith("[")) continue;
                string low = raw.ToLowerInvariant();
                string prefix = null;
                if (low.Contains("cam") || low.Contains("video") || low.Contains("vídeo")) prefix = "[CAM]";
                else if (low.Contains("voz") || low.Contains("mic") || low.Contains("narr") || low.Contains("voice")) prefix = "[VOZ]";
                else if (low.Contains("sfx") || low.Contains("efeito") || low.Contains("som")) prefix = "[SFX]";
                else if (low.Contains("mus") || low.Contains("mús") || low.Contains("trilha") || low.Contains("bgm")) prefix = "[MUS]";
                else if (low.Contains("txt") || low.Contains("leg") || low.Contains("tit")) prefix = "[TXT]";
                else prefix = tr.IsVideo() ? "[VID]" : "[AUD]";
                tr.Name = string.IsNullOrEmpty(raw) ? prefix : (prefix + " " + raw);
                tagged++;
            }
        }
        vegas.ShowMessage(string.Format("Rule-Based Track Colorizer: {0} faixa(s) classificada(s) por regra.", tagged));
    }
}
