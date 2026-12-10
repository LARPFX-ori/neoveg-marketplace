// Exportar marcadores (CSV): grava os marcadores e as regiões do projeto em
// <projeto>.marcadores.csv, ao lado do projeto, em ordem de tempo, para abrir
// numa planilha. Colunas: tipo, início, fim, duração, nome (tempos em
// HH:MM:SS.mmm). Licença: MIT OR Apache-2.0.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class EntryPoint
{
    public void FromVegas(Vegas vegas)
    {
        const string titulo = "Exportar marcadores";
        string projeto = vegas.Project.FilePath;
        if (string.IsNullOrEmpty(projeto))
        {
            MessageBox.Show("Salve o projeto antes: o arquivo vai para a pasta dele.", titulo);
            return;
        }

        var linhas = new List<KeyValuePair<Timecode, string>>();
        foreach (Marker m in vegas.Project.Markers)
            linhas.Add(new KeyValuePair<Timecode, string>(m.Position,
                Linha("marcador", m.Position, m.Position, new Timecode(), m.Label)));
        foreach (Region r in vegas.Project.Regions)
            linhas.Add(new KeyValuePair<Timecode, string>(r.Position,
                Linha("região", r.Position, r.End, r.Length, r.Label)));
        if (linhas.Count == 0)
        {
            MessageBox.Show("O projeto não tem marcadores nem regiões.", titulo);
            return;
        }
        linhas.Sort((a, b) => a.Key.CompareTo(b.Key));

        var csv = new StringBuilder("tipo,inicio,fim,duracao,nome\r\n");
        foreach (var l in linhas) csv.Append(l.Value).Append("\r\n");
        string arquivo = Path.ChangeExtension(projeto, ".marcadores.csv");
        // com BOM, para a planilha reconhecer os acentos
        File.WriteAllText(arquivo, csv.ToString(), new UTF8Encoding(true));
        MessageBox.Show(linhas.Count + " linha(s) gravada(s) em " + arquivo, titulo);
    }

    static string Linha(string tipo, Timecode inicio, Timecode fim, Timecode duracao, string nome)
    {
        return tipo + "," + inicio + "," + fim + "," + duracao + "," + Campo(nome);
    }

    // aspas em volta e aspas internas dobradas (RFC 4180)
    static string Campo(string s)
    {
        return "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
    }
}
