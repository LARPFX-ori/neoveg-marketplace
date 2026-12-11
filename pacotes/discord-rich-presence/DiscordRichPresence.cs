// Discord Rich Presence — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System;
using System.IO;
using System.Text;
using ScriptPortal.Vegas;

public class DiscordRichPresence : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegDiscordRichPresence");
        cmd.DisplayName = "Discord Rich Presence";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        string name = string.IsNullOrEmpty(vegas.Project.FilePath)
            ? "Sem título"
            : Path.GetFileNameWithoutExtension(vegas.Project.FilePath);
        long sec = (long)Math.Max(0, Math.Round(vegas.Project.Length.ToMilliseconds() / 1000.0));
        string dur = string.Format("{0:00}:{1:00}", sec / 60, sec % 60);
        string outPath = Path.Combine(Path.GetTempPath(), "neoveg_discord_presence.json");
        string json = string.Format(
            "{{\"details\":\"Editando: {0}\",\"state\":\"{1} faixa(s) · {2}\",\"timestamp\":{3}}}\n",
            name.Replace("\"", "\\\""),
            vegas.Project.Tracks.Count,
            dur,
            DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        File.WriteAllText(outPath, json, new UTF8Encoding(false));
        vegas.ShowMessage(string.Format("Discord Rich Presence atualizado: Editando '{0}' ({1}) → {2}", name, dur, outPath));
    }
}
