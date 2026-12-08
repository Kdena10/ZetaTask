// Zeta Task - codigo de compartilhamento: a gravacao inteira vira um texto "ZT1-..."
// Formato: varints compactos (tempo em ms, posicoes em delta) -> Deflate -> Base64 (seguro para URL/chat)
using System;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace ZetaTask
{
    static class ShareCode
    {
        public const string Prefix = "ZT1-";
        const int MaxEvents = 5000000;
        const long MaxRaw = 128L * 1024 * 1024;

        public static bool Looks(string s)
        {
            return s != null && s.Trim().StartsWith(Prefix, StringComparison.OrdinalIgnoreCase);
        }

        public static string Encode(Macro m)
        {
            byte[] raw;
            using (MemoryStream ms = new MemoryStream())
            {
                W(ms, (ulong)Math.Max(1, Math.Round(m.Speed * 100)));
                W(ms, (ulong)Math.Max(0, m.Repeat));
                W(ms, (ulong)m.Events.Count);
                long lastMs = 0;
                int lx = 0, ly = 0;
                foreach (MacroEvent e in m.Events)
                {
                    long dt = Math.Max(0, (e.T + 500) / 1000 - lastMs);
                    lastMs += dt;
                    int type = (int)e.Type & 7;
                    if (dt < 31) ms.WriteByte((byte)(type | ((int)dt << 3)));
                    else { ms.WriteByte((byte)(type | (31 << 3))); W(ms, (ulong)dt); }

                    if (e.Type == EvType.KeyDown || e.Type == EvType.KeyUp)
                    {
                        W(ms, (ulong)Math.Max(0, e.Data));
                        W(ms, (ulong)Math.Max(0, e.X));
                        ms.WriteByte((byte)(e.Flags & 0xFF));
                    }
                    else
                    {
                        Z(ms, e.X - lx); Z(ms, e.Y - ly);
                        lx = e.X; ly = e.Y;
                        if (e.Type == EvType.Down || e.Type == EvType.Up) ms.WriteByte((byte)e.Data);
                        else if (e.Type == EvType.Wheel || e.Type == EvType.HWheel) Z(ms, e.Data);
                    }
                }
                raw = ms.ToArray();
            }

            byte[] packed;
            using (MemoryStream o = new MemoryStream())
            {
                using (DeflateStream ds = new DeflateStream(o, CompressionMode.Compress)) ds.Write(raw, 0, raw.Length);
                packed = o.ToArray();
            }
            return Prefix + Convert.ToBase64String(packed).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        public static Macro Decode(string code)
        {
            if (code == null) throw new FormatException();
            string s = code.Trim();
            if (s.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)) s = s.Substring(Prefix.Length);
            StringBuilder clean = new StringBuilder(s.Length);
            foreach (char c in s) if (!char.IsWhiteSpace(c)) clean.Append(c);   // aceita codigo quebrado em linhas
            s = clean.ToString().Replace('-', '+').Replace('_', '/');
            while (s.Length % 4 != 0) s += "=";
            byte[] packed = Convert.FromBase64String(s);

            byte[] raw;
            using (MemoryStream input = new MemoryStream(packed))
            using (DeflateStream ds = new DeflateStream(input, CompressionMode.Decompress))
            using (MemoryStream o = new MemoryStream())
            {
                byte[] buf = new byte[81920];
                int got;
                while ((got = ds.Read(buf, 0, buf.Length)) > 0)
                {
                    o.Write(buf, 0, got);
                    if (o.Length > MaxRaw) throw new FormatException();
                }
                raw = o.ToArray();
            }

            int p = 0;
            Macro m = new Macro();
            m.Speed = R(raw, ref p) / 100.0;
            m.Repeat = (int)R(raw, ref p);
            long n = (long)R(raw, ref p);
            if (n < 0 || n > MaxEvents || m.Speed <= 0) throw new FormatException();
            long t = 0;
            int x = 0, y = 0;
            for (long i = 0; i < n; i++)
            {
                byte h = raw[p++];
                int type = h & 7;
                if (type > 6) throw new FormatException();
                long dt = h >> 3;
                if (dt == 31) dt = (long)R(raw, ref p);
                t += dt;
                MacroEvent e = new MacroEvent();
                e.T = t * 1000;
                e.Type = (EvType)type;
                if (e.Type == EvType.KeyDown || e.Type == EvType.KeyUp)
                {
                    e.Data = (int)R(raw, ref p);
                    e.X = (int)R(raw, ref p);
                    e.Flags = raw[p++];
                }
                else
                {
                    x += (int)ZR(raw, ref p); y += (int)ZR(raw, ref p);
                    e.X = x; e.Y = y;
                    if (e.Type == EvType.Down || e.Type == EvType.Up) e.Data = raw[p++];
                    else if (e.Type == EvType.Wheel || e.Type == EvType.HWheel) e.Data = (int)ZR(raw, ref p);
                }
                m.Events.Add(e);
            }
            return m;
        }

        static void W(Stream s, ulong v)
        {
            while (v >= 0x80) { s.WriteByte((byte)(v | 0x80)); v >>= 7; }
            s.WriteByte((byte)v);
        }

        static void Z(Stream s, long v) { W(s, (ulong)((v << 1) ^ (v >> 63))); }

        static ulong R(byte[] b, ref int p)
        {
            ulong v = 0; int shift = 0;
            while (true)
            {
                byte c = b[p++];
                v |= (ulong)(c & 0x7F) << shift;
                if ((c & 0x80) == 0) return v;
                shift += 7;
                if (shift > 63) throw new FormatException();
            }
        }

        static long ZR(byte[] b, ref int p)
        {
            ulong u = R(b, ref p);
            return (long)(u >> 1) ^ -(long)(u & 1);
        }
    }
}
