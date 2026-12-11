// Conversor de projetos do VEGAS Pro para o Neoveg
// -------------------------------------------------
// Roda dentro do VEGAS Pro (Ferramentas > Script) e grava o projeto aberto
// como OpenTimelineIO (.otio), que o Neoveg importa em Arquivo > Importar OpenTimelineIO (.otio)... (ou arrastando o arquivo para a timeline).
//
// Usa só a API pública de scripts do VEGAS (Scripting API Summary): trilhas,
// eventos, take ativo, mídia, fades, velocidade, mudo/solo/travado, marcadores
// e formato do projeto. Escrito em C# 3 para o compilador de qualquer versão.
//
// Esta cópia é para o VEGAS Pro 14 ou mais novo (ScriptPortal.Vegas). Para o
// Vegas Pro 8 a 13 (Sony.Vegas), use ConversorVegasParaNeoveg_Vegas13.cs.
// Instruções em LEIA-ME.md.
//
// Licença: MIT OR Apache-2.0. Obra original dos contribuidores do Neoveg.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class EntryPoint
{
    // OTIO: tempos em unidades de 100 ns (Timecode.Nanos), sem arredondar para quadros
    const double Rate = 10000000.0;

    public void FromVegas(Vegas vegas)
    {
        // pelo botão Executar da Loja, roda no próprio Neoveg: explica onde usar
        if (string.Equals(System.Diagnostics.Process.GetCurrentProcess().ProcessName,
            "neoveg", StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show(
                "Este conversor roda dentro do VEGAS Pro.\n\n" +
                "1. Na aba Loja, clique em Abrir pasta da loja e entre em conversor-vegas-para-neoveg.\n" +
                "2. Copie ConversorVegasParaNeoveg.cs (VEGAS Pro 14 ou mais novo) ou " +
                "ConversorVegasParaNeoveg_Vegas13.cs (Vegas Pro 8 a 13) para a pasta " +
                "Documentos\\Vegas Script Menu e reabra o VEGAS.\n" +
                "3. No VEGAS, abra o projeto e use Ferramentas > Script > ConversorVegasParaNeoveg.\n" +
                "4. No Neoveg, Arquivo > Importar OpenTimelineIO (.otio)... e escolha o arquivo .otio criado ao lado do projeto.",
                "Conversor VEGAS para Neoveg");
            return;
        }
        Project project = vegas.Project;
        string outPath = ChoosePath(project);
        if (outPath == null)
        {
            return;
        }
        try
        {
            string json = new Writer().Timeline(project);
            File.WriteAllText(outPath, json, new UTF8Encoding(false));
            MessageBox.Show(
                "Projeto convertido para o Neoveg:\n" + outPath +
                "\n\nNo Neoveg: Arquivo > Importar OpenTimelineIO (.otio)... e escolha este arquivo.",
                "Conversor VEGAS para Neoveg");
        }
        catch (Exception ex)
        {
            MessageBox.Show("Não foi possível converter o projeto:\n\n" + ex.Message,
                "Conversor VEGAS para Neoveg");
        }
    }

    // Ao lado do projeto salvo, com o mesmo nome; projeto sem arquivo pergunta onde salvar.
    static string ChoosePath(Project project)
    {
        string veg = project.FilePath;
        if (!string.IsNullOrEmpty(veg))
        {
            return Path.ChangeExtension(veg, ".otio");
        }
        SaveFileDialog dlg = new SaveFileDialog();
        dlg.Filter = "OpenTimelineIO (*.otio)|*.otio";
        dlg.FileName = "projeto.otio";
        if (dlg.ShowDialog() != DialogResult.OK)
        {
            return null;
        }
        return dlg.FileName;
    }

    class Writer
    {
        readonly StringBuilder sb = new StringBuilder();

        public string Timeline(Project project)
        {
            string name = string.IsNullOrEmpty(project.FilePath)
                ? "Projeto do VEGAS"
                : Path.GetFileNameWithoutExtension(project.FilePath);
            sb.Append("{\"OTIO_SCHEMA\":\"Timeline.1\",\"name\":").Append(Str(name));
            sb.Append(",\"metadata\":{\"neoveg\":{");
            sb.Append("\"width\":").Append(project.Video.Width.ToString(CultureInfo.InvariantCulture));
            sb.Append(",\"height\":").Append(project.Video.Height.ToString(CultureInfo.InvariantCulture));
            sb.Append(",\"frame_rate\":").Append(Num(project.Video.FrameRate));
            sb.Append(",\"sample_rate\":").Append(project.Audio.SampleRate.ToString(CultureInfo.InvariantCulture));
            sb.Append(",\"fonte\":\"VEGAS Pro\"}}");
            sb.Append(",\"tracks\":{\"OTIO_SCHEMA\":\"Stack.1\",\"name\":\"Trilhas\",\"children\":[");
            bool first = true;
            foreach (Track track in project.Tracks)
            {
                if (!first)
                {
                    sb.Append(',');
                }
                first = false;
                WriteTrack(track);
            }
            sb.Append("],\"markers\":[");
            first = true;
            foreach (Marker m in project.Markers)
            {
                if (!first)
                {
                    sb.Append(',');
                }
                first = false;
                WriteMarker(m.Label, m.Position.Nanos);
            }
            sb.Append("]}}");
            return sb.ToString();
        }

        void WriteTrack(Track track)
        {
            sb.Append("{\"OTIO_SCHEMA\":\"Track.1\",\"name\":").Append(Str(track.Name));
            sb.Append(",\"kind\":").Append(track.IsVideo() ? "\"Video\"" : "\"Audio\"");
            sb.Append(",\"metadata\":{\"neoveg\":{\"mute\":").Append(Bool(track.Mute));
            sb.Append(",\"solo\":").Append(Bool(track.Solo)).Append("}}");
            sb.Append(",\"children\":[");

            // eventos em ordem de tempo; sobrepostos viram crossfade (Transition)
            List<TrackEvent> events = new List<TrackEvent>();
            foreach (TrackEvent ev in track.Events)
            {
                if (ev.ActiveTake != null && ev.ActiveTake.Media != null)
                {
                    events.Add(ev);
                }
            }
            events.Sort(delegate(TrackEvent a, TrackEvent b) { return a.Start.Nanos.CompareTo(b.Start.Nanos); });

            long cursor = 0;
            bool firstItem = true;
            for (int i = 0; i < events.Count; i++)
            {
                TrackEvent ev = events[i];
                long start = ev.Start.Nanos;
                long length = ev.Length.Nanos;
                long next = i + 1 < events.Count ? events[i + 1].Start.Nanos : long.MaxValue;
                // parte coberta pelo evento seguinte: vai como crossfade no corte
                long overlap = 0;
                if (next < start + length)
                {
                    overlap = Math.Max(0, start + length - Math.Max(next, start));
                    length -= overlap;
                }
                if (start > cursor)
                {
                    Sep(ref firstItem);
                    sb.Append("{\"OTIO_SCHEMA\":\"Gap.1\",\"source_range\":").Append(Range(0, start - cursor)).Append('}');
                }
                Sep(ref firstItem);
                WriteClip(ev, length);
                cursor = Math.Max(cursor, start + length);
                if (overlap > 0)
                {
                    Sep(ref firstItem);
                    sb.Append("{\"OTIO_SCHEMA\":\"Transition.1\",\"name\":\"Crossfade\"");
                    sb.Append(",\"transition_type\":\"SMPTE_Dissolve\"");
                    sb.Append(",\"in_offset\":").Append(Time(0));
                    sb.Append(",\"out_offset\":").Append(Time(overlap)).Append('}');
                }
            }
            sb.Append("]}");
        }

        void WriteClip(TrackEvent ev, long length)
        {
            Take take = ev.ActiveTake;
            Media media = take.Media;
            string path = media.FilePath;
            string name = !string.IsNullOrEmpty(ev.Name) ? ev.Name
                : (!string.IsNullOrEmpty(path) ? Path.GetFileName(path) : "Evento");
            sb.Append("{\"OTIO_SCHEMA\":\"Clip.1\",\"name\":").Append(Str(name));
            sb.Append(",\"source_range\":").Append(Range(take.Offset.Nanos, length));
            if (media.IsGenerated() || string.IsNullOrEmpty(path))
            {
                // mídia gerada (texto, cor sólida...) não tem arquivo
                sb.Append(",\"media_reference\":{\"OTIO_SCHEMA\":\"MissingReference.1\",\"name\":").Append(Str(name)).Append('}');
            }
            else
            {
                sb.Append(",\"media_reference\":{\"OTIO_SCHEMA\":\"ExternalReference.1\",\"name\":")
                  .Append(Str(Path.GetFileName(path)))
                  .Append(",\"target_url\":").Append(Str(FileUrl(path)))
                  .Append(",\"available_range\":").Append(Range(0, media.Length.Nanos)).Append('}');
            }
            double speed = ev.PlaybackRate;
            sb.Append(",\"effects\":[");
            if (Math.Abs(speed - 1.0) > 1e-9)
            {
                sb.Append("{\"OTIO_SCHEMA\":\"LinearTimeWarp.1\",\"name\":\"Velocidade\",\"time_scalar\":").Append(Num(speed)).Append('}');
            }
            sb.Append("],\"markers\":[]");
            sb.Append(",\"metadata\":{\"neoveg\":{");
            sb.Append("\"fade_in\":").Append(Time(ev.FadeIn.Length.Nanos));
            sb.Append(",\"fade_out\":").Append(Time(ev.FadeOut.Length.Nanos));
            sb.Append(",\"mute\":").Append(Bool(ev.Mute));
            sb.Append(",\"locked\":").Append(Bool(ev.Locked));
            sb.Append("}}}");
        }

        void WriteMarker(string label, long position)
        {
            sb.Append("{\"OTIO_SCHEMA\":\"Marker.2\",\"name\":").Append(Str(label));
            sb.Append(",\"marked_range\":").Append(Range(position, 0)).Append('}');
        }

        void Sep(ref bool first)
        {
            if (!first)
            {
                sb.Append(',');
            }
            first = false;
        }

        static string Time(long nanos)
        {
            return "{\"OTIO_SCHEMA\":\"RationalTime.1\",\"value\":" + nanos.ToString(CultureInfo.InvariantCulture)
                + ",\"rate\":" + Num(Rate) + "}";
        }

        static string Range(long start, long duration)
        {
            return "{\"OTIO_SCHEMA\":\"TimeRange.1\",\"start_time\":" + Time(start)
                + ",\"duration\":" + Time(duration) + "}";
        }

        static string Num(double v)
        {
            return v.ToString("R", CultureInfo.InvariantCulture);
        }

        static string Bool(bool b)
        {
            return b ? "true" : "false";
        }

        static string FileUrl(string path)
        {
            string p = path.Replace('\\', '/').TrimStart('/');
            StringBuilder u = new StringBuilder("file:///");
            foreach (char c in p)
            {
                switch (c)
                {
                    case ' ': u.Append("%20"); break;
                    case '#': u.Append("%23"); break;
                    case '?': u.Append("%3F"); break;
                    case '%': u.Append("%25"); break;
                    default: u.Append(c); break;
                }
            }
            return u.ToString();
        }

        static string Str(string s)
        {
            if (s == null)
            {
                return "\"\"";
            }
            StringBuilder o = new StringBuilder("\"");
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': o.Append("\\\""); break;
                    case '\\': o.Append("\\\\"); break;
                    case '\n': o.Append("\\n"); break;
                    case '\r': o.Append("\\r"); break;
                    case '\t': o.Append("\\t"); break;
                    default:
                        if (c < ' ')
                        {
                            o.Append("\\u").Append(((int)c).ToString("x4"));
                        }
                        else
                        {
                            o.Append(c);
                        }
                        break;
                }
            }
            return o.Append('"').ToString();
        }
    }
}
