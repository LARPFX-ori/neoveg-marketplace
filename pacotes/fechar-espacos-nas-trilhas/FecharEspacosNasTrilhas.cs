// Fechar espaços nas trilhas: nas trilhas selecionadas, puxa cada evento
// para encostar no anterior, tirando os buracos entre eles. O primeiro
// evento não sai do lugar. Trilhas com evento travado ou agrupado ficam
// como estão, para não tirar vídeo e áudio de sincronia.
// Licença: MIT OR Apache-2.0.

using System;
using System.Collections.Generic;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class EntryPoint
{
    public void FromVegas(Vegas vegas)
    {
        var puladas = new List<string>();
        int trilhas = 0;
        foreach (Track trilha in vegas.Project.Tracks)
        {
            if (!trilha.Selected) continue;
            trilhas++;
            var eventos = new List<TrackEvent>();
            bool bloqueada = false;
            foreach (TrackEvent ev in trilha.Events)
            {
                if (ev.Locked || ev.IsGrouped) bloqueada = true;
                eventos.Add(ev);
            }
            if (bloqueada)
            {
                puladas.Add(string.IsNullOrWhiteSpace(trilha.Name) ? "Trilha " + (trilha.Index + 1) : trilha.Name);
                continue;
            }
            eventos.Sort((a, b) => a.Start.CompareTo(b.Start));
            for (int i = 1; i < eventos.Count; i++)
            {
                Timecode fimAnterior = eventos[i - 1].End;
                if (eventos[i].Start > fimAnterior) eventos[i].Start = fimAnterior;
            }
        }
        if (trilhas == 0)
            MessageBox.Show("Selecione as trilhas em que os espaços devem ser fechados.", "Fechar espaços");
        else if (puladas.Count > 0)
            MessageBox.Show("Trilhas não alteradas (evento travado ou agrupado):\n" + string.Join("\n", puladas), "Fechar espaços");
    }
}
