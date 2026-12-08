// Zeta Task - visual no mesmo estilo do ZetaX (preto puro, monocromatico, cor so em detalhes)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace ZetaTask
{
    static class Gfx
    {
        public static readonly Color Accent = Color.FromArgb(150, 100, 255);   // ponto de status "tocando"
        public static readonly Color Bright = Color.FromArgb(232, 232, 236);   // valores e controles ativos
        public static readonly Color White = Color.FromArgb(242, 242, 245);    // nome no topo
        public static readonly Color Dim = Color.FromArgb(138, 138, 146);      // rotulos
        public static readonly Color Faint = Color.FromArgb(78, 78, 86);       // detalhes apagados
        public static readonly Color Rule = Color.FromArgb(36, 36, 42);        // trilhos e bordas
        public static readonly Color Hot = Color.FromArgb(255, 16, 53);        // gravando
        public static readonly Color Red = Color.FromArgb(255, 16, 53);        // vermelho do logo
        public static readonly Color Bg = Color.FromArgb(0, 0, 0);

        public static readonly FontFamily Family = Pick("Segoe UI");
        public static readonly FontFamily Light = Pick("Segoe UI Light", "Segoe UI");
        public static readonly FontFamily Semi = Pick("Segoe UI Semibold", "Segoe UI");
        public static readonly FontFamily Num = Pick("Bahnschrift Light", "Bahnschrift", "Segoe UI Light");
        public static readonly FontFamily NumMed = Pick("Bahnschrift", "Segoe UI");

        static FontFamily Pick(params string[] names)
        {
            foreach (string n in names)
                try { return new FontFamily(n); } catch (ArgumentException) { }
            return FontFamily.GenericSansSerif;
        }

        // ---------- logo ZT (vetorial, mesmo traco do ZX) ----------
        static readonly PointF[] ZPts = {
            new PointF(197, 425), new PointF(593, 425), new PointF(593, 515), new PointF(367, 782), new PointF(593, 782),
            new PointF(593, 887), new PointF(191, 887), new PointF(191, 803), new PointF(217, 770), new PointF(434, 520), new PointF(197, 520) };
        static readonly PointF[] TPts = {
            new PointF(619, 425), new PointF(1052, 425), new PointF(1052, 520), new PointF(895, 520),
            new PointF(895, 887), new PointF(776, 887), new PointF(776, 520), new PointF(619, 520) };
        const float LX = 191, LY = 425, LW = 861, LH = 462;

        public static float LogoWidth(float height) { return height * LW / LH; }

        public static void Logo(Graphics g, float x, float y, float height, Color c)
        {
            float k = height / LH;
            LogoShape(g, ZPts, c, x, y, k);
            LogoShape(g, TPts, c, x, y, k);
        }

        static void LogoShape(Graphics g, PointF[] src, Color c, float x, float y, float k)
        {
            PointF[] pts = new PointF[src.Length];
            for (int i = 0; i < src.Length; i++) pts[i] = new PointF(x + (src[i].X - LX) * k, y + (src[i].Y - LY) * k);
            using (SolidBrush b = new SolidBrush(c)) g.FillPolygon(b, pts);
        }

        // fontes em pixels de desenho (a escala vem do ScaleTransform)
        static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();

        public static Font F(FontFamily fam, float pt, FontStyle st)
        {
            string k = fam.Name + "|" + pt + "|" + (int)st;
            Font f;
            if (!fonts.TryGetValue(k, out f)) { f = new Font(fam, pt * 96f / 72f, st, GraphicsUnit.Pixel); fonts[k] = f; }
            return f;
        }

        public static Color Mix(Color a, Color b, float t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return Color.FromArgb((int)(a.A + (b.A - a.A) * t), (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        public static void Text(Graphics g, string s, float pt, Color c, RectangleF r, StringAlignment align, FontStyle st = FontStyle.Regular, FontFamily fam = null)
        {
            Font f = F(fam ?? Family, pt, st);
            using (SolidBrush b = new SolidBrush(c))
            using (StringFormat sf = (StringFormat)StringFormat.GenericTypographic.Clone())
            {
                sf.Alignment = align;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags |= StringFormatFlags.NoWrap;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                g.DrawString(s, f, b, r, sf);
            }
        }

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            GraphicsPath p = new GraphicsPath();
            float d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Line(Graphics g, float x1, float x2, float y, Color c, int alpha)
        {
            using (LinearGradientBrush br = new LinearGradientBrush(new PointF(x1, y), new PointF(x2, y), Color.Transparent, Color.Transparent))
            {
                ColorBlend cb = new ColorBlend();
                cb.Colors = new Color[] { Color.FromArgb(0, c), Color.FromArgb(alpha, c), Color.FromArgb(alpha, c), Color.FromArgb(0, c) };
                cb.Positions = new float[] { 0f, 0.15f, 0.85f, 1f };
                br.InterpolationColors = cb;
                using (Pen p = new Pen(br, 1)) g.DrawLine(p, x1, y, x2, y);
            }
        }

        // fundo preto com borda quase invisivel (acende quando ativo)
        public static void Background(Graphics g, int w, int h, Color accent, float glow)
        {
            using (SolidBrush b = new SolidBrush(Bg)) g.FillRectangle(b, 0, 0, w, h);
            Color border = glow > 0.35f ? Color.FromArgb(70, accent) : Rule;
            using (Pen p = new Pen(border)) g.DrawRectangle(p, 0, 0, w - 1, h - 1);
        }
    }

    // Sons curtos gerados em memoria (mesmos do ZetaX)
    static class Sfx
    {
        [DllImport("winmm.dll")] static extern bool PlaySound(IntPtr sound, IntPtr hmod, uint flags);
        const uint SND_ASYNC = 0x1, SND_NODEFAULT = 0x2, SND_MEMORY = 0x4;
        const int Rate = 44100;

        public static readonly IntPtr Hover = Pin(Make(0.045, delegate (double t) { return 0.045 * Env(t, 0.0015, 0.007) * (Sin(2600, t) + 0.25 * Sin(5200, t)); }));
        public static readonly IntPtr Click = Pin(Make(0.07, delegate (double t) { return 0.11 * Env(t, 0.001, 0.012) * (Sin(1500, t) + 0.3 * Sin(3000, t)); }));
        public static readonly IntPtr Detent = Pin(Make(0.03, delegate (double t) { return 0.03 * Env(t, 0.001, 0.004) * Sin(3300, t); }));
        public static readonly IntPtr On = Pin(Make(0.36, delegate (double t) { return Note(t, 660, 0, 0.14) + Note(t, 990, 0.075, 0.13); }));
        public static readonly IntPtr Off = Pin(Make(0.36, delegate (double t) { return Note(t, 880, 0, 0.12) + Note(t, 587, 0.075, 0.11); }));

        public static bool Enabled = true;

        public static void Play(IntPtr sound)
        {
            if (!Enabled) return;
            PlaySound(sound, IntPtr.Zero, SND_MEMORY | SND_ASYNC | SND_NODEFAULT);
        }

        static double Sin(double f, double t) { return Math.Sin(2 * Math.PI * f * t); }

        static double Env(double t, double attack, double tau)
        {
            if (t < 0) return 0;
            double a = t < attack ? t / attack : 1;
            return a * Math.Exp(-Math.Max(0, t - attack) / tau);
        }

        static double Note(double t, double f, double start, double amp)
        {
            double u = t - start;
            if (u < 0) return 0;
            return amp * Env(u, 0.004, 0.085) * (Sin(f, u) + 0.18 * Sin(f * 2, u));
        }

        static byte[] Make(double seconds, Func<double, double> sample)
        {
            int n = (int)(Rate * seconds);
            using (MemoryStream ms = new MemoryStream())
            using (BinaryWriter w = new BinaryWriter(ms))
            {
                w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n * 2);
                w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16);
                w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
                w.Write(Encoding.ASCII.GetBytes("data")); w.Write(n * 2);
                for (int i = 0; i < n; i++)
                {
                    double t = (double)i / Rate;
                    double fade = Math.Min(1, (seconds - t) / 0.006);
                    double v = Math.Max(-1, Math.Min(1, sample(t) * fade));
                    w.Write((short)(v * 32767));
                }
                w.Flush();
                return ms.ToArray();
            }
        }

        static IntPtr Pin(byte[] data)
        {
            return GCHandle.Alloc(data, GCHandleType.Pinned).AddrOfPinnedObject();
        }
    }
}
