// Remover trilhas vazias: apaga as trilhas de vídeo e de áudio que não têm
// nenhum evento, efeito nem envelope. Com trilhas selecionadas, só olha
// para elas. Licença: MIT OR Apache-2.0.

using System;
using System.Collections.Generic;
using ScriptPortal.Vegas;

public class EntryPoint
{
    public void FromVegas(Vegas vegas)
    {
        bool algumaSelecionada = false;
        foreach (Track t in vegas.Project.Tracks)
            if (t.Selected) algumaSelecionada = true;

        var vazias = new List<Track>();
        foreach (Track t in vegas.Project.Tracks)
        {
            if (algumaSelecionada && !t.Selected) continue;
            if (t.Events.Count == 0 && t.Effects.Count == 0 && t.Envelopes.Count == 0) vazias.Add(t);
        }
        foreach (Track t in vazias) vegas.Project.Tracks.Remove(t);
    }
}
