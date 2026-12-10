// Dividir a cada intervalo: corta cada evento selecionado em pedaços de
// INTERVALO_SEGUNDOS (o último fica com o que sobrar). Eventos travados
// ficam como estão. Licença: MIT OR Apache-2.0.

using System;
using System.Collections.Generic;
using ScriptPortal.Vegas;

public class EntryPoint
{
    // Altere aqui o tamanho de cada pedaço.
    const double INTERVALO_SEGUNDOS = 10.0;
    const int MAX_CORTES = 5000;

    public void FromVegas(Vegas vegas)
    {
        // a lista vem antes: Split acrescenta eventos à trilha
        var eventos = new List<TrackEvent>();
        foreach (Track trilha in vegas.Project.Tracks)
            foreach (TrackEvent ev in trilha.Events)
                if (ev.Selected && !ev.Locked) eventos.Add(ev);

        Timecode passo = Timecode.FromSeconds(INTERVALO_SEGUNDOS);
        if (passo.Milliseconds <= 0) return;
        int cortes = 0;
        foreach (TrackEvent ev in eventos)
        {
            TrackEvent resto = ev;
            while (resto.Length > passo && cortes < MAX_CORTES)
            {
                resto = resto.Split(passo);
                cortes++;
            }
        }
    }
}
