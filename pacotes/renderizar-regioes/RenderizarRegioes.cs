// Renderizar regiões: renderiza cada região do projeto num arquivo próprio,
// na pasta do projeto, com o nome "<projeto> - <região>.<extensão>", uma vez
// para cada formato de FORMATOS (o primeiro modelo de cada um).
// Licença: MIT OR Apache-2.0.

using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class EntryPoint
{
    // Altere aqui os formatos de saída (a extensão do arquivo: mp4, wav, mov...).
    static readonly string[] FORMATOS = { "mp4" };

    public void FromVegas(Vegas vegas)
    {
        const string titulo = "Renderizar regiões";
        string projeto = vegas.Project.FilePath;
        if (string.IsNullOrEmpty(projeto))
        {
            MessageBox.Show("Salve o projeto antes: os arquivos vão para a pasta dele.", titulo);
            return;
        }
        if (vegas.Project.Regions.Count == 0)
        {
            MessageBox.Show("O projeto não tem regiões. Crie uma região (R) para cada trecho.", titulo);
            return;
        }
        var formatos = new List<Renderer>();
        foreach (string ext in FORMATOS)
        {
            Renderer f = vegas.Renderers.FindByFileExtension(ext);
            if (f == null || f.Templates.Count == 0)
            {
                MessageBox.Show("Formato ." + ext + " não encontrado.", titulo);
                return;
            }
            formatos.Add(f);
        }

        string pasta = Path.GetDirectoryName(projeto);
        string baseNome = Path.GetFileNameWithoutExtension(projeto);
        var falhas = new List<string>();
        var usados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int n = 0, feitos = 0;
        foreach (Region r in vegas.Project.Regions)
        {
            n++;
            if (r.Length.Milliseconds <= 0) continue;
            string nome = Limpo(string.IsNullOrWhiteSpace(r.Label) ? "Região " + n : r.Label);
            // duas regiões com o mesmo nome não gravam no mesmo arquivo
            string arquivo = baseNome + " - " + nome;
            if (!usados.Add(arquivo)) arquivo += " (" + n + ")";
            foreach (Renderer formato in formatos)
            {
                var args = new RenderArgs
                {
                    OutputFile = Path.Combine(pasta, arquivo + "." + formato.FileExtension),
                    Start = r.Position,
                    Length = r.Length,
                    RenderTemplate = formato.Templates[0],
                };
                if (vegas.Render(args) == RenderStatus.Complete) feitos++;
                else falhas.Add(nome + "." + formato.FileExtension + ": " + vegas.LastRenderError);
            }
        }
        string resumo = feitos + " arquivo(s) renderizado(s) em " + pasta + ".";
        if (falhas.Count > 0) resumo += "\n\nFalharam:\n" + string.Join("\n", falhas);
        MessageBox.Show(resumo, titulo);
    }

    // tira do nome os caracteres que o sistema de arquivos não aceita
    static string Limpo(string s)
    {
        foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
        s = s.Trim().TrimEnd('.');
        return s.Length > 80 ? s.Substring(0, 80) : s;
    }
}
