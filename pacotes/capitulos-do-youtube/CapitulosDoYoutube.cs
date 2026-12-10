// Capítulos do YouTube: transforma os marcadores do projeto na lista de
// capítulos que vai na descrição do vídeo ("00:00 Abertura"). Grava a lista
// em <projeto>.capitulos.txt, ao lado do projeto, e mostra o texto.
// Licença: MIT OR Apache-2.0.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class EntryPoint
{
    // O YouTube só aceita capítulos com pelo menos este tamanho.
    const double MINIMO_SEGUNDOS = 10.0;

    public void FromVegas(Vegas vegas)
    {
        var marcadores = new List<Marker>();
        foreach (Marker m in vegas.Project.Markers) marcadores.Add(m);
        marcadores.Sort((a, b) => a.Position.CompareTo(b.Position));
        if (marcadores.Count == 0)
        {
            MessageBox.Show("O projeto não tem marcadores. Ponha um marcador (M) no começo de cada capítulo.", "Capítulos do YouTube");
            return;
        }

        var texto = new StringBuilder();
        // o primeiro capítulo precisa começar em 00:00
        if (marcadores[0].Position.Milliseconds >= 1000) texto.AppendLine("00:00 Início");
        var curtos = new List<string>();
        for (int i = 0; i < marcadores.Count; i++)
        {
            double ms = Math.Max(0, marcadores[i].Position.Milliseconds);
            string nome = string.IsNullOrWhiteSpace(marcadores[i].Label) ? "Capítulo " + (i + 1) : marcadores[i].Label.Trim();
            texto.AppendLine(Tempo(ms) + " " + nome);
            double fim = i + 1 < marcadores.Count ? marcadores[i + 1].Position.Milliseconds : vegas.Project.Length.Milliseconds;
            if (fim - ms < MINIMO_SEGUNDOS * 1000.0) curtos.Add(nome);
        }

        string aviso = curtos.Count > 0
            ? "\n\nCapítulos com menos de " + MINIMO_SEGUNDOS + " s (o YouTube ignora a lista): " + string.Join(", ", curtos)
            : "";
        string caminho = vegas.Project.FilePath;
        if (string.IsNullOrEmpty(caminho))
        {
            MessageBox.Show(texto + "\nSalve o projeto para gravar a lista num arquivo." + aviso, "Capítulos do YouTube");
            return;
        }
        string arquivo = Path.ChangeExtension(caminho, ".capitulos.txt");
        File.WriteAllText(arquivo, texto.ToString(), new UTF8Encoding(false));
        MessageBox.Show(texto + "\nGravado em " + arquivo + aviso, "Capítulos do YouTube");
    }

    static string Tempo(double ms)
    {
        long s = (long)(ms / 1000.0);
        return s >= 3600
            ? string.Format("{0}:{1:00}:{2:00}", s / 3600, s / 60 % 60, s % 60)
            : string.Format("{0:00}:{1:00}", s / 60, s % 60);
    }
}
