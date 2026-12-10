// Regiões pelos eventos: cria uma região do tamanho de cada evento
// selecionado, com o nome do evento (ou "Região N" quando ele não tem nome).
// Útil para renderizar ou exportar cada trecho em separado.
// Licença: MIT OR Apache-2.0.

using System;
using System.Collections.Generic;
using ScriptPortal.Vegas;

public class EntryPoint
{
    const int MAX_REGIOES = 1000;

    public void FromVegas(Vegas vegas)
    {
        var eventos = new List<TrackEvent>();
        foreach (Track trilha in vegas.Project.Tracks)
            foreach (TrackEvent ev in trilha.Events)
                if (ev.Selected && ev.Length.Milliseconds > 0) eventos.Add(ev);
        eventos.Sort((a, b) => a.Start.CompareTo(b.Start));

        int n = 0;
        foreach (TrackEvent ev in eventos)
        {
            if (n >= MAX_REGIOES) break;
            n++;
            string nome = string.IsNullOrWhiteSpace(ev.Name) ? "Região " + n : ev.Name.Trim();
            vegas.Project.Regions.Add(new Region(ev.Start, ev.Length, nome));
        }
    }
}
