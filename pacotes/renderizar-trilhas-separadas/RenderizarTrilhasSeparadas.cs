// Renderizar trilhas separadas: renderiza cada trilha de áudio sozinha
// (solo) num arquivo próprio, na pasta do projeto, com o nome
// "<projeto> - <trilha>.<extensão>". Bom para mandar as trilhas para a
// mixagem. Com trilhas selecionadas, só elas. O mudo/solo das trilhas volta
// ao que era no fim. Licença: MIT OR Apache-2.0.

using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class EntryPoint
{
    // Altere aqui o formato de saída (a extensão do arquivo).
    const string EXTENSAO = "wav";

    public void FromVegas(Vegas vegas)
    {
        const string titulo = "Renderizar trilhas separadas";
        string projeto = vegas.Project.FilePath;
        if (string.IsNullOrEmpty(projeto))
        {
            MessageBox.Show("Salve o projeto antes: os arquivos vão para a pasta dele.", titulo);
            return;
        }
        Renderer formato = vegas.Renderers.FindByFileExtension(EXTENSAO);
        if (formato == null || formato.Templates.Count == 0)
        {
            MessageBox.Show("Formato ." + EXTENSAO + " não encontrado.", titulo);
            return;
        }

        var trilhas = new List<Track>();
        bool algumaSelecionada = false;
        foreach (Track t in vegas.Project.Tracks)
            if (t.IsAudio() && t.Selected) algumaSelecionada = true;
        foreach (Track t in vegas.Project.Tracks)
            if (t.IsAudio() && (!algumaSelecionada || t.Selected)) trilhas.Add(t);
        if (trilhas.Count == 0 || vegas.Project.Length.Milliseconds <= 0)
        {
            MessageBox.Show("Não há trilhas de áudio com eventos para renderizar.", titulo);
            return;
        }

        // guarda o mudo/solo de todas as trilhas para devolver no fim
        var mudo = new Dictionary<Track, bool>();
        var solo = new Dictionary<Track, bool>();
        foreach (Track t in vegas.Project.Tracks) { mudo[t] = t.Mute; solo[t] = t.Solo; }

        string pasta = Path.GetDirectoryName(projeto);
        string baseNome = Path.GetFileNameWithoutExtension(projeto);
        var falhas = new List<string>();
        var usados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int feitos = 0;
        try
        {
            foreach (Track alvo in trilhas)
            {
                foreach (Track t in vegas.Project.Tracks) { t.Solo = t == alvo; t.Mute = false; }
                string nome = Limpo(string.IsNullOrWhiteSpace(alvo.Name) ? "Trilha " + (alvo.Index + 1) : alvo.Name);
                string arquivo = baseNome + " - " + nome;
                if (!usados.Add(arquivo)) arquivo += " (" + (alvo.Index + 1) + ")";
                var args = new RenderArgs
                {
                    OutputFile = Path.Combine(pasta, arquivo + "." + formato.FileExtension),
                    Start = new Timecode(),
                    Length = vegas.Project.Length,
                    RenderTemplate = formato.Templates[0],
                };
                if (vegas.Render(args) == RenderStatus.Complete) feitos++;
                else falhas.Add(nome + ": " + vegas.LastRenderError);
            }
        }
        finally
        {
            foreach (Track t in vegas.Project.Tracks) { t.Mute = mudo[t]; t.Solo = solo[t]; }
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
