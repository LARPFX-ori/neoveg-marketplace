// Fluxo Bézier de Keyframes — Extensão oficial do Neoveg.
// Licença: MIT. Obra original em sala limpa.
// Inspiração conceitual: VP Flow / VegasProFlow (RatinFX).

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using ScriptPortal.Vegas;

public class BezierKeyframeFlow : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegBezierKeyframeFlow");
        cmd.DisplayName = "Fluxo Bézier de Keyframes";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;

        double x1 = 0.25, y1 = 0.10, x2 = 0.25, y2 = 1.00;
        int steps = 10;
        bool applyPanCrop = true;
        bool applyEnvelopes = true;

        using (var form = new Form())
        {
            form.Text = "Fluxo Bézier de Keyframes — Neoveg";
            form.ClientSize = new Size(410, 295);
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.StartPosition = FormStartPosition.CenterScreen;
            form.MaximizeBox = false;

            var lPreset = new Label { Text = "Predefinição de curva:", Left = 14, Top = 16, Width = 145 };
            var cmbPreset = new ComboBox { Left = 165, Top = 13, Width = 225, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbPreset.Items.AddRange(new object[]
            {
                "Suave padrão (0.25, 0.10, 0.25, 1.00)",
                "Ease In-Out (0.42, 0.00, 0.58, 1.00)",
                "Ease Out Expo (0.16, 1.00, 0.30, 1.00)",
                "Ease In Expo (0.70, 0.00, 0.84, 0.00)",
                "Impacto rápido / Snap (0.19, 1.00, 0.22, 1.00)",
                "Overshoot / Back Out (0.34, 1.45, 0.64, 1.00)",
                "Personalizado"
            });
            cmbPreset.SelectedIndex = 1;

            var lBezier = new Label { Text = "cubic-bezier (x1, y1, x2, y2):", Left = 14, Top = 52, Width = 185 };
            var txtBezier = new TextBox { Left = 205, Top = 49, Width = 185, Text = "0.42, 0.00, 0.58, 1.00" };

            cmbPreset.SelectedIndexChanged += (s, e) =>
            {
                switch (cmbPreset.SelectedIndex)
                {
                    case 0: txtBezier.Text = "0.25, 0.10, 0.25, 1.00"; break;
                    case 1: txtBezier.Text = "0.42, 0.00, 0.58, 1.00"; break;
                    case 2: txtBezier.Text = "0.16, 1.00, 0.30, 1.00"; break;
                    case 3: txtBezier.Text = "0.70, 0.00, 0.84, 0.00"; break;
                    case 4: txtBezier.Text = "0.19, 1.00, 0.22, 1.00"; break;
                    case 5: txtBezier.Text = "0.34, 1.45, 0.64, 1.00"; break;
                }
            };

            var lSteps = new Label { Text = "Passos intermediários por trecho:", Left = 14, Top = 90, Width = 215 };
            var nSteps = new NumericUpDown { Left = 235, Top = 87, Width = 80, Minimum = 2, Maximum = 60, Value = steps };

            var chkPanCrop = new CheckBox { Text = "Aplicar em Pan/Crop (VideoMotion) de eventos selecionados", Checked = true, Left = 14, Top = 128, Width = 380 };
            var chkEnv = new CheckBox { Text = "Aplicar em Envelopes das trilhas/eventos selecionados", Checked = true, Left = 14, Top = 158, Width = 380 };
            var lblHint = new Label { Text = "Dica: crie pelo menos 2 keyframes no evento antes de aplicar.", Left = 14, Top = 194, Width = 380, Height = 34 };

            var ok = new Button { Text = "Aplicar curva", DialogResult = DialogResult.OK, Left = 184, Top = 246, Width = 112, Height = 30 };
            var cancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Left = 304, Top = 246, Width = 86, Height = 30 };
            form.Controls.AddRange(new Control[] { lPreset, cmbPreset, lBezier, txtBezier, lSteps, nSteps, chkPanCrop, chkEnv, lblHint, ok, cancel });
            form.AcceptButton = ok;
            form.CancelButton = cancel;

            if (form.ShowDialog() != DialogResult.OK) return;
            if (!TryParseBezier(txtBezier.Text, out x1, out y1, out x2, out y2))
            {
                MessageBox.Show("Informe 4 números separados por vírgula (ex.: 0.42, 0.00, 0.58, 1.00).", "Fluxo Bézier", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            steps = (int)nSteps.Value;
            applyPanCrop = chkPanCrop.Checked;
            applyEnvelopes = chkEnv.Checked;
        }

        int inserted = 0;
        using (new UndoBlock("Fluxo Bézier de Keyframes"))
        {
            foreach (Track tr in vegas.Project.Tracks)
            {
                if (applyEnvelopes && tr.Selected)
                {
                    foreach (Envelope env in tr.Envelopes)
                        inserted += ResampleEnvelope(env, x1, y1, x2, y2, steps);
                }
                foreach (TrackEvent ev in tr.Events)
                {
                    if (!ev.Selected || ev.Locked) continue;
                    if (applyPanCrop && ev is VideoEvent ve)
                        inserted += ResamplePanCrop(ve, x1, y1, x2, y2, steps);
                    if (applyEnvelopes)
                    {
                        foreach (Envelope env in ev.Envelopes)
                            inserted += ResampleEnvelope(env, x1, y1, x2, y2, steps);
                    }
                }
            }
        }

        MessageBox.Show(
            inserted > 0
                ? string.Format("Curva Bézier aplicada com sucesso ({0} ponto(s) intermediário(s) criado(s)).", inserted)
                : "Nenhum evento selecionado com 2 ou mais keyframes foi encontrado.",
            "Fluxo Bézier de Keyframes",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private static int ResamplePanCrop(VideoEvent ve, double x1, double y1, double x2, double y2, int steps)
    {
        var kfs = ve.VideoMotion.Keyframes;
        if (kfs.Count < 2) return 0;

        var orig = new List<VideoMotionKeyframe>();
        for (int i = 0; i < kfs.Count; i++) orig.Add(kfs[i]);

        int added = 0;
        for (int seg = 0; seg < orig.Count - 1; seg++)
        {
            var a = orig[seg];
            var b = orig[seg + 1];
            double t0 = a.Position.ToMilliseconds();
            double t1 = b.Position.ToMilliseconds();
            if (t1 - t0 < 20.0) continue;

            float wA = Math.Max(1f, a.TopRight.X - a.TopLeft.X);
            float hA = Math.Max(1f, a.BottomLeft.Y - a.TopLeft.Y);
            float wB = Math.Max(1f, b.TopRight.X - b.TopLeft.X);
            float hB = Math.Max(1f, b.BottomLeft.Y - b.TopLeft.Y);

            for (int s = 1; s < steps; s++)
            {
                double u = (double)s / steps;
                double e = EvalCubicBezierYForX(u, x1, y1, x2, y2);
                var kf = new VideoMotionKeyframe(Timecode.FromMilliseconds(t0 + (t1 - t0) * u));
                ve.VideoMotion.Keyframes.Add(kf);

                float curW = Math.Max(1f, kf.TopRight.X - kf.TopLeft.X);
                float curH = Math.Max(1f, kf.BottomLeft.Y - kf.TopLeft.Y);
                float targetW = (float)(wA + (wB - wA) * e);
                float targetH = (float)(hA + (hB - hA) * e);
                if (targetW > 4f && targetH > 4f)
                    kf.ScaleBy(new VideoMotionVertex(targetW / curW, targetH / curH));

                float targetCx = (float)(a.Center.X + (b.Center.X - a.Center.X) * e);
                float targetCy = (float)(a.Center.Y + (b.Center.Y - a.Center.Y) * e);
                kf.MoveBy(new VideoMotionVertex(targetCx - kf.Center.X, targetCy - kf.Center.Y));

                double targetRot = a.Rotation + (b.Rotation - a.Rotation) * e;
                kf.RotateBy(targetRot - kf.Rotation);
                kf.Type = VideoKeyframeType.Linear;
                added++;
            }
        }
        return added;
    }

    private static int ResampleEnvelope(Envelope env, double x1, double y1, double x2, double y2, int steps)
    {
        if (env == null || env.Points.Count < 2) return 0;
        var orig = new List<EnvelopePoint>();
        for (int i = 0; i < env.Points.Count; i++) orig.Add(env.Points[i]);

        int added = 0;
        for (int seg = 0; seg < orig.Count - 1; seg++)
        {
            var a = orig[seg];
            var b = orig[seg + 1];
            double t0 = a.X.ToMilliseconds();
            double t1 = b.X.ToMilliseconds();
            if (t1 - t0 < 20.0) continue;

            for (int s = 1; s < steps; s++)
            {
                double u = (double)s / steps;
                double e = EvalCubicBezierYForX(u, x1, y1, x2, y2);
                double y = a.Y + (b.Y - a.Y) * e;
                if (y < env.Min) y = env.Min;
                if (y > env.Max) y = env.Max;
                env.Points.Add(new EnvelopePoint(Timecode.FromMilliseconds(t0 + (t1 - t0) * u), y, CurveType.Linear));
                added++;
            }
        }
        return added;
    }

    private static bool TryParseBezier(string text, out double x1, out double y1, out double x2, out double y2)
    {
        x1 = y1 = x2 = y2 = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        string[] parts = text.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 4) return false;
        var inv = CultureInfo.InvariantCulture;
        bool ok = double.TryParse(parts[0].Trim(), NumberStyles.Float, inv, out x1)
               && double.TryParse(parts[1].Trim(), NumberStyles.Float, inv, out y1)
               && double.TryParse(parts[2].Trim(), NumberStyles.Float, inv, out x2)
               && double.TryParse(parts[3].Trim(), NumberStyles.Float, inv, out y2);
        if (!ok) return false;
        x1 = Clamp(x1, 0.0, 1.0);
        x2 = Clamp(x2, 0.0, 1.0);
        y1 = Clamp(y1, -2.0, 3.0);
        y2 = Clamp(y2, -2.0, 3.0);
        return true;
    }

    private static double Clamp(double v, double lo, double hi) => v < lo ? lo : (v > hi ? hi : v);

    private static double SampleBezier(double t, double p1, double p2)
    {
        double u = 1.0 - t;
        return 3.0 * u * u * t * p1 + 3.0 * u * t * t * p2 + t * t * t;
    }

    private static double EvalCubicBezierYForX(double x, double x1, double y1, double x2, double y2)
    {
        double lo = 0.0, hi = 1.0, mid = x;
        for (int i = 0; i < 16; i++)
        {
            mid = 0.5 * (lo + hi);
            double bx = SampleBezier(mid, x1, x2);
            if (bx < x) lo = mid; else hi = mid;
        }
        return SampleBezier(mid, y1, y2);
    }
}
