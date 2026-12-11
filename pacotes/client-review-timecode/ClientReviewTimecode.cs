// Client Review Timecode — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System;
using System.Collections.Generic;
using ScriptPortal.Vegas;

public class ClientReviewTimecode : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var root = new CustomCommand(CommandCategory.Tools, "NeovegClientReviewTimecode");
        root.DisplayName = "Client Review Timecode";
        var add = new CustomCommand(CommandCategory.Tools, "NeovegClientReviewTcAdd") { DisplayName = "Aplicar Timecode em todos os clipes" };
        add.Invoked += (s, e) => Apply(true);
        var rem = new CustomCommand(CommandCategory.Tools, "NeovegClientReviewTcRemove") { DisplayName = "Remover Timecode dos clipes" };
        rem.Invoked += (s, e) => Apply(false);
        root.AddChild(add);
        root.AddChild(rem);
        return new CustomCommand[] { root };
    }

    private void Apply(bool add)
    {
        if (vegas == null || vegas.Project == null) return;
        PlugInNode tcNode = vegas.VideoFX.FindChildByName("Timecode") ?? vegas.VideoFX.FindChildByUniqueID("Timecode");
        if (add && tcNode == null)
        {
            vegas.ShowMessage("Client Review Timecode: efeito Timecode não encontrado no catálogo VideoFX.");
            return;
        }
        int touched = 0;
        using (new UndoBlock("Client Review Timecode"))
        {
            foreach (Track tr in vegas.Project.Tracks)
            {
                if (!tr.IsVideo()) continue;
                foreach (TrackEvent ev in tr.Events)
                {
                    if (ev.Locked) continue;
                    var existing = new List<Effect>();
                    foreach (Effect fx in ev.Effects)
                        if (fx.PlugIn != null && (fx.PlugIn.Name.IndexOf("Timecode", StringComparison.OrdinalIgnoreCase) >= 0 || fx.PlugIn.UniqueID == "Timecode"))
                            existing.Add(fx);
                    if (add)
                    {
                        if (existing.Count == 0) { ev.Effects.Add(new Effect(tcNode)); touched++; }
                    }
                    else
                    {
                        foreach (var fx in existing) { ev.Effects.Remove(fx); touched++; }
                    }
                }
            }
        }
        vegas.ShowMessage(string.Format("Client Review Timecode: {0} evento(s) atualizado(s).", touched));
    }
}
