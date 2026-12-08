// Zeta Task - tema (paleta do ZetaX: preto puro, monocromatico) e controles desenhados
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ZetaTask
{
    static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(0, 0, 0);
        public static readonly Color Side = Color.FromArgb(7, 7, 9);
        public static readonly Color Panel = Color.FromArgb(12, 12, 15);
        public static readonly Color PanelHover = Color.FromArgb(22, 22, 27);
        public static readonly Color PanelPress = Color.FromArgb(32, 32, 38);
        public static readonly Color Border = Gfx.Rule;                       // 36,36,42
        public static readonly Color Text = Gfx.Bright;                       // 232,232,236
        public static readonly Color Muted = Gfx.Dim;                         // 138,138,146
        public static readonly Color Dim = Gfx.Faint;                         // 78,78,86
        public static readonly Color Accent = Gfx.Accent;                     // roxo do ponto de status
        public static readonly Color Rec = Gfx.Hot;                           // vermelho do ZetaX
        public static readonly Color Play = Gfx.Accent;

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            GraphicsPath p = new GraphicsPath();
            float d = Math.Max(1, Math.Min(rad * 2, Math.Min(r.Width, r.Height)));
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static Color Mix(Color a, Color b, float t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        public static void FillRound(Graphics g, RectangleF r, float rad, Color fill, Color border)
        {
            using (GraphicsPath p = Round(r, rad))
            {
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, p);
                if (border != Color.Empty) using (Pen pen = new Pen(border)) g.DrawPath(pen, p);
            }
        }

        // som de "hover" com limite de frequencia (igual ao ZetaX)
        static DateTime lastHover;
        public static void HoverSound()
        {
            DateTime now = DateTime.Now;
            if ((now - lastHover).TotalMilliseconds < 40) return;
            lastHover = now;
            Sfx.Play(Sfx.Hover);
        }

        public static void DrawGlyph(Graphics g, string glyph, RectangleF r, Color c)
        {
            float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2, s = Math.Min(r.Width, r.Height);
            using (SolidBrush br = new SolidBrush(c))
            using (Pen pen = new Pen(c, Math.Max(1.4f, s * 0.075f)))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                float l = cx - s * 0.36f, t = cy - s * 0.30f, rr = cx + s * 0.36f, b = cy + s * 0.30f;
                switch (glyph)
                {
                    case "rec":
                        g.FillEllipse(br, cx - s * 0.28f, cy - s * 0.28f, s * 0.56f, s * 0.56f);
                        break;
                    case "stop":
                        using (GraphicsPath p = Round(new RectangleF(cx - s * 0.24f, cy - s * 0.24f, s * 0.48f, s * 0.48f), s * 0.07f))
                            g.FillPath(br, p);
                        break;
                    case "play":
                        using (GraphicsPath tri = new GraphicsPath())
                        {
                            tri.AddPolygon(new PointF[] {
                                new PointF(cx - s * 0.20f, cy - s * 0.30f),
                                new PointF(cx + s * 0.30f, cy),
                                new PointF(cx - s * 0.20f, cy + s * 0.30f) });
                            using (Pen jp = new Pen(c, s * 0.08f)) { jp.LineJoin = LineJoin.Round; g.DrawPath(jp, tri); }
                            g.FillPath(br, tri);
                        }
                        break;
                    case "home":
                        g.DrawEllipse(pen, cx - s * 0.32f, cy - s * 0.32f, s * 0.64f, s * 0.64f);
                        g.FillEllipse(br, cx - s * 0.13f, cy - s * 0.13f, s * 0.26f, s * 0.26f);
                        break;
                    case "lib":
                        for (int i = -1; i <= 1; i++)
                        {
                            float y = cy + i * s * 0.22f;
                            g.FillEllipse(br, l - s * 0.04f, y - s * 0.05f, s * 0.10f, s * 0.10f);
                            g.DrawLine(pen, l + s * 0.18f, y, rr, y);
                        }
                        break;
                    case "gear":
                        for (int i = 0; i < 8; i++)
                        {
                            double a = i * Math.PI / 4;
                            float ca = (float)Math.Cos(a), sa = (float)Math.Sin(a);
                            g.DrawLine(pen, cx + ca * s * 0.27f, cy + sa * s * 0.27f, cx + ca * s * 0.37f, cy + sa * s * 0.37f);
                        }
                        g.DrawEllipse(pen, cx - s * 0.25f, cy - s * 0.25f, s * 0.50f, s * 0.50f);
                        g.DrawEllipse(pen, cx - s * 0.09f, cy - s * 0.09f, s * 0.18f, s * 0.18f);
                        break;
                    case "open":
                        g.DrawPolygon(pen, new PointF[] {
                            new PointF(l, t), new PointF(l + s * 0.24f, t), new PointF(l + s * 0.32f, t + s * 0.10f),
                            new PointF(rr, t + s * 0.10f), new PointF(rr, b), new PointF(l, b) });
                        g.DrawLine(pen, l, t + s * 0.22f, rr, t + s * 0.22f);
                        break;
                    case "save":
                        g.DrawPolygon(pen, new PointF[] {
                            new PointF(l, t), new PointF(rr - s * 0.14f, t), new PointF(rr, t + s * 0.14f),
                            new PointF(rr, b), new PointF(l, b) });
                        g.DrawRectangle(pen, l + s * 0.16f, t, s * 0.34f, s * 0.18f);
                        g.DrawRectangle(pen, l + s * 0.14f, cy + s * 0.06f, (rr - l) - s * 0.28f, b - (cy + s * 0.06f));
                        break;
                    case "exe":
                        PointF[] bolt = {
                            new PointF(0.08f, -0.40f), new PointF(-0.24f, 0.06f), new PointF(-0.01f, 0.06f),
                            new PointF(-0.09f, 0.40f), new PointF(0.25f, -0.08f), new PointF(0.02f, -0.08f) };
                        for (int i = 0; i < bolt.Length; i++) bolt[i] = new PointF(cx + bolt[i].X * s, cy + bolt[i].Y * s);
                        g.FillPolygon(br, bolt);
                        break;
                    case "load":
                        g.DrawLine(pen, cx, t - s * 0.04f, cx, cy + s * 0.10f);
                        g.DrawLines(pen, new PointF[] { new PointF(cx - s * 0.16f, cy - s * 0.06f), new PointF(cx, cy + s * 0.10f), new PointF(cx + s * 0.16f, cy - s * 0.06f) });
                        g.DrawLines(pen, new PointF[] { new PointF(l, cy + s * 0.12f), new PointF(l, b), new PointF(rr, b), new PointF(rr, cy + s * 0.12f) });
                        break;
                    case "trash":
                        g.DrawLine(pen, l, t + s * 0.06f, rr, t + s * 0.06f);
                        g.DrawLine(pen, cx - s * 0.10f, t - s * 0.04f, cx + s * 0.10f, t - s * 0.04f);
                        g.DrawPolygon(pen, new PointF[] {
                            new PointF(l + s * 0.08f, t + s * 0.06f), new PointF(rr - s * 0.08f, t + s * 0.06f),
                            new PointF(rr - s * 0.13f, b + s * 0.04f), new PointF(l + s * 0.13f, b + s * 0.04f) });
                        break;
                    case "code":   // </>
                        g.DrawLines(pen, new PointF[] { new PointF(cx - s * 0.16f, cy - s * 0.22f), new PointF(cx - s * 0.36f, cy), new PointF(cx - s * 0.16f, cy + s * 0.22f) });
                        g.DrawLines(pen, new PointF[] { new PointF(cx + s * 0.16f, cy - s * 0.22f), new PointF(cx + s * 0.36f, cy), new PointF(cx + s * 0.16f, cy + s * 0.22f) });
                        g.DrawLine(pen, cx + s * 0.07f, cy - s * 0.30f, cx - s * 0.07f, cy + s * 0.30f);
                        break;
                    case "paste":  // prancheta
                        using (GraphicsPath p = Round(new RectangleF(l + s * 0.04f, t + s * 0.02f, (rr - l) - s * 0.08f, b - t - s * 0.02f), s * 0.07f))
                            g.DrawPath(pen, p);
                        using (GraphicsPath p = Round(new RectangleF(cx - s * 0.13f, t - s * 0.06f, s * 0.26f, s * 0.14f), s * 0.04f))
                        {
                            g.FillPath(br, p);
                        }
                        g.DrawLine(pen, cx - s * 0.13f, cy + s * 0.04f, cx + s * 0.13f, cy + s * 0.04f);
                        g.DrawLine(pen, cx - s * 0.13f, cy + s * 0.18f, cx + s * 0.06f, cy + s * 0.18f);
                        break;
                    case "mini":
                        g.DrawRectangle(pen, cx - s * 0.30f, cy - s * 0.02f, s * 0.60f, s * 0.22f);
                        break;
                    case "expand":
                        g.DrawRectangle(pen, cx - s * 0.30f, cy - s * 0.24f, s * 0.60f, s * 0.48f);
                        g.DrawLine(pen, cx - s * 0.30f, cy - s * 0.10f, cx + s * 0.30f, cy - s * 0.10f);
                        break;
                    case "min":
                        g.DrawLine(pen, cx - s * 0.2f, cy, cx + s * 0.2f, cy);
                        break;
                    case "close":
                        g.DrawLine(pen, cx - s * 0.18f, cy - s * 0.18f, cx + s * 0.18f, cy + s * 0.18f);
                        g.DrawLine(pen, cx + s * 0.18f, cy - s * 0.18f, cx - s * 0.18f, cy + s * 0.18f);
                        break;
                }
            }
        }
    }

    class ToggleRow : Control
    {
        public string Description = "";
        public Font DescFont;
        public float Zoom = 1;
        public event Action Changed;
        bool isOn, hover;

        public ToggleRow()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
        }

        public bool Checked
        {
            get { return isOn; }
            set { if (isOn == value) return; isOn = value; Invalidate(); if (Changed != null) Changed(); }
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Theme.HoverSound(); Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { Checked = !Checked; Sfx.Play(Sfx.Click); }
            base.OnMouseDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Bg);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Theme.FillRound(g, r, 8 * Zoom, hover ? Theme.Panel : Theme.Bg, hover ? Theme.Dim : Theme.Border);

            int pad = (int)(12 * Zoom);
            float sw = 36 * Zoom, sh = 18 * Zoom;
            RectangleF sr = new RectangleF(Width - pad - sw, (Height - sh) / 2, sw, sh);
            Theme.FillRound(g, sr, sh / 2, isOn ? Theme.Text : Theme.Bg, isOn ? Theme.Text : Theme.Dim);
            float k = sh - 6 * Zoom;
            float kx = isOn ? sr.Right - k - 3 * Zoom : sr.X + 3 * Zoom;
            using (SolidBrush b = new SolidBrush(isOn ? Theme.Bg : Theme.Dim))
                g.FillEllipse(b, kx, sr.Y + 3 * Zoom, k, k);

            Rectangle tr = new Rectangle(pad, 0, (int)(sr.X - pad * 2), Height);
            Color tc = isOn || hover ? Theme.Text : Theme.Mix(Theme.Muted, Theme.Text, 0.5f);
            int h2 = Height / 2;
            TextRenderer.DrawText(g, Text, Font, new Rectangle(tr.X, 0, tr.Width, h2 + (int)(2 * Zoom)), tc,
                TextFormatFlags.Left | TextFormatFlags.Bottom | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, Description, DescFont ?? Font, new Rectangle(tr.X, h2 + (int)(3 * Zoom), tr.Width, h2), Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }
    }
}
