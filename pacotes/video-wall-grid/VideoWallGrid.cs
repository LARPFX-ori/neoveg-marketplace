// Multi-Track Video Wall & Grid — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class VideoWallGrid : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegVideoWallGrid");
        cmd.DisplayName = "Multi-Track Video Wall & Grid";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        int cols = 2, rows = 2;
        using (var form = new Form())
        {
            form.Text = "Multi-Track Video Wall & Grid";
            form.ClientSize = new Size(320, 170);
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.StartPosition = FormStartPosition.CenterScreen;
            var r2 = new RadioButton { Text = "Grade 2 x 2 (4 faixas)", Checked = true, Left = 16, Top = 18, Width = 280 };
            var r3 = new RadioButton { Text = "Grade 3 x 3 (9 faixas)", Left = 16, Top = 48, Width = 280 };
            var r4 = new RadioButton { Text = "Grade 4 x 4 (16 faixas)", Left = 16, Top = 78, Width = 280 };
            var ok = new Button { Text = "Organizar", DialogResult = DialogResult.OK, Left = 124, Top = 120, Width = 86, Height = 30 };
            var cancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Left = 216, Top = 120, Width = 86, Height = 30 };
            form.Controls.AddRange(new Control[] { r2, r3, r4, ok, cancel });
            form.AcceptButton = ok; form.CancelButton = cancel;
            if (form.ShowDialog() != DialogResult.OK) return;
            if (r3.Checked) { cols = 3; rows = 3; }
            else if (r4.Checked) { cols = 4; rows = 4; }
        }
        var vtracks = new List<VideoTrack>();
        foreach (Track tr in vegas.Project.Tracks)
            if (tr is VideoTrack vt && vt.Events.Count > 0) vtracks.Add(vt);
        if (vtracks.Count == 0) { vegas.ShowMessage("Video Wall & Grid: nenhuma faixa de vídeo com eventos."); return; }

        int arranged = 0;
        int pw = Math.Max(1, vegas.Project.Video.Width);
        int ph = Math.Max(1, vegas.Project.Video.Height);
        using (new UndoBlock("Video Wall & Grid"))
        {
            int limit = Math.Min(vtracks.Count, cols * rows);
            for (int i = 0; i < limit; i++)
            {
                int cx = i % cols;
                int cy = i / cols;
                float offX = (float)((cx - (cols - 1) * 0.5) * pw);
                float offY = (float)((cy - (rows - 1) * 0.5) * ph);
                foreach (TrackEvent ev in vtracks[i].Events)
                {
                    if (ev is VideoEvent ve && !ve.Locked && ve.VideoMotion.Keyframes.Count > 0)
                    {
                        var kf = ve.VideoMotion.Keyframes[0];
                        kf.ScaleBy(new VideoMotionVertex(cols, rows));
                        kf.MoveBy(new VideoMotionVertex(-offX, -offY));
                        arranged++;
                    }
                }
            }
        }
        vegas.ShowMessage(string.Format("Video Wall & Grid ({0}x{1}): {2} evento(s) posicionado(s).", cols, rows, arranged));
    }
}
