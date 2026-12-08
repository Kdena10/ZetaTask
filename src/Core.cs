// Zeta Task - gravador e reprodutor de macros (mouse + teclado)
// Compilar: build.ps1  (usa o csc do .NET Framework 4)

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Zeta Task")]
[assembly: System.Reflection.AssemblyDescription("Gravador e reprodutor de macros")]
[assembly: System.Reflection.AssemblyProduct("Zeta Task")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.0.0.0")]

namespace ZetaTask
{
    // ------------------------------------------------------------------ Win32
    static class Native
    {
        public delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, HookProc fn, IntPtr hMod, uint threadId);
        [DllImport("user32.dll")]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll")]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr GetModuleHandle(string name);
        [DllImport("user32.dll")]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mods, uint vk);
        [DllImport("user32.dll")]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("user32.dll", SetLastError = true)]
        public static extern uint SendInput(uint n, INPUT[] inputs, int size);
        [DllImport("user32.dll")]
        public static extern int GetSystemMetrics(int index);
        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")]
        public static extern bool SetProcessDpiAwarenessContext(IntPtr value);
        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr w, IntPtr l);
        [DllImport("winmm.dll")]
        public static extern uint timeBeginPeriod(uint p);
        [DllImport("winmm.dll")]
        public static extern uint timeEndPeriod(uint p);

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int x, y; }

        [StructLayout(LayoutKind.Sequential)]
        public struct MSLLHOOKSTRUCT { public POINT pt; public uint mouseData; public uint flags; public uint time; public IntPtr extra; }

        [StructLayout(LayoutKind.Sequential)]
        public struct KBDLLHOOKSTRUCT { public uint vkCode; public uint scanCode; public uint flags; public uint time; public IntPtr extra; }

        [StructLayout(LayoutKind.Sequential)]
        public struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr extra; }

        [StructLayout(LayoutKind.Sequential)]
        public struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr extra; }

        [StructLayout(LayoutKind.Explicit)]
        public struct InputUnion { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }

        [StructLayout(LayoutKind.Sequential)]
        public struct INPUT { public uint type; public InputUnion u; }

        public const int WH_KEYBOARD_LL = 13, WH_MOUSE_LL = 14;
        public const int WM_HOTKEY = 0x312, WM_NCLBUTTONDOWN = 0xA1, HTCAPTION = 2;
    }

    // ------------------------------------------------------------------ Macro
    enum EvType { Move = 0, Down = 1, Up = 2, Wheel = 3, HWheel = 4, KeyDown = 5, KeyUp = 6 }

    struct MacroEvent
    {
        public long T;        // microssegundos desde o inicio
        public EvType Type;
        public int X, Y;      // mouse: posicao na tela | tecla: X = scan code
        public int Data;      // botao (1 esq, 2 dir, 3 meio, 4 X1, 5 X2) | delta da roda | virtual key
        public int Flags;     // tecla estendida = 1
    }

    class Macro
    {
        public List<MacroEvent> Events = new List<MacroEvent>();
        public double Speed = 1;
        public int Repeat = 1; // 0 = infinito

        public double DurationSec { get { return Events.Count == 0 ? 0 : Events[Events.Count - 1].T / 1e6; } }

        public string Serialize()
        {
            CultureInfo ci = CultureInfo.InvariantCulture;
            StringBuilder sb = new StringBuilder();
            sb.Append("ZETATASK 1\n");
            sb.Append("speed=").Append(Speed.ToString(ci)).Append('\n');
            sb.Append("repeat=").Append(Repeat.ToString(ci)).Append('\n');
            sb.Append("events=").Append(Events.Count.ToString(ci)).Append('\n');
            sb.Append("duration=").Append((Events.Count == 0 ? 0 : Events[Events.Count - 1].T).ToString(ci)).Append('\n');
            foreach (MacroEvent e in Events)
            {
                sb.Append(e.T.ToString(ci)).Append(' ').Append((int)e.Type).Append(' ')
                  .Append(e.X).Append(' ').Append(e.Y).Append(' ')
                  .Append(e.Data).Append(' ').Append(e.Flags).Append('\n');
            }
            return sb.ToString();
        }

        public static Macro Parse(string text)
        {
            CultureInfo ci = CultureInfo.InvariantCulture;
            string[] lines = text.Replace("\r", "").Split('\n');
            if (lines.Length == 0 || !lines[0].StartsWith("ZETA"))
                throw new FormatException("Este arquivo não é uma macro do Zeta Task.");
            Macro m = new Macro();
            for (int i = 1; i < lines.Length; i++)
            {
                string l = lines[i].Trim();
                if (l.Length == 0) continue;
                if (l.StartsWith("events=") || l.StartsWith("duration=")) continue;
                if (l.StartsWith("speed=")) { m.Speed = double.Parse(l.Substring(6), ci); continue; }
                if (l.StartsWith("repeat=")) { m.Repeat = int.Parse(l.Substring(7), ci); continue; }
                string[] p = l.Split(' ');
                if (p.Length < 6) continue;
                MacroEvent e = new MacroEvent();
                e.T = long.Parse(p[0], ci);
                e.Type = (EvType)int.Parse(p[1], ci);
                e.X = int.Parse(p[2], ci);
                e.Y = int.Parse(p[3], ci);
                e.Data = int.Parse(p[4], ci);
                e.Flags = int.Parse(p[5], ci);
                m.Events.Add(e);
            }
            if (m.Speed <= 0) m.Speed = 1;
            if (m.Repeat < 0) m.Repeat = 1;
            return m;
        }

        // Le so o cabecalho (rapido, para a lista da Biblioteca)
        public static bool ReadInfo(string path, out int events, out double seconds)
        {
            events = -1; seconds = 0;
            try
            {
                using (StreamReader r = new StreamReader(path, Encoding.UTF8))
                {
                    string first = r.ReadLine();
                    if (first == null || !first.StartsWith("ZETA")) return false;
                    for (int i = 0; i < 6; i++)
                    {
                        string l = r.ReadLine();
                        if (l == null) break;
                        if (l.StartsWith("events=")) events = int.Parse(l.Substring(7), CultureInfo.InvariantCulture);
                        else if (l.StartsWith("duration=")) seconds = long.Parse(l.Substring(9), CultureInfo.InvariantCulture) / 1e6;
                    }
                }
                return true;
            }
            catch { return false; }
        }
    }

    // ------------------------------------------------------------------ Gravacao
    class Recorder
    {
        Native.HookProc mouseProc, keyProc; // mantidos como campo para o GC nao coletar
        IntPtr hMouse = IntPtr.Zero, hKey = IntPtr.Zero;
        Stopwatch sw = new Stopwatch();
        bool[] downRecorded = new bool[6];

        public List<MacroEvent> Events = new List<MacroEvent>();
        public Func<int, int, bool> IsOwnWindow; // ignora cliques na propria janela
        public HashSet<int> IgnoredKeys = new HashSet<int>();
        public bool RecordMoves = true, RecordKeys = true;

        public Recorder()
        {
            mouseProc = MouseHook;
            keyProc = KeyHook;
        }

        public bool Start()
        {
            Events = new List<MacroEvent>();
            downRecorded = new bool[6];
            IntPtr mod = Native.GetModuleHandle(null);
            hMouse = Native.SetWindowsHookEx(Native.WH_MOUSE_LL, mouseProc, mod, 0);
            hKey = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, keyProc, mod, 0);
            if (hMouse == IntPtr.Zero || hKey == IntPtr.Zero) { Stop(); return false; }
            sw.Restart();
            return true;
        }

        public void Stop()
        {
            if (hMouse != IntPtr.Zero) { Native.UnhookWindowsHookEx(hMouse); hMouse = IntPtr.Zero; }
            if (hKey != IntPtr.Zero) { Native.UnhookWindowsHookEx(hKey); hKey = IntPtr.Zero; }
            sw.Stop();
        }

        public double ElapsedSec { get { return sw.Elapsed.TotalSeconds; } }

        long Now() { return (long)(sw.ElapsedTicks * (1e6 / Stopwatch.Frequency)); }

        IntPtr MouseHook(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                Native.MSLLHOOKSTRUCT s = (Native.MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Native.MSLLHOOKSTRUCT));
                if ((s.flags & 1) == 0) // ignora eventos injetados
                    HandleMouse(wParam.ToInt32(), s);
            }
            return Native.CallNextHookEx(hMouse, nCode, wParam, lParam);
        }

        void HandleMouse(int msg, Native.MSLLHOOKSTRUCT s)
        {
            MacroEvent e = new MacroEvent();
            e.T = Now(); e.X = s.pt.x; e.Y = s.pt.y;
            bool inside = IsOwnWindow != null && IsOwnWindow(e.X, e.Y);
            int btn = 0;
            switch (msg)
            {
                case 0x200:
                    if (inside || !RecordMoves) return;
                    if (Events.Count > 0)
                    {
                        MacroEvent last = Events[Events.Count - 1];
                        if (last.Type == EvType.Move && last.X == e.X && last.Y == e.Y) return;
                    }
                    e.Type = EvType.Move; break;
                case 0x201: e.Type = EvType.Down; btn = 1; break;
                case 0x202: e.Type = EvType.Up; btn = 1; break;
                case 0x204: e.Type = EvType.Down; btn = 2; break;
                case 0x205: e.Type = EvType.Up; btn = 2; break;
                case 0x207: e.Type = EvType.Down; btn = 3; break;
                case 0x208: e.Type = EvType.Up; btn = 3; break;
                case 0x20B: e.Type = EvType.Down; btn = ((s.mouseData >> 16) & 0xFFFF) == 1 ? 4 : 5; break;
                case 0x20C: e.Type = EvType.Up; btn = ((s.mouseData >> 16) & 0xFFFF) == 1 ? 4 : 5; break;
                case 0x20A:
                case 0x20E:
                    if (inside) return;
                    e.Type = msg == 0x20A ? EvType.Wheel : EvType.HWheel;
                    e.Data = (short)((s.mouseData >> 16) & 0xFFFF);
                    break;
                default: return;
            }
            if (btn != 0)
            {
                e.Data = btn;
                if (e.Type == EvType.Down)
                {
                    if (inside) return;           // clique nos botoes do Zeta Task
                    downRecorded[btn] = true;
                }
                else
                {
                    if (!downRecorded[btn]) return; // soltura sem clique gravado
                    downRecorded[btn] = false;
                }
            }
            Events.Add(e);
        }

        IntPtr KeyHook(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                Native.KBDLLHOOKSTRUCT s = (Native.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Native.KBDLLHOOKSTRUCT));
                int msg = wParam.ToInt32();
                if (RecordKeys && (s.flags & 0x10) == 0 && !IgnoredKeys.Contains((int)s.vkCode))
                {
                    MacroEvent e = new MacroEvent();
                    e.T = Now();
                    e.Data = (int)s.vkCode;
                    e.X = (int)s.scanCode;
                    e.Flags = (int)(s.flags & 1);
                    bool ok = true;
                    if (msg == 0x100 || msg == 0x104) e.Type = EvType.KeyDown;
                    else if (msg == 0x101 || msg == 0x105) e.Type = EvType.KeyUp;
                    else ok = false;
                    if (ok) Events.Add(e);
                }
            }
            return Native.CallNextHookEx(hKey, nCode, wParam, lParam);
        }
    }

    // ------------------------------------------------------------------ Reproducao
    class Player
    {
        volatile bool cancel;
        public volatile int Position;     // indice do evento atual (barra de progresso)
        public Action<int> LoopStarted;   // chamado na thread de reproducao
        public Action<bool> Finished;     // true = terminou normalmente

        readonly HashSet<int> heldButtons = new HashSet<int>();
        readonly Dictionary<int, MacroEvent> heldKeys = new Dictionary<int, MacroEvent>();
        int vx, vy, vw, vh;

        public void Cancel() { cancel = true; }

        public void Start(List<MacroEvent> events, double speed, int repeat)
        {
            cancel = false;
            List<MacroEvent> evs = new List<MacroEvent>(events);
            Thread t = new Thread(delegate () { Run(evs, speed, repeat); });
            t.IsBackground = true;
            t.Start();
        }

        void Run(List<MacroEvent> evs, double speed, int repeat)
        {
            Native.timeBeginPeriod(1);
            bool completed = false;
            try
            {
                vx = Native.GetSystemMetrics(76); vy = Native.GetSystemMetrics(77);
                vw = Math.Max(1, Native.GetSystemMetrics(78)); vh = Math.Max(1, Native.GetSystemMetrics(79));
                double usPerTick = 1e6 / Stopwatch.Frequency;
                int loop = 0;
                while (!cancel && (repeat == 0 || loop < repeat))
                {
                    loop++;
                    if (LoopStarted != null) LoopStarted(loop);
                    Stopwatch sw = Stopwatch.StartNew();
                    for (int i = 0; i < evs.Count; i++)
                    {
                        MacroEvent e = evs[i];
                        Position = i;
                        long target = (long)(e.T / speed);
                        while (!cancel)
                        {
                            long rem = target - (long)(sw.ElapsedTicks * usPerTick);
                            if (rem <= 0) break;
                            if (rem > 2500) Thread.Sleep((int)Math.Min(30, rem / 1000 - 1));
                            else Thread.Sleep(0);
                        }
                        if (cancel) break;
                        Inject(e);
                    }
                }
                completed = !cancel;
            }
            finally
            {
                ReleaseHeld();
                Native.timeEndPeriod(1);
                if (Finished != null) Finished(completed);
            }
        }

        void ReleaseHeld()
        {
            foreach (MacroEvent k in new List<MacroEvent>(heldKeys.Values))
            {
                MacroEvent up = k; up.Type = EvType.KeyUp; Inject(up);
            }
            foreach (int b in new List<int>(heldButtons))
            {
                MacroEvent up = new MacroEvent(); up.Type = EvType.Up; up.Data = b;
                Point p = Cursor.Position; up.X = p.X; up.Y = p.Y;
                Inject(up);
            }
            heldKeys.Clear(); heldButtons.Clear();
        }

        const uint MOVE = 0x1, ABSOLUTE = 0x8000, VIRTUALDESK = 0x4000, WHEEL = 0x800, HWHEEL = 0x1000;
        static readonly uint[] DownFlags = { 0, 0x2, 0x8, 0x20, 0x80, 0x80 };
        static readonly uint[] UpFlags = { 0, 0x4, 0x10, 0x40, 0x100, 0x100 };

        void Inject(MacroEvent e)
        {
            Native.INPUT[] inp = new Native.INPUT[1];
            switch (e.Type)
            {
                case EvType.KeyDown:
                case EvType.KeyUp:
                    inp[0].type = 1;
                    inp[0].u.ki.wVk = (ushort)e.Data;
                    inp[0].u.ki.wScan = (ushort)e.X;
                    inp[0].u.ki.dwFlags = (uint)((e.Flags & 1) != 0 ? 0x1 : 0) | (e.Type == EvType.KeyUp ? 0x2u : 0u);
                    int key = e.Data | (e.Flags << 16);
                    if (e.Type == EvType.KeyDown) heldKeys[key] = e; else heldKeys.Remove(key);
                    break;
                default:
                    inp[0].type = 0;
                    inp[0].u.mi.dx = Norm(e.X - vx, vw);
                    inp[0].u.mi.dy = Norm(e.Y - vy, vh);
                    uint f = MOVE | ABSOLUTE | VIRTUALDESK;
                    int b = Math.Max(0, Math.Min(5, e.Data));
                    if (e.Type == EvType.Down) { f |= DownFlags[b]; heldButtons.Add(b); }
                    else if (e.Type == EvType.Up) { f |= UpFlags[b]; heldButtons.Remove(b); }
                    else if (e.Type == EvType.Wheel) { f |= WHEEL; inp[0].u.mi.mouseData = unchecked((uint)e.Data); }
                    else if (e.Type == EvType.HWheel) { f |= HWHEEL; inp[0].u.mi.mouseData = unchecked((uint)e.Data); }
                    if ((e.Type == EvType.Down || e.Type == EvType.Up) && b >= 4) inp[0].u.mi.mouseData = (uint)(b == 4 ? 1 : 2);
                    inp[0].u.mi.dwFlags = f;
                    break;
            }
            Native.SendInput(1, inp, Marshal.SizeOf(typeof(Native.INPUT)));
        }

        static int Norm(int v, int size)
        {
            int n = (int)Math.Ceiling(v * 65536.0 / size);
            return Math.Max(0, Math.Min(65535, n));
        }
    }

}
