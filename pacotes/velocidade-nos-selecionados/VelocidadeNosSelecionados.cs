// Velocidade nos selecionados: muda a velocidade de reprodução dos eventos
// selecionados para VELOCIDADE (2.0 = o dobro, 0.5 = câmera lenta) e ajusta
// o tamanho de cada evento para mostrar o mesmo trecho da mídia. Eventos
// travados ficam como estão. Licença: MIT OR Apache-2.0.

using System;
using ScriptPortal.Vegas;

public class EntryPoint
{
    // Altere aqui a velocidade (de 0.01 a 4).
    const double VELOCIDADE = 2.0;

    public void FromVegas(Vegas vegas)
    {
        foreach (Track trilha in vegas.Project.Tracks)
        {
            foreach (TrackEvent ev in trilha.Events)
            {
                if (ev.Selected && !ev.Locked) ev.AdjustPlaybackRate(VELOCIDADE, true);
            }
        }
    }
}
