// Zeta Task - botoes, slider com -/+, seletor de idioma e janela de colar codigo
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ZetaTask
{
    enum BtnStyle { Card, Flat, Tab }

    // Botao limpo: superficie escura, borda fina, icone pequeno + texto lado a lado.
    class IconButton : Control
    {
        public string Glyph = "";
        public Color GlyphColor = Theme.Text;
        public bool Active, Danger;
        public BtnStyle Style = BtnStyle.Card;
        public float GlyphSize = 15;
        public string Hint;          // texto discreto na direita (ex.: "F8")
        public Font HintFont;
        public float Zoom = 1;
        bool hover, press;

        public IconButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; if (Enabled) Theme.HoverSound(); Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; press = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { press = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { press = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { hover = false; press = false; Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Style == BtnStyle.Tab ? Theme.Side : Theme.Bg);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            float rad = Math.Min(10 * Zoom, Height / 2.8f);

            if (Style == BtnStyle.Card)
            {
                Color bg = !Enabled ? Theme.Bg : press ? Theme.PanelPress : hover ? Theme.PanelHover : Theme.Panel;
                if (Active) bg = Theme.Mix(bg, GlyphColor, 0.12f);
                Color border = Active ? Theme.Mix(Theme.Border, GlyphColor, 0.7f)
                             : (Enabled && hover ? Theme.Mix(Theme.Border, Theme.Muted, 0.35f) : Theme.Border);
                Theme.FillRound(g, r, rad, bg, border);
            }
            else if (Style == BtnStyle.Flat)
            {
                if (Enabled && (hover || press))
                    Theme.FillRound(g, r, 6 * Zoom, Danger ? Color.FromArgb(200, 14, 45) : (press ? Theme.PanelPress : Theme.PanelHover), Color.Empty);
            }
            else
            {
                if (Active) Theme.FillRound(g, r, rad, Theme.PanelHover, Color.Empty);
                else if (hover) Theme.FillRound(g, r, rad, Theme.Panel, Color.Empty);
                if (Active)
                    using (SolidBrush b = new SolidBrush(Theme.Text))
                        g.FillRectangle(b, 0, Height * 0.30f, 2 * Zoom, Height * 0.40f);
            }

            Color gc;
            if (!Enabled) gc = Theme.Mix(Theme.Border, Theme.Dim, 0.7f);
            else if (Style == BtnStyle.Tab) gc = Active ? Theme.Text : (hover ? Theme.Muted : Theme.Dim);
            else if (Style == BtnStyle.Flat) gc = (Danger && hover) ? Color.White : (hover ? Theme.Text : Theme.Dim);
            else gc = GlyphColor;
            Color tc = !Enabled ? Theme.Dim : (hover || Active ? Theme.Text : Theme.Mix(Theme.Muted, Theme.Text, 0.75f));

            float gs = string.IsNullOrEmpty(Glyph) ? 0 : GlyphSize * Zoom;
            if (string.IsNullOrEmpty(Text))
            {
                Theme.DrawGlyph(g, Glyph, new RectangleF((Width - gs) / 2, (Height - gs) / 2, gs, gs), gc);
                return;
            }

            Size ts = TextRenderer.MeasureText(g, Text, Font, Size.Empty, TextFormatFlags.NoPadding);
            float gap = gs > 0 ? 8 * Zoom : 0;
            float total = gs + gap + ts.Width;
            float x = (Width - total) / 2;
            if (gs > 0) Theme.DrawGlyph(g, Glyph, new RectangleF(x, (Height - gs) / 2, gs, gs), gc);
            TextRenderer.DrawText(g, Text, Font, new Rectangle((int)(x + gs + gap), 0, ts.Width + 4, Height), tc,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            if (!string.IsNullOrEmpty(Hint) && HintFont != null)
                TextRenderer.DrawText(g, Hint, HintFont, new Rectangle(0, 0, Width - (int)(16 * Zoom), Height),
                    Enabled ? Theme.Dim : Theme.Border, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    // Slider com botoes - e + nas pontas (clique, segure para repetir, arraste, roda do mouse).
    // Com altura pequena (modo compacto) vira:  [-]  Vel. 1x  [+]
    class SliderRow : Control
    {
        public string Label = "";
        public string[] Items = new string[0];
        public Font ValueFont;
        public float Zoom = 1;
        public event Action Changed;
        int index, hoverPart, pressPart;   // partes: 1 = menos, 2 = mais, 3 = barra
        bool dragging, hoverAny;
        readonly Timer repeat = new Timer();
        int repeatDir;

        public SliderRow()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            repeat.Tick += delegate { repeat.Interval = 70; Step(repeatDir); };
        }

        public int Index
        {
            get { return index; }
            set
            {
                int v = Math.Max(0, Math.Min(Items.Length - 1, value));
                if (v == index) return;
                index = v; Invalidate();
                if (Changed != null) Changed();
            }
        }

        bool Small { get { return Height < 46 * Zoom; } }

        float Btn { get { return Small ? Height - 10 * Zoom : 26 * Zoom; } }
        RectangleF MinusRect { get { float b = Btn; return Small ? new RectangleF(5 * Zoom, (Height - b) / 2, b, b) : new RectangleF(10 * Zoom, Height - b - 10 * Zoom, b, b); } }
        RectangleF PlusRect { get { float b = Btn; return Small ? new RectangleF(Width - 5 * Zoom - b, (Height - b) / 2, b, b) : new RectangleF(Width - 10 * Zoom - b, Height - b - 10 * Zoom, b, b); } }
        RectangleF TrackRect
        {
            get
            {
                if (Small) return RectangleF.Empty;
                RectangleF m = MinusRect, p = PlusRect;
                return new RectangleF(m.Right + 14 * Zoom, m.Y, p.X - 14 * Zoom - (m.Right + 14 * Zoom), m.Height);
            }
        }

        int PartAt(Point pt)
        {
            if (RectangleF.Inflate(MinusRect, 3, 3).Contains(pt)) return 1;
            if (RectangleF.Inflate(PlusRect, 3, 3).Contains(pt)) return 2;
            RectangleF t = TrackRect;
            if (!t.IsEmpty && RectangleF.Inflate(t, 8 * Zoom, 4).Contains(pt)) return 3;
            return 0;
        }

        void Step(int d)
        {
            int before = index;
            Index = index + d;
            if (index != before) Sfx.Play(Sfx.Detent);
            else repeat.Stop();
        }

        void SetFromX(float x)
        {
            RectangleF t = TrackRect;
            if (t.IsEmpty || Items.Length < 2) return;
            int before = index;
            Index = (int)Math.Round((x - t.X) / t.Width * (Items.Length - 1));
            if (index != before) Sfx.Play(Sfx.Detent);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (!Enabled || e.Button != MouseButtons.Left) return;
            pressPart = PartAt(e.Location);
            if (pressPart == 1 || pressPart == 2)
            {
                repeatDir = pressPart == 1 ? -1 : 1;
                Step(repeatDir);
                repeat.Interval = 380;
                repeat.Start();
            }
            else if (pressPart == 3) { dragging = true; Capture = true; Sfx.Play(Sfx.Click); SetFromX(e.X); }
            Invalidate();
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragging) { SetFromX(e.X); return; }
            int p = PartAt(e.Location);
            if (p != hoverPart) { hoverPart = p; if (p != 0) Theme.HoverSound(); Cursor = p != 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            dragging = false; Capture = false; repeat.Stop(); pressPart = 0; Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnMouseEnter(EventArgs e) { hoverAny = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hoverAny = false; hoverPart = 0; repeat.Stop(); Invalidate(); base.OnMouseLeave(e); }
        protected override void OnEnabledChanged(EventArgs e) { hoverAny = false; hoverPart = 0; repeat.Stop(); Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (Enabled) Step(e.Delta > 0 ? 1 : -1);
            base.OnMouseWheel(e);
        }

        void DrawStepBtn(Graphics g, RectangleF r, bool plus, int part)
        {
            bool can = Enabled && (plus ? index < Items.Length - 1 : index > 0);
            bool h = can && hoverPart == part, p = can && pressPart == part;
            Color fill = p ? Theme.PanelPress : h ? Theme.PanelHover : Theme.Bg;
            Theme.FillRound(g, r, Math.Min(7 * Zoom, r.Height / 2.6f), fill, h ? Theme.Mix(Theme.Border, Theme.Muted, 0.35f) : Theme.Border);
            Color c = can ? (h ? Theme.Text : Theme.Muted) : Theme.Mix(Theme.Border, Theme.Dim, 0.6f);
            float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2, s = r.Width * 0.22f;
            using (Pen pen = new Pen(c, Math.Max(1.4f, 1.6f * Zoom)))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                g.DrawLine(pen, cx - s, cy, cx + s, cy);
                if (plus) g.DrawLine(pen, cx, cy - s, cx, cy + s);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Theme.Bg);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Theme.FillRound(g, r, Math.Min(10 * Zoom, Height / 2.8f), Theme.Panel,
                Enabled && hoverAny ? Theme.Mix(Theme.Border, Theme.Muted, 0.25f) : Theme.Border);

            string v = Items.Length > 0 ? Items[index] : "";
            Font vf = ValueFont ?? Font;
            Color lc = Enabled ? Theme.Muted : Theme.Dim, vc = Enabled ? Theme.Text : Theme.Dim;

            DrawStepBtn(g, MinusRect, false, 1);
            DrawStepBtn(g, PlusRect, true, 2);

            if (Small)
            {
                RectangleF m = MinusRect, p = PlusRect;
                Rectangle mid = new Rectangle((int)m.Right, 0, (int)(p.X - m.Right), Height);
                Size ls = TextRenderer.MeasureText(g, Label + " ", Font, Size.Empty, TextFormatFlags.NoPadding);
                Size vs = TextRenderer.MeasureText(g, v, vf, Size.Empty, TextFormatFlags.NoPadding);
                int x = mid.X + (mid.Width - ls.Width - vs.Width) / 2;
                TextRenderer.DrawText(g, Label, Font, new Rectangle(x, 0, ls.Width, Height), lc, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, v, vf, new Rectangle(x + ls.Width, 0, vs.Width + 2, Height), vc, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                return;
            }

            int pad = (int)(12 * Zoom);
            Rectangle top = new Rectangle(pad, (int)(6 * Zoom), Width - pad * 2, (int)(22 * Zoom));
            TextRenderer.DrawText(g, Label, Font, top, lc, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, v, vf, top, vc, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            // barra: trilho fino, marcas de cada valor, preenchimento ate a bolinha
            RectangleF t = TrackRect;
            float y = t.Y + t.Height / 2;
            float kx = Items.Length > 1 ? t.X + t.Width * index / (Items.Length - 1) : t.X;
            using (Pen pen = new Pen(Theme.Border, 2f * Zoom)) { pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; g.DrawLine(pen, t.X, y, t.Right, y); }
            using (SolidBrush b = new SolidBrush(Theme.Mix(Theme.Border, Theme.Dim, 0.7f)))
                for (int i = 0; i < Items.Length; i++)
                {
                    float tx = t.X + t.Width * i / Math.Max(1, Items.Length - 1);
                    g.FillEllipse(b, tx - 1.5f * Zoom, y - 1.5f * Zoom, 3 * Zoom, 3 * Zoom);
                }
            if (kx > t.X)
                using (Pen pen = new Pen(Enabled ? Theme.Text : Theme.Dim, 2f * Zoom)) { pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; g.DrawLine(pen, t.X, y, kx, y); }
            float kr = (5f + (hoverPart == 3 || dragging ? 1.3f : 0)) * Zoom, ring = kr + 2.5f * Zoom;
            using (SolidBrush b = new SolidBrush(Theme.Panel)) g.FillEllipse(b, kx - ring, y - ring, ring * 2, ring * 2);
            using (SolidBrush b = new SolidBrush(Enabled ? Theme.Text : Theme.Dim)) g.FillEllipse(b, kx - kr, y - kr, kr * 2, kr * 2);
        }
    }

    // Seletor segmentado (idioma)
    class Segmented : Control
    {
        public string[] Items = new string[0];
        public float Zoom = 1;
        public event Action Changed;
        int index, hoverIdx = -1;

        public Segmented()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
        }

        public int Index
        {
            get { return index; }
            set { int v = Math.Max(0, Math.Min(Items.Length - 1, value)); if (v == index) return; index = v; Invalidate(); if (Changed != null) Changed(); }
        }

        int At(int x) { return Items.Length == 0 ? -1 : Math.Max(0, Math.Min(Items.Length - 1, x * Items.Length / Math.Max(1, Width))); }

        protected override void OnMouseMove(MouseEventArgs e) { int h = At(e.X); if (h != hoverIdx) { hoverIdx = h; Theme.HoverSound(); Invalidate(); } base.OnMouseMove(e); }
        protected override void OnMouseLeave(EventArgs e) { hoverIdx = -1; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { int i = At(e.X); if (i != index) { Sfx.Play(Sfx.Click); Index = i; } }
            base.OnMouseDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Bg);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Theme.FillRound(g, r, Math.Min(9 * Zoom, Height / 2.8f), Theme.Bg, Theme.Border);
            float w = (Width - 6 * Zoom) / Math.Max(1, Items.Length);
            for (int i = 0; i < Items.Length; i++)
            {
                RectangleF s = new RectangleF(3 * Zoom + i * w, 3 * Zoom, w, Height - 6 * Zoom);
                if (i == index) Theme.FillRound(g, s, Math.Min(7 * Zoom, s.Height / 2.8f), Theme.PanelHover, Color.Empty);
                Color c = i == index ? Theme.Text : (i == hoverIdx ? Theme.Mix(Theme.Muted, Theme.Text, 0.6f) : Theme.Muted);
                TextRenderer.DrawText(g, Items[i], Font, Rectangle.Round(s), c,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
        }
    }

    // Janela escura para colar um codigo de gravacao
    class CodeDialog : Form
    {
        readonly TextBox box = new TextBox();
        readonly float S;
        readonly Font fTitle, fSmall;
        public string Code { get { return box.Text; } }

        int P(float v) { return (int)Math.Round(v * S); }

        public CodeDialog(float scale, string initial)
        {
            S = scale;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            TopMost = true;
            BackColor = Theme.Bg;
            Opacity = 0.97;
            KeyPreview = true;
            DoubleBuffered = true;
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(P(460), P(224));
            fTitle = new Font(Gfx.Semi, 14 * S, FontStyle.Regular, GraphicsUnit.Pixel);
            fSmall = new Font(Gfx.Family, 11.5f * S, FontStyle.Regular, GraphicsUnit.Pixel);

            box.Multiline = true;
            box.MaxLength = int.MaxValue;   // padrao do TextBox corta em 32767 caracteres
            box.WordWrap = true;
            box.BorderStyle = BorderStyle.None;
            box.BackColor = Theme.Panel;
            box.ForeColor = Theme.Text;
            box.Font = new Font("Consolas", 11.5f * S, FontStyle.Regular, GraphicsUnit.Pixel);
            box.Bounds = new Rectangle(P(28), P(76), P(404), P(76));
            box.Text = initial ?? "";
            box.KeyDown += delegate (object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; DialogResult = DialogResult.OK; }
                else if (e.Control && e.KeyCode == Keys.A) { box.SelectAll(); e.SuppressKeyPress = true; }
            };
            Controls.Add(box);

            IconButton ok = new IconButton();
            ok.Glyph = "load"; ok.Text = L.T("code.import"); ok.Font = fSmall; ok.Zoom = S;
            ok.Bounds = new Rectangle(P(316), P(174), P(128), P(34));
            ok.Click += delegate { Sfx.Play(Sfx.Click); DialogResult = DialogResult.OK; };
            Controls.Add(ok);

            IconButton cancel = new IconButton();
            cancel.Text = L.T("code.cancel"); cancel.Font = fSmall; cancel.Zoom = S;
            cancel.Bounds = new Rectangle(P(196), P(174), P(112), P(34));
            cancel.Click += delegate { Sfx.Play(Sfx.Click); DialogResult = DialogResult.Cancel; };
            Controls.Add(cancel);
        }

        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ClassStyle |= 0x20000; return cp; }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            box.Focus();
            box.SelectAll();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; return; }
            base.OnKeyDown(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                Native.ReleaseCapture();
                Native.SendMessage(Handle, Native.WM_NCLBUTTONDOWN, new IntPtr(Native.HTCAPTION), IntPtr.Zero);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Bg);
            using (Pen p = new Pen(Theme.Border)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
            TextRenderer.DrawText(g, L.T("code.title"), fTitle, new Rectangle(P(20), P(16), P(420), P(22)), Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, L.T("code.hint"), fSmall, new Rectangle(P(20), P(38), P(420), P(20)), Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            Theme.FillRound(g, new RectangleF(P(16) + 0.5f, P(66) + 0.5f, P(428) - 1, P(96) - 1), P(10), Theme.Panel, Theme.Border);
        }
    }
}
