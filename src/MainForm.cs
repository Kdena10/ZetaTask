// Zeta Task - janela principal (abas, tema do ZetaX, codigo de compartilhamento, idiomas)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace ZetaTask
{
    class LibItem
    {
        public string Path, Name;
        public DateTime When;
        public int Events;
        public double Secs;
    }

    class MainForm : Form
    {
        static readonly double[] Speeds = { 0.25, 0.5, 0.75, 1, 1.25, 1.5, 2, 3, 5, 10, 20, 50, 100 };
        static readonly int[] Repeats = { 1, 2, 3, 4, 5, 10, 20, 50, 100, 500, 0 };
        static readonly byte[] Magic = Encoding.ASCII.GetBytes("ZTMACRO1");
        const int HK_REC = 1, HK_PLAY = 2;
        const uint VK_F8 = 0x77, VK_F9 = 0x78;
        const long PauseCapUs = 500000;
        const int Cols = 150;

        float S = 1;
        Font fTitle, fSmall, fBtn, fBig, fBold, fHead, fHint, fStat, fNum;

        IconButton bRec, bPlay, bSaveAs, bCopyCode, bPasteCode, bExe, bLoad, bImport, bPasteLib, bDelete, bFolder;
        IconButton tabHome, tabLib, tabSet, bCompact, bExpand, bMin, bClose;
        SliderRow sSpeed, sRepeat;
        Segmented langPick;
        ListBox lib;
        ToggleRow tMoves, tKeys, tCountdown, tSkip, tMinimize, tAutoSave, tTop, tStartMini;
        ToolTip tip = new ToolTip();
        Timer uiTimer = new Timer(), cdTimer = new Timer();

        Macro macro = new Macro();
        Recorder recorder = new Recorder();
        Player player = new Player();
        bool recording, playing, embedded, hotkeysOk, compact, minimizedForPlay, loading;
        int tab, loopNow, countdown;
        string fileName, filePath;
        string flash; DateTime flashUntil; Color flashColor;
        float[] colMove = new float[Cols], colClick = new float[Cols], colKey = new float[Cols];
        int nClicks, nKeys;

        int P(float v) { return (int)Math.Round(v * S); }
        Rectangle R(float x, float y, float w, float h) { return new Rectangle(P(x), P(y), P(w), P(h)); }
        static string T(string k) { return L.T(k); }

        static string LibraryDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Zeta Task"); }
        }

        static string SettingsPath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ZetaTask", "settings.ini"); }
        }

        public MainForm(string[] args)
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) S = g.DpiX / 96f;
            loading = true;

            Text = "Zeta Task";
            FormBorderStyle = FormBorderStyle.None;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            Opacity = 0.96;
            BackColor = Theme.Bg;
            DoubleBuffered = true;
            AllowDrop = true;
            KeyPreview = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            fTitle = Px(Gfx.Semi, 14);
            fSmall = Px(Gfx.Family, 11.5f);
            fBtn = Px(Gfx.Family, 12.5f);
            fBig = Px(Gfx.Semi, 14);
            fBold = Px(Gfx.Semi, 12.5f);
            fHead = Px(Gfx.Light, 19);
            fHint = Px(Gfx.NumMed, 11);
            fStat = Px(Gfx.NumMed, 15);
            fNum = Px(Gfx.NumMed, 13);

            // ----- barra de titulo / laterais
            bCompact = Flat("mini");
            bExpand = Flat("expand");
            bMin = Flat("min");
            bClose = Flat("close"); bClose.Danger = true;
            bCompact.Click += delegate { SetCompact(true); };
            bExpand.Click += delegate { SetCompact(false); };
            bMin.Click += delegate { WindowState = FormWindowState.Minimized; };
            bClose.Click += delegate { Close(); };

            tabHome = Tab("home"); tabLib = Tab("lib"); tabSet = Tab("gear");
            tabHome.Click += delegate { SetTab(0); };
            tabLib.Click += delegate { SetTab(1); };
            tabSet.Click += delegate { SetTab(2); };

            // ----- inicio
            bRec = Btn("rec", Theme.Rec, false);
            bPlay = Btn("play", Theme.Text, false);
            bRec.HintFont = bPlay.HintFont = fHint;
            bSaveAs = Btn("save", Theme.Muted, true);
            bCopyCode = Btn("code", Theme.Muted, true);
            bPasteCode = Btn("paste", Theme.Muted, true);
            bExe = Btn("exe", Theme.Muted, true);
            bRec.Click += delegate { ToggleRecord(); };
            bPlay.Click += delegate { TogglePlay(); };
            bSaveAs.Click += delegate { SaveDialog(); };
            bCopyCode.Click += delegate { CopyCode(); };
            bPasteCode.Click += delegate { PasteCodeDialog(); };
            bExe.Click += delegate { MakeExe(); };

            sSpeed = Slider();
            sRepeat = Slider();
            BuildSliderItems();
            sSpeed.Index = Array.IndexOf(Speeds, 1.0);
            sSpeed.Changed += delegate { macro.Speed = Speeds[sSpeed.Index]; if (!loading) SaveSettings(); };
            sRepeat.Changed += delegate { macro.Repeat = Repeats[sRepeat.Index]; if (!loading) SaveSettings(); };

            // ----- biblioteca
            lib = new ListBox();
            lib.BorderStyle = BorderStyle.None;
            lib.BackColor = Theme.Bg;
            lib.ForeColor = Theme.Text;
            lib.DrawMode = DrawMode.OwnerDrawFixed;
            lib.ItemHeight = P(46);
            lib.IntegralHeight = false;
            lib.DrawItem += DrawLibItem;
            lib.DoubleClick += delegate { LoadSelected(); };
            lib.KeyDown += delegate (object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter) LoadSelected();
                else if (e.KeyCode == Keys.Delete) DeleteSelected();
            };
            lib.SelectedIndexChanged += delegate { UpdateUi(); };
            Controls.Add(lib);
            bLoad = Btn("load", Theme.Text, true);
            bImport = Btn("open", Theme.Muted, true);
            bPasteLib = Btn("paste", Theme.Muted, true);
            bDelete = Btn("trash", Theme.Rec, true);
            bFolder = Flat("open");
            bLoad.Click += delegate { LoadSelected(); };
            bImport.Click += delegate { OpenDialog(); };
            bPasteLib.Click += delegate { PasteCodeDialog(); };
            bDelete.Click += delegate { DeleteSelected(); };
            bFolder.Click += delegate
            {
                try { Directory.CreateDirectory(LibraryDir); System.Diagnostics.Process.Start("explorer.exe", "\"" + LibraryDir + "\""); } catch { }
            };

            // ----- ajustes
            tMoves = Toggle(); tKeys = Toggle(); tCountdown = Toggle(); tSkip = Toggle();
            tMinimize = Toggle(); tAutoSave = Toggle(); tTop = Toggle(); tStartMini = Toggle();
            tMoves.Checked = tKeys.Checked = tAutoSave.Checked = tTop.Checked = true;
            tMoves.Changed += delegate { recorder.RecordMoves = tMoves.Checked; };
            tKeys.Changed += delegate { recorder.RecordKeys = tKeys.Checked; };
            tTop.Changed += delegate { TopMost = tTop.Checked; };

            langPick = new Segmented();
            langPick.Items = L.Names; langPick.Font = fSmall; langPick.Zoom = S;
            langPick.Index = L.Current;
            langPick.Changed += delegate { L.Current = langPick.Index; ApplyTexts(); SaveSettings(); };
            Controls.Add(langPick);

            // ----- logica
            recorder.IsOwnWindow = delegate (int x, int y) { return Bounds.Contains(x, y); };
            recorder.IgnoredKeys.Add((int)VK_F8);
            recorder.IgnoredKeys.Add((int)VK_F9);
            player.LoopStarted = delegate (int n) { loopNow = n; };
            player.Finished = delegate (bool completed) { BeginInvoke((Action)delegate { OnPlayFinished(completed); }); };

            uiTimer.Interval = 100;
            uiTimer.Tick += delegate { OnUiTick(); };
            uiTimer.Start();
            cdTimer.Interval = 1000;
            cdTimer.Tick += delegate { CountdownTick(); };

            DragEnter += delegate (object s, DragEventArgs e)
            {
                if (e.Data.GetDataPresent(DataFormats.FileDrop) && !Busy) e.Effect = DragDropEffects.Copy;
                else if (e.Data.GetDataPresent(DataFormats.Text) && !Busy) e.Effect = DragDropEffects.Copy;
            };
            DragDrop += delegate (object s, DragEventArgs e)
            {
                string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files != null && files.Length > 0) { LoadFile(files[0]); return; }
                string txt = e.Data.GetData(DataFormats.Text) as string;
                if (ShareCode.Looks(txt)) ImportCode(txt);
            };

            LoadSettings();
            ApplyTexts();
            TryLoadEmbedded();
            if (!embedded && args != null && args.Length > 0 && File.Exists(args[0])) LoadFile(args[0]);
            if (embedded) compact = true;
            RefreshLibrary();
            loading = false;
            ApplyLayout();
            UpdateUi();
        }

        bool Busy { get { return recording || playing || countdown > 0; } }

        [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr hWnd);

        // ------------------------------------------------------------ criacao de controles
        Font Px(FontFamily family, float px) { return new Font(family, px * S, FontStyle.Regular, GraphicsUnit.Pixel); }

        IconButton Flat(string glyph)
        {
            IconButton b = new IconButton();
            b.Glyph = glyph; b.Style = BtnStyle.Flat; b.Zoom = S; b.GlyphSize = 18;
            b.MouseDown += delegate { Sfx.Play(Sfx.Click); };
            Controls.Add(b);
            return b;
        }

        IconButton Tab(string glyph)
        {
            IconButton b = new IconButton();
            b.Glyph = glyph; b.Style = BtnStyle.Tab; b.Zoom = S; b.GlyphSize = 20;
            b.MouseDown += delegate { Sfx.Play(Sfx.Click); };
            Controls.Add(b);
            return b;
        }

        IconButton Btn(string glyph, Color color, bool clickSound)
        {
            IconButton b = new IconButton();
            b.Glyph = glyph; b.GlyphColor = color; b.Font = fBtn; b.Zoom = S; b.GlyphSize = 15;
            if (clickSound) b.MouseDown += delegate { if (b.Enabled) Sfx.Play(Sfx.Click); };
            Controls.Add(b);
            return b;
        }

        SliderRow Slider()
        {
            SliderRow s = new SliderRow();
            s.Font = fSmall; s.ValueFont = fNum; s.Zoom = S;
            Controls.Add(s);
            return s;
        }

        ToggleRow Toggle()
        {
            ToggleRow t = new ToggleRow();
            t.Font = fBold; t.DescFont = fSmall; t.Zoom = S;
            t.Changed += delegate { if (!loading) SaveSettings(); };
            Controls.Add(t);
            return t;
        }

        // textos que dependem do idioma
        void BuildSliderItems()
        {
            CultureInfo c = L.Culture;
            string[] sp = new string[Speeds.Length];
            for (int i = 0; i < Speeds.Length; i++) sp[i] = Speeds[i].ToString("0.##", c) + "x";
            string[] rp = new string[Repeats.Length];
            for (int i = 0; i < Repeats.Length; i++) rp[i] = Repeats[i] == 0 ? "∞" : Repeats[i] + "x";
            sSpeed.Items = sp; sRepeat.Items = rp;
        }

        void ApplyTexts()
        {
            BuildSliderItems();
            if (langPick.Index != L.Current) langPick.Index = L.Current;

            tip.SetToolTip(bCompact, T("tip.compact"));
            tip.SetToolTip(bExpand, T("tip.expand"));
            tip.SetToolTip(bMin, T("tip.min"));
            tip.SetToolTip(bClose, T("tip.close"));
            tip.SetToolTip(tabHome, T("tab.home"));
            tip.SetToolTip(tabLib, T("tab.lib"));
            tip.SetToolTip(tabSet, T("tab.set"));
            tip.SetToolTip(bRec, T("tip.rec"));
            tip.SetToolTip(bPlay, T("tip.play"));
            tip.SetToolTip(bSaveAs, T("tip.save"));
            tip.SetToolTip(bCopyCode, T("tip.copycode"));
            tip.SetToolTip(bPasteCode, T("tip.pastecode"));
            tip.SetToolTip(bPasteLib, T("tip.pastecode"));
            tip.SetToolTip(bExe, T("tip.exe"));
            tip.SetToolTip(bLoad, T("tip.load"));
            tip.SetToolTip(bImport, T("tip.import"));
            tip.SetToolTip(bDelete, T("tip.delete"));
            tip.SetToolTip(bFolder, T("tip.folder"));
            tip.SetToolTip(sSpeed, T("tip.slider"));
            tip.SetToolTip(sRepeat, T("tip.slider"));

            bSaveAs.Text = T("btn.save");
            bCopyCode.Text = T("btn.copycode");
            bPasteCode.Text = bPasteLib.Text = T("btn.pastecode");
            bExe.Text = T("btn.exe");
            bLoad.Text = T("btn.load");
            bImport.Text = T("btn.import");
            bDelete.Text = T("btn.delete");

            string[] keys = { "moves", "keys", "count", "skip", "min", "auto", "top", "mini" };
            ToggleRow[] ts = AllToggles();
            for (int i = 0; i < ts.Length; i++) { ts[i].Text = T("tg." + keys[i]); ts[i].Description = T("tg." + keys[i] + ".d"); ts[i].Invalidate(); }

            SetSliderLabels();
            UpdateUi();
            lib.Invalidate();
        }

        void SetSliderLabels()
        {
            sSpeed.Label = T(compact ? "sl.speed.s" : "sl.speed");
            sRepeat.Label = T(compact ? "sl.repeat.s" : "sl.repeat");
            sSpeed.Invalidate(); sRepeat.Invalidate();
        }

        // ------------------------------------------------------------ layout
        void Place(Control c, bool visible, Rectangle r)
        {
            if (visible) c.Bounds = r;
            c.Visible = visible;
        }

        void ApplyLayout()
        {
            SuspendLayout();
            if (compact)
            {
                ClientSize = new Size(P(578), P(52));
                foreach (Control c in Controls) c.Visible = false;
                bRec.GlyphSize = bPlay.GlyphSize = 13; bRec.Font = bPlay.Font = fBtn;
                bRec.Hint = bPlay.Hint = null;
                Place(bRec, true, R(44, 8, 104, 36));
                Place(bPlay, true, R(154, 8, 112, 36));
                Place(sSpeed, true, R(272, 8, 124, 36));
                Place(sRepeat, true, R(402, 8, 112, 36));
                Place(bExpand, !embedded, R(518, 12, 26, 28));
                Place(bClose, true, R(548, 12, 26, 28));
            }
            else
            {
                ClientSize = new Size(P(660), P(430));
                int W = 660;
                bRec.GlyphSize = bPlay.GlyphSize = 17; bRec.Font = bPlay.Font = fBig;
                bRec.Hint = "F8"; bPlay.Hint = "F9";
                Place(bCompact, true, R(W - 104, 10, 30, 28));
                Place(bMin, true, R(W - 70, 10, 30, 28));
                Place(bClose, true, R(W - 36, 10, 30, 28));
                Place(bExpand, false, Rectangle.Empty);
                Place(tabHome, true, R(12, 58, 44, 44));
                Place(tabLib, true, R(12, 108, 44, 44));
                Place(tabSet, true, R(12, 158, 44, 44));

                bool h = tab == 0, l = tab == 1, s = tab == 2;
                Place(bRec, h, R(80, 56, 277, 76));
                Place(bPlay, h, R(369, 56, 277, 76));
                Place(sSpeed, h, R(80, 142, 277, 68));
                Place(sRepeat, h, R(369, 142, 277, 68));
                Place(bSaveAs, h, R(80, 220, 135, 34));
                Place(bCopyCode, h, R(223, 220, 135, 34));
                Place(bPasteCode, h, R(366, 220, 135, 34));
                Place(bExe, h, R(509, 220, 137, 34));

                Place(lib, l && lib.Items.Count > 0, R(86, 92, 554, 244));
                Place(bFolder, l, R(616, 55, 28, 26));
                Place(bLoad, l, R(80, 350, 136, 36));
                Place(bImport, l, R(224, 350, 136, 36));
                Place(bPasteLib, l, R(368, 350, 136, 36));
                Place(bDelete, l, R(512, 350, 134, 36));

                ToggleRow[] ts = AllToggles();
                for (int i = 0; i < ts.Length; i++)
                    Place(ts[i], s, R(80 + (i % 2) * 287, 92 + (i / 2) * 58, 279, 52));
                Place(langPick, s, R(330, 339, 304, 40));

                tabHome.Active = h; tabLib.Active = l; tabSet.Active = s;
            }
            SetSliderLabels();
            ResumeLayout();
            foreach (Control c in Controls) c.Invalidate();
            Invalidate();
        }

        void SetTab(int t)
        {
            if (tab == t) return;
            tab = t;
            if (t == 1) RefreshLibrary();
            ApplyLayout();
        }

        void SetCompact(bool c)
        {
            if (compact == c) return;
            Point anchor = new Point(Right, Top);
            compact = c;
            ApplyLayout();
            Location = new Point(anchor.X - Width, anchor.Y);
            UpdateUi();
            SaveSettings();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.Style |= 0x20000;       // WS_MINIMIZEBOX
                cp.ClassStyle |= 0x20000;  // CS_DROPSHADOW
                return cp;
            }
        }

        // ------------------------------------------------------------ ciclo de vida
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            bool a = Native.RegisterHotKey(Handle, HK_REC, 0x4000, VK_F8);
            bool b = Native.RegisterHotKey(Handle, HK_PLAY, 0x4000, VK_F9);
            hotkeysOk = a && b;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (!hotkeysOk) Flash(T("fl.hotkeys"), Theme.Rec, 8);
            if (embedded)
            {
                Timer t = new Timer();
                t.Interval = 500;
                t.Tick += delegate { t.Stop(); t.Dispose(); if (!playing) TogglePlay(); };
                t.Start();
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (recording) { recorder.Stop(); recording = false; }
            if (playing) player.Cancel();
            Native.UnregisterHotKey(Handle, HK_REC);
            Native.UnregisterHotKey(Handle, HK_PLAY);
            SaveSettings();
            base.OnFormClosing(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_HOTKEY)
            {
                if (!IsWindowEnabled(Handle)) return;   // janela modal aberta (salvar, colar codigo...)
                int id = m.WParam.ToInt32();
                if (id == HK_REC) ToggleRecord();
                else if (id == HK_PLAY) TogglePlay();
                return;
            }
            base.WndProc(ref m);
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

        // Ctrl+V com um codigo na area de transferencia: importa direto
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.V && !Busy)
            {
                string clip = ClipText();
                if (ShareCode.Looks(clip)) { ImportCode(clip); e.Handled = true; e.SuppressKeyPress = true; return; }
            }
            base.OnKeyDown(e);
        }

        static string ClipText()
        {
            try { return Clipboard.ContainsText() ? Clipboard.GetText() : ""; } catch { return ""; }
        }

        // ------------------------------------------------------------ gravar / reproduzir
        void ToggleRecord()
        {
            if (playing) return;
            if (countdown > 0) { cdTimer.Stop(); countdown = 0; Sfx.Play(Sfx.Off); Flash(T("fl.cancel"), Theme.Muted, 2); UpdateUi(); return; }
            if (recording) { StopRecording(); return; }
            if (tCountdown.Checked)
            {
                countdown = 3;
                cdTimer.Start();
                Sfx.Play(Sfx.Click);
                UpdateUi();
                return;
            }
            StartRecording();
        }

        void CountdownTick()
        {
            countdown--;
            if (countdown <= 0) { cdTimer.Stop(); countdown = 0; StartRecording(); }
            else { Sfx.Play(Sfx.Detent); UpdateUi(); }
        }

        void StartRecording()
        {
            recorder.RecordMoves = tMoves.Checked;
            recorder.RecordKeys = tKeys.Checked;
            if (!recorder.Start()) { Flash(T("fl.recfail"), Theme.Rec, 4); UpdateUi(); return; }
            recording = true;
            Sfx.Play(Sfx.On);
            UpdateUi();
        }

        void StopRecording()
        {
            recorder.Stop();
            recording = false;
            Sfx.Play(Sfx.Off);
            List<MacroEvent> evs = recorder.Events;
            if (evs.Count == 0) { Flash(T("fl.nothing"), Theme.Muted, 2.5); UpdateUi(); return; }

            long t0 = evs[0].T;
            for (int i = 0; i < evs.Count; i++) { MacroEvent ev = evs[i]; ev.T -= t0; evs[i] = ev; }
            macro = new Macro();
            macro.Events = evs;
            macro.Speed = Speeds[sSpeed.Index];
            macro.Repeat = Repeats[sRepeat.Index];
            fileName = null; filePath = null;

            if (tAutoSave.Checked)
            {
                if (SaveToLibrary(T("name.rec"))) Flash(T("fl.savedlib"), Theme.Play, 3);
            }
            else Flash(T("fl.recdone"), Theme.Play, 2.5);

            RebuildStats();
            UpdateUi();
        }

        bool SaveToLibrary(string prefix)
        {
            try
            {
                Directory.CreateDirectory(LibraryDir);
                string path = Path.Combine(LibraryDir, prefix + " " + DateTime.Now.ToString("dd-MM-yyyy HH.mm.ss") + ".zdm");
                File.WriteAllText(path, macro.Serialize(), new UTF8Encoding(false));
                filePath = path; fileName = Path.GetFileNameWithoutExtension(path);
                RefreshLibrary();
                return true;
            }
            catch (Exception ex) { Flash(L.T("fl.savefail", ex.Message), Theme.Rec, 5); return false; }
        }

        void TogglePlay()
        {
            if (recording || countdown > 0) return;
            if (playing) { player.Cancel(); return; }
            if (macro.Events.Count == 0) { Flash(T("fl.needmacro"), Theme.Muted, 2.5); return; }

            List<MacroEvent> evs = macro.Events;
            if (tSkip.Checked) evs = CapPauses(evs);
            playing = true;
            loopNow = 1;
            player.Position = 0;
            Sfx.Play(Sfx.On);
            if (tMinimize.Checked && WindowState == FormWindowState.Normal)
            {
                minimizedForPlay = true;
                WindowState = FormWindowState.Minimized;
            }
            player.Start(evs, Speeds[sSpeed.Index], Repeats[sRepeat.Index]);
            UpdateUi();
        }

        static List<MacroEvent> CapPauses(List<MacroEvent> src)
        {
            List<MacroEvent> r = new List<MacroEvent>(src.Count);
            long prevOrig = 0, shift = 0;
            foreach (MacroEvent e in src)
            {
                long gap = e.T - prevOrig;
                if (gap > PauseCapUs) shift += gap - PauseCapUs;
                prevOrig = e.T;
                MacroEvent n = e; n.T = e.T - shift;
                r.Add(n);
            }
            return r;
        }

        void OnPlayFinished(bool completed)
        {
            playing = false;
            if (minimizedForPlay) { minimizedForPlay = false; WindowState = FormWindowState.Normal; }
            Sfx.Play(Sfx.Off);
            UpdateUi();
            if (embedded && completed) { Close(); return; }
            Flash(completed ? T("fl.playdone") : T("fl.playstop"), completed ? Theme.Play : Theme.Muted, 2.5);
        }

        // ------------------------------------------------------------ codigo de compartilhamento
        void CopyCode()
        {
            if (Busy || macro.Events.Count == 0) return;
            macro.Speed = Speeds[sSpeed.Index]; macro.Repeat = Repeats[sRepeat.Index];
            string code = ShareCode.Encode(macro);
            try
            {
                Clipboard.SetText(code);
                Flash(L.T("fl.codecopied", code.Length.ToString("N0", L.Culture)), Theme.Play, 4);
            }
            catch (Exception ex) { Flash(ex.Message, Theme.Rec, 4); }
        }

        void PasteCodeDialog()
        {
            if (Busy) return;
            string clip = ClipText();
            using (CodeDialog d = new CodeDialog(S, ShareCode.Looks(clip) ? clip.Trim() : ""))
            {
                if (d.ShowDialog(this) == DialogResult.OK) ImportCode(d.Code);
            }
        }

        bool ImportCode(string code)
        {
            if (Busy) return false;
            Macro m;
            try { m = ShareCode.Decode(code); }
            catch { Flash(T("fl.codebad"), Theme.Rec, 4); return false; }
            if (m.Events.Count == 0) { Flash(T("fl.codebad"), Theme.Rec, 4); return false; }

            macro = m;
            sSpeed.Index = Nearest(Speeds, m.Speed);
            int ri = Array.IndexOf(Repeats, m.Repeat);
            sRepeat.Index = ri < 0 ? 0 : ri;
            macro.Speed = Speeds[sSpeed.Index];
            macro.Repeat = Repeats[sRepeat.Index];
            filePath = null;
            fileName = T("name.code") + " " + DateTime.Now.ToString("dd-MM HH.mm");
            if (tAutoSave.Checked) SaveToLibrary(T("name.code"));
            RebuildStats();
            Flash(T("fl.codeimported"), Theme.Play, 3);
            SetTab(0);
            UpdateUi();
            return true;
        }

        // ------------------------------------------------------------ arquivos
        void OpenDialog()
        {
            if (Busy) return;
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = T("dlg.filter");
                if (Directory.Exists(LibraryDir)) d.InitialDirectory = LibraryDir;
                if (d.ShowDialog(this) == DialogResult.OK) { LoadFile(d.FileName); SetTab(0); }
            }
        }

        void LoadFile(string path)
        {
            try
            {
                Macro m = Macro.Parse(File.ReadAllText(path, Encoding.UTF8));
                macro = m;
                sSpeed.Index = Nearest(Speeds, m.Speed);
                int ri = Array.IndexOf(Repeats, m.Repeat);
                sRepeat.Index = ri < 0 ? 0 : ri;
                macro.Speed = Speeds[sSpeed.Index];
                macro.Repeat = Repeats[sRepeat.Index];
                filePath = path;
                fileName = Path.GetFileNameWithoutExtension(path);
                RebuildStats();
                Flash(T("fl.loaded"), Theme.Play, 2);
            }
            catch (Exception ex) { Flash(L.T("fl.openerr", ex.Message), Theme.Rec, 5); }
            UpdateUi();
        }

        void SaveDialog()
        {
            if (Busy || macro.Events.Count == 0) return;
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = T("dlg.filtersave");
                try { Directory.CreateDirectory(LibraryDir); d.InitialDirectory = LibraryDir; } catch { }
                d.FileName = (fileName ?? T("dlg.defname")) + ".zdm";
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    macro.Speed = Speeds[sSpeed.Index]; macro.Repeat = Repeats[sRepeat.Index];
                    File.WriteAllText(d.FileName, macro.Serialize(), new UTF8Encoding(false));
                    filePath = d.FileName; fileName = Path.GetFileNameWithoutExtension(d.FileName);
                    Flash(T("fl.saved"), Theme.Play, 2);
                    RefreshLibrary();
                }
                catch (Exception ex) { Flash(L.T("fl.saveerr", ex.Message), Theme.Rec, 5); }
            }
            UpdateUi();
        }

        void MakeExe()
        {
            if (Busy || macro.Events.Count == 0) return;
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = T("dlg.filterexe");
                d.FileName = (fileName ?? T("dlg.defname")) + ".exe";
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    if (string.Equals(Path.GetFullPath(d.FileName), Path.GetFullPath(Application.ExecutablePath), StringComparison.OrdinalIgnoreCase))
                        throw new IOException(T("fl.exename"));
                    byte[] self = File.ReadAllBytes(Application.ExecutablePath);
                    int baseLen = BaseLength(self);
                    macro.Speed = Speeds[sSpeed.Index]; macro.Repeat = Repeats[sRepeat.Index];
                    byte[] payload = Encoding.UTF8.GetBytes(macro.Serialize());
                    using (FileStream fs = File.Create(d.FileName))
                    {
                        fs.Write(self, 0, baseLen);
                        fs.Write(payload, 0, payload.Length);
                        fs.Write(BitConverter.GetBytes(payload.Length), 0, 4);
                        fs.Write(Magic, 0, Magic.Length);
                    }
                    Flash(L.T("fl.exe", Path.GetFileName(d.FileName)), Theme.Play, 3);
                }
                catch (Exception ex) { Flash(L.T("fl.exeerr", ex.Message), Theme.Rec, 5); }
            }
        }

        static int BaseLength(byte[] b)
        {
            if (b.Length < 12 + Magic.Length) return b.Length;
            for (int i = 0; i < Magic.Length; i++)
                if (b[b.Length - Magic.Length + i] != Magic[i]) return b.Length;
            int len = BitConverter.ToInt32(b, b.Length - Magic.Length - 4);
            int start = b.Length - Magic.Length - 4 - len;
            return (len < 0 || start < 0) ? b.Length : start;
        }

        void TryLoadEmbedded()
        {
            try
            {
                byte[] self = File.ReadAllBytes(Application.ExecutablePath);
                int baseLen = BaseLength(self);
                if (baseLen == self.Length) return;
                int len = self.Length - Magic.Length - 4 - baseLen;
                Macro m = Macro.Parse(Encoding.UTF8.GetString(self, baseLen, len));
                macro = m;
                sSpeed.Index = Nearest(Speeds, m.Speed);
                int ri = Array.IndexOf(Repeats, m.Repeat);
                sRepeat.Index = ri < 0 ? 0 : ri;
                embedded = true;
                fileName = Path.GetFileNameWithoutExtension(Application.ExecutablePath);
                RebuildStats();
            }
            catch { }
        }

        static int Nearest(double[] arr, double v)
        {
            int best = 0;
            for (int i = 1; i < arr.Length; i++)
                if (Math.Abs(arr[i] - v) < Math.Abs(arr[best] - v)) best = i;
            return best;
        }

        // ------------------------------------------------------------ biblioteca
        void RefreshLibrary()
        {
            string sel = lib.SelectedItem is LibItem ? ((LibItem)lib.SelectedItem).Path : filePath;
            List<LibItem> items = new List<LibItem>();
            try
            {
                if (Directory.Exists(LibraryDir))
                    foreach (string f in Directory.GetFiles(LibraryDir, "*.zdm"))
                    {
                        LibItem it = new LibItem();
                        it.Path = f;
                        it.Name = Path.GetFileNameWithoutExtension(f);
                        it.When = File.GetLastWriteTime(f);
                        Macro.ReadInfo(f, out it.Events, out it.Secs);
                        items.Add(it);
                    }
            }
            catch { }
            items.Sort(delegate (LibItem a, LibItem b) { return b.When.CompareTo(a.When); });
            lib.BeginUpdate();
            lib.Items.Clear();
            foreach (LibItem it in items)
            {
                int i = lib.Items.Add(it);
                if (sel != null && string.Equals(it.Path, sel, StringComparison.OrdinalIgnoreCase)) lib.SelectedIndex = i;
            }
            lib.EndUpdate();
            if (!compact && tab == 1) ApplyLayout();
        }

        void LoadSelected()
        {
            LibItem it = lib.SelectedItem as LibItem;
            if (it == null || Busy) return;
            LoadFile(it.Path);
            SetTab(0);
        }

        void DeleteSelected()
        {
            LibItem it = lib.SelectedItem as LibItem;
            if (it == null || Busy) return;
            if (MessageBox.Show(this, L.T("dlg.delete", it.Name), "Zeta Task",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(it.Path,
                    Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                    Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
                Flash(T("fl.trash"), Theme.Muted, 2);
            }
            catch (Exception ex) { Flash(L.T("fl.delerr", ex.Message), Theme.Rec, 5); }
            RefreshLibrary();
            UpdateUi();
        }

        void DrawLibItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            LibItem it = (LibItem)lib.Items[e.Index];
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool sel = (e.State & DrawItemState.Selected) != 0;
            bool current = filePath != null && string.Equals(it.Path, filePath, StringComparison.OrdinalIgnoreCase);
            using (SolidBrush b = new SolidBrush(Theme.Bg)) g.FillRectangle(b, e.Bounds);
            RectangleF r = new RectangleF(e.Bounds.X + P(4), e.Bounds.Y + P(3), e.Bounds.Width - P(8), e.Bounds.Height - P(6));
            if (sel)
            {
                Theme.FillRound(g, r, P(8), Theme.PanelHover, Color.Empty);
                using (SolidBrush b = new SolidBrush(Theme.Text))
                    g.FillRectangle(b, r.X, r.Y + r.Height * 0.28f, P(2), r.Height * 0.44f);
            }

            float gs = P(14);
            Theme.DrawGlyph(g, current ? "play" : "lib", new RectangleF(r.X + P(13), r.Y + (r.Height - gs) / 2, gs, gs),
                current ? Theme.Accent : (sel ? Theme.Muted : Theme.Dim));
            int x = (int)r.X + P(40);
            int w = (int)r.Right - x - P(10);
            int h2 = (int)(r.Height / 2);
            TextRenderer.DrawText(g, it.Name, fBold, new Rectangle(x, (int)r.Y + P(3), w, h2), sel ? Theme.Text : Theme.Mix(Theme.Muted, Theme.Text, 0.7f),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            string sub = (it.Events >= 0 ? L.T("lib.events", it.Events) + " · " + Secs(it.Secs) + " · " : "") + it.When.ToString("dd/MM HH:mm");
            TextRenderer.DrawText(g, sub, fSmall, new Rectangle(x, (int)r.Y + h2, w, h2 - P(3)), Theme.Dim,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }

        // ------------------------------------------------------------ configuracoes
        void LoadSettings()
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(wa.Left + (wa.Width - P(660)) / 2, wa.Top + (wa.Height - P(430)) / 3);
            try
            {
                if (!File.Exists(SettingsPath)) return;
                Dictionary<string, string> kv = new Dictionary<string, string>();
                foreach (string line in File.ReadAllLines(SettingsPath))
                {
                    int i = line.IndexOf('=');
                    if (i > 0) kv[line.Substring(0, i).Trim()] = line.Substring(i + 1).Trim();
                }
                string v;
                if (kv.TryGetValue("lang", out v)) { L.Current = Math.Max(0, Math.Min(L.Names.Length - 1, int.Parse(v))); langPick.Index = L.Current; }
                if (kv.TryGetValue("repeatv", out v)) { int ri = Array.IndexOf(Repeats, int.Parse(v)); if (ri >= 0) sRepeat.Index = ri; }
                if (kv.TryGetValue("sound", out v)) Sfx.Enabled = v != "0";
                ToggleRow[] ts = AllToggles();
                for (int i = 0; i < ts.Length; i++)
                    if (kv.TryGetValue("opt" + i, out v)) ts[i].Checked = v == "1";
                compact = tStartMini.Checked;
                if (kv.ContainsKey("x") && kv.ContainsKey("y"))
                {
                    Point p = new Point(int.Parse(kv["x"]), int.Parse(kv["y"]));
                    foreach (Screen s in Screen.AllScreens)
                        if (s.WorkingArea.Contains(new Point(p.X + P(60), p.Y + P(20)))) { Location = p; break; }
                }
            }
            catch { }
            macro.Speed = Speeds[sSpeed.Index];
            macro.Repeat = Repeats[sRepeat.Index];
            TopMost = tTop.Checked;
        }

        ToggleRow[] AllToggles() { return new ToggleRow[] { tMoves, tKeys, tCountdown, tSkip, tMinimize, tAutoSave, tTop, tStartMini }; }

        void SaveSettings()
        {
            if (embedded || loading) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
                Point p = WindowState == FormWindowState.Normal ? Location : RestoreBounds.Location;
                StringBuilder sb = new StringBuilder();
                sb.Append("x=").Append(p.X).Append("\ny=").Append(p.Y)
                  .Append("\nlang=").Append(L.Current)
                  .Append("\nrepeatv=").Append(Repeats[sRepeat.Index])
                  .Append("\nsound=").Append(Sfx.Enabled ? 1 : 0).Append('\n');
                ToggleRow[] ts = AllToggles();
                for (int i = 0; i < ts.Length; i++) sb.Append("opt").Append(i).Append('=').Append(ts[i].Checked ? "1" : "0").Append('\n');
                File.WriteAllText(SettingsPath, sb.ToString());
            }
            catch { }
        }

        // ------------------------------------------------------------ estado da interface
        void UpdateUi()
        {
            bool idle = !Busy;
            bool has = macro.Events.Count > 0;

            bRec.Glyph = (recording || countdown > 0) ? "stop" : "rec";
            bRec.Text = countdown > 0 ? L.T("btn.in", countdown) : (recording ? (compact ? RecClock() : T("btn.recstop")) : T("btn.rec"));
            bRec.Active = recording || countdown > 0;
            bRec.Enabled = !playing && !embedded;

            bPlay.Glyph = playing ? "stop" : "play";
            bPlay.Text = playing ? T("btn.stop") : T("btn.play");
            bPlay.Active = playing;
            bPlay.GlyphColor = playing ? Theme.Accent : Theme.Text;
            bPlay.Enabled = !recording && countdown == 0 && has;

            bSaveAs.Enabled = idle && has && !embedded;
            bCopyCode.Enabled = idle && has;
            bPasteCode.Enabled = idle && !embedded;
            bExe.Enabled = idle && has && !embedded;
            sSpeed.Enabled = idle;
            sRepeat.Enabled = idle;
            bLoad.Enabled = idle && lib.SelectedItem != null;
            bDelete.Enabled = idle && lib.SelectedItem != null;
            bImport.Enabled = idle;
            bPasteLib.Enabled = idle;

            foreach (Control c in Controls) c.Invalidate();
            lib.Invalidate();
            Invalidate();
        }

        string RecClock()
        {
            double s = recorder.ElapsedSec;
            return ((int)(s / 60)) + ":" + ((int)(s % 60)).ToString("00");
        }

        void OnUiTick()
        {
            if (recording && compact) bRec.Text = RecClock();
            if (Busy || flash != null)
            {
                if (compact) Invalidate();
                else { Invalidate(CardRect()); Invalidate(StatusRect()); Invalidate(new Rectangle(0, 0, ClientSize.Width, 1)); }
            }
        }

        void Flash(string text, Color c, double seconds)
        {
            flash = text; flashColor = c; flashUntil = DateTime.Now.AddSeconds(seconds);
            if (!compact) Invalidate(StatusRect());
        }

        Rectangle StatusRect() { return new Rectangle(P(68), ClientSize.Height - P(30), ClientSize.Width, P(30)); }
        Rectangle CardRect() { return R(80, 264, 566, 124); }

        static string Secs(double s)
        {
            if (s < 60) return s.ToString("0.0", L.Culture) + " s";
            if (s < 3600) return ((int)(s / 60)) + " min " + ((int)(s % 60)).ToString("00") + " s";
            return ((int)(s / 3600)) + " h " + ((int)(s % 3600 / 60)).ToString("00") + " min";
        }

        void RebuildStats()
        {
            colMove = new float[Cols]; colClick = new float[Cols]; colKey = new float[Cols];
            nClicks = 0; nKeys = 0;
            List<MacroEvent> evs = macro.Events;
            if (evs.Count == 0) return;
            double dur = Math.Max(1, evs[evs.Count - 1].T);
            foreach (MacroEvent e in evs)
            {
                int c = Math.Min(Cols - 1, (int)(e.T / dur * Cols));
                switch (e.Type)
                {
                    case EvType.Move: colMove[c] += 1; break;
                    case EvType.Down: colClick[c] += 1; nClicks++; break;
                    case EvType.Wheel: case EvType.HWheel: colClick[c] += 0.5f; break;
                    case EvType.KeyDown: colKey[c] += 1; nKeys++; break;
                }
            }
        }

        void GetStatus(out string text, out Color color)
        {
            if (flash != null && DateTime.Now > flashUntil) flash = null;
            if (countdown > 0) { text = L.T("st.countdown", countdown); color = Theme.Rec; }
            else if (recording) { text = T("st.recording"); color = Theme.Rec; }
            else if (playing) { text = T("st.playing"); color = Theme.Accent; }
            else if (flash != null) { text = flash; color = flashColor; }
            else if (macro.Events.Count > 0) { text = T("st.ready"); color = Theme.Dim; }
            else { text = T("st.empty"); color = Theme.Dim; }
        }

        // ------------------------------------------------------------ desenho
        void DrawText(Graphics g, string s, Font f, Rectangle r, Color c, TextFormatFlags flags)
        {
            TextRenderer.DrawText(g, s, f, r, c, flags | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }

        // titulos em fonte fina: suavizacao em tons de cinza (sem franjas do ClearType)
        void Heading(Graphics g, string s, Rectangle r, bool center)
        {
            System.Drawing.Text.TextRenderingHint old = g.TextRenderingHint;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
            using (StringFormat sf = (StringFormat)StringFormat.GenericTypographic.Clone())
            using (SolidBrush b = new SolidBrush(Theme.Text))
            {
                sf.Alignment = center ? StringAlignment.Center : StringAlignment.Near;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(s, fHead, b, r, sf);
            }
            g.TextRenderingHint = old;
        }

        // "Zeta" branco + "Task" vermelho (como o "ZetaX")
        void DrawName(Graphics g, Font f, int x, int y, int h)
        {
            TextFormatFlags fl = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;
            int zw = TextRenderer.MeasureText(g, "Zeta", f, Size.Empty, TextFormatFlags.NoPadding).Width;
            TextRenderer.DrawText(g, "Zeta", f, new Rectangle(x, y, zw + 4, h), Gfx.White, fl);
            TextRenderer.DrawText(g, "Task", f, new Rectangle(x + zw, y, P(80), h), Gfx.Red, fl);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Theme.Bg);
            int W = ClientSize.Width, H = ClientSize.Height;
            bool active = Busy;
            Color border = active ? Color.FromArgb(90, recording || countdown > 0 ? Theme.Rec : Theme.Text) : Theme.Border;

            if (compact)
            {
                float lh = P(12);
                Gfx.Logo(g, P(14), (H - lh) / 2f, lh, Gfx.White);
                if (recording && DateTime.Now.Millisecond < 500)
                    using (SolidBrush b = new SolidBrush(Theme.Rec)) g.FillEllipse(b, P(38), P(10), P(6), P(6));
                if (playing)
                    DrawProgressLine(g, new RectangleF(1, H - P(3), W - 2, P(2)));
                using (Pen pen = new Pen(border)) g.DrawRectangle(pen, 0, 0, W - 1, H - 1);
                return;
            }

            // barra lateral
            using (SolidBrush b = new SolidBrush(Theme.Side)) g.FillRectangle(b, 0, 0, P(68), H);
            float logoH = P(13);
            float logoW = Gfx.LogoWidth(logoH);
            Gfx.Logo(g, (P(68) - logoW) / 2f, P(24) - logoH / 2f, logoH, Gfx.White);

            // titulo
            DrawName(g, fTitle, P(80), P(8), P(20));
            DrawText(g, T("app.subtitle"), fSmall, R(80, 27, 380, 15), Theme.Dim, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

            if (tab == 0) PaintHome(g);
            else if (tab == 1) PaintLibrary(g);
            else PaintSettings(g);

            // status
            string st; Color sc;
            GetStatus(out st, out sc);
            int sy = H - P(30);
            g.SmoothingMode = SmoothingMode.None;
            using (Pen pen = new Pen(Theme.Border))
            {
                g.DrawLine(pen, P(68), sy, W, sy);
                g.DrawLine(pen, P(68), 0, P(68), H);
            }
            using (Pen pen = new Pen(border)) g.DrawRectangle(pen, 0, 0, W - 1, H - 1);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float dot = P(6);
            if (!recording || DateTime.Now.Millisecond < 600)
                using (SolidBrush b = new SolidBrush(sc)) g.FillEllipse(b, P(82), sy + (P(30) - dot) / 2f, dot, dot);
            DrawText(g, st, fSmall, new Rectangle(P(96), sy, W - P(300), P(30)), active || flash != null ? Theme.Text : Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            DrawText(g, T("st.keys"), fSmall, new Rectangle(0, sy, W - P(14), P(30)), Theme.Dim,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }

        void PaintHome(Graphics g)
        {
            Rectangle card = CardRect();
            Theme.FillRound(g, new RectangleF(card.X + 0.5f, card.Y + 0.5f, card.Width - 1, card.Height - 1), P(10), Theme.Bg, Theme.Border);
            int x0 = card.X + P(16), y0 = card.Y;
            TextFormatFlags Lf = TextFormatFlags.Left | TextFormatFlags.VerticalCenter;
            TextFormatFlags C = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter;

            if (countdown > 0)
            {
                using (Font big = Px(Gfx.Num, 48))
                    DrawText(g, countdown.ToString(), big, new Rectangle(card.X, y0 + P(10), card.Width, P(64)), Theme.Rec, C);
                DrawText(g, T("card.countdown"), fSmall, new Rectangle(card.X, y0 + P(84), card.Width, P(24)), Theme.Muted, C);
                return;
            }
            if (recording)
            {
                using (Font big = Px(Gfx.Num, 38))
                    DrawText(g, Clock(recorder.ElapsedSec), big, new Rectangle(card.X, y0 + P(10), card.Width, P(50)), Theme.Text, C);
                DrawText(g, L.T("card.recording", recorder.Events.Count), fBold, new Rectangle(card.X, y0 + P(62), card.Width, P(22)), Theme.Rec, C);
                DrawText(g, T("card.recnote"), fSmall, new Rectangle(card.X, y0 + P(90), card.Width, P(22)), Theme.Dim, C);
                return;
            }
            if (macro.Events.Count == 0)
            {
                Heading(g, T("card.empty"), new Rectangle(card.X, y0 + P(22), card.Width, P(32)), true);
                DrawText(g, T("card.empty1"), fSmall, new Rectangle(card.X, y0 + P(62), card.Width, P(22)), Theme.Muted, C);
                DrawText(g, T("card.empty2"), fSmall, new Rectangle(card.X, y0 + P(84), card.Width, P(22)), Theme.Dim, C);
                return;
            }

            DrawText(g, T("card.current"), fHint, new Rectangle(x0, y0 + P(10), P(200), P(16)), Theme.Dim, Lf);
            DrawText(g, fileName ?? T("card.unnamed"), fBig, new Rectangle(x0, y0 + P(26), P(260), P(22)), Theme.Text, Lf | TextFormatFlags.EndEllipsis);

            string[] labels = { T("card.dur"), T("card.ev"), T("card.clicks"), T("card.keys") };
            string[] values = { Secs(macro.DurationSec), macro.Events.Count.ToString("N0", L.Culture), nClicks.ToString("N0", L.Culture), nKeys.ToString("N0", L.Culture) };
            int sx = card.X + P(290), cw = P(68);
            for (int i = 0; i < 4; i++)
            {
                int cx = sx + i * cw;
                DrawText(g, labels[i], fHint, new Rectangle(cx, y0 + P(10), cw, P(16)), Theme.Dim, Lf);
                DrawText(g, values[i], fStat, new Rectangle(cx, y0 + P(26), cw, P(22)), Theme.Text, Lf);
            }

            RectangleF tl = new RectangleF(x0, y0 + P(56), card.Width - P(32), P(40));
            Theme.FillRound(g, tl, P(6), Theme.Bg, Theme.Border);
            float max = 1;
            for (int i = 0; i < Cols; i++) max = Math.Max(max, colMove[i] * 0.15f + colClick[i] + colKey[i]);
            float bw = (tl.Width - P(12)) / Cols;
            float baseY = tl.Bottom - P(5), hMax = tl.Height - P(10);
            for (int i = 0; i < Cols; i++)
            {
                float x = tl.X + P(6) + i * bw;
                float y = baseY;
                y = Bar(g, x, y, bw, colMove[i] * 0.15f / max * hMax, Theme.Dim);
                y = Bar(g, x, y, bw, colKey[i] / max * hMax, Theme.Accent);
                Bar(g, x, y, bw, colClick[i] / max * hMax, Theme.Text);
            }
            if (playing) DrawProgressLine(g, new RectangleF(tl.X + P(6), tl.Y + P(4), tl.Width - P(12), tl.Height - P(8)));

            int ly = y0 + P(102);
            int lx = x0;
            lx = Legend(g, lx, ly, Theme.Text, T("card.l.clicks"));
            lx = Legend(g, lx, ly, Theme.Accent, T("card.l.keys"));
            lx = Legend(g, lx, ly, Theme.Dim, T("card.l.moves"));
            if (playing)
            {
                int r = Repeats[sRepeat.Index];
                DrawText(g, L.T("card.round", loopNow, r == 0 ? "∞" : r.ToString()), fNum,
                    new Rectangle(card.X, ly, card.Right - P(16) - card.X, P(16)), Theme.Accent, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
            }
        }

        static string Clock(double sec)
        {
            int t = (int)Math.Max(0, sec);
            return (t / 60).ToString("00") + ":" + (t % 60).ToString("00");
        }

        float Bar(Graphics g, float x, float y, float w, float h, Color c)
        {
            if (h <= 0.1f) return y;
            h = Math.Max(h, 1.5f * S);
            using (SolidBrush b = new SolidBrush(c)) g.FillRectangle(b, x, y - h, Math.Max(1, w - 1), h);
            return y - h;
        }

        int Legend(Graphics g, int x, int y, Color c, string text)
        {
            using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, x, y + P(5), P(6), P(6));
            Size s = TextRenderer.MeasureText(g, text, fSmall, Size.Empty, TextFormatFlags.NoPadding);
            DrawText(g, text, fSmall, new Rectangle(x + P(11), y, s.Width + 2, P(16)), Theme.Dim, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            return x + P(11) + s.Width + P(14);
        }

        void DrawProgressLine(Graphics g, RectangleF area)
        {
            List<MacroEvent> evs = macro.Events;
            if (evs.Count == 0) return;
            int pos = Math.Max(0, Math.Min(evs.Count - 1, player.Position));
            double dur = Math.Max(1, evs[evs.Count - 1].T);
            float frac = (float)(evs[pos].T / dur);
            float x = area.X + area.Width * frac;
            using (SolidBrush b = new SolidBrush(Color.FromArgb(30, 255, 255, 255))) g.FillRectangle(b, area.X, area.Y, x - area.X, area.Height);
            using (Pen pen = new Pen(Theme.Text, Math.Max(1.5f, 1.5f * S))) g.DrawLine(pen, x, area.Y, x, area.Bottom);
        }

        void PaintLibrary(Graphics g)
        {
            Heading(g, T("tab.lib"), R(80, 52, 200, 30), false);
            DrawText(g, LibraryDir, fSmall, R(240, 52, 368, 30), Theme.Dim, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.PathEllipsis);
            Rectangle box = R(80, 86, 566, 254);
            Theme.FillRound(g, new RectangleF(box.X + 0.5f, box.Y + 0.5f, box.Width - 1, box.Height - 1), P(10), Theme.Bg, Theme.Border);
            if (lib.Items.Count == 0)
            {
                Heading(g, T("lib.empty"), new Rectangle(box.X, box.Y + P(88), box.Width, P(30)), true);
                DrawText(g, T("lib.empty2"), fSmall, new Rectangle(box.X, box.Y + P(124), box.Width, P(22)), Theme.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }

        void PaintSettings(Graphics g)
        {
            Heading(g, T("tab.set"), R(80, 52, 200, 30), false);
            Rectangle info = R(80, 330, 566, 58);
            Theme.FillRound(g, new RectangleF(info.X + 0.5f, info.Y + 0.5f, info.Width - 1, info.Height - 1), P(10), Theme.Bg, Theme.Border);
            DrawText(g, T("lang.title"), fBold, new Rectangle(info.X + P(14), info.Y + P(9), P(230), P(20)), Theme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            DrawText(g, T("lang.desc"), fSmall, new Rectangle(info.X + P(14), info.Y + P(29), P(230), P(18)), Theme.Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            bool dpi = false;
            try { dpi = Native.SetProcessDpiAwarenessContext(new IntPtr(-4)); } catch { }
            if (!dpi) try { Native.SetProcessDPIAware(); } catch { }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if (args.Length == 2 && args[0] == "--make-icon") { MakeIcon(args[1]); return; }
            Application.Run(new MainForm(args));
        }

        // ICO com varios tamanhos (PNG dentro): quadrado preto arredondado + logo ZT
        static void MakeIcon(string path)
        {
            int[] sizes = { 16, 24, 32, 48, 64, 128, 256 };
            byte[][] pngs = new byte[sizes.Length][];
            for (int i = 0; i < sizes.Length; i++)
            {
                int s = sizes[i];
                using (Bitmap bmp = new Bitmap(s, s, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.Clear(Color.Transparent);
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        using (GraphicsPath bg = Gfx.Round(new RectangleF(0, 0, s, s), s * 0.22f))
                        using (SolidBrush b = new SolidBrush(Color.FromArgb(255, 6, 6, 8)))
                            g.FillPath(b, bg);
                        float h = s <= 24 ? s * 0.50f : s * 0.42f;
                        float lw = Gfx.LogoWidth(h);
                        if (lw > s * 0.86f) { h *= s * 0.86f / lw; lw = Gfx.LogoWidth(h); }
                        Gfx.Logo(g, (s - lw) / 2, (s - h) / 2, h, Gfx.White);
                    }
                    using (MemoryStream ms = new MemoryStream())
                    {
                        bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                        pngs[i] = ms.ToArray();
                    }
                }
            }
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            using (FileStream fs = new FileStream(path, FileMode.Create))
            using (BinaryWriter w = new BinaryWriter(fs))
            {
                w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
                int offset = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++)
                {
                    byte d = (byte)(sizes[i] >= 256 ? 0 : sizes[i]);
                    w.Write(d); w.Write(d); w.Write((byte)0); w.Write((byte)0);
                    w.Write((short)1); w.Write((short)32);
                    w.Write(pngs[i].Length); w.Write(offset);
                    offset += pngs[i].Length;
                }
                foreach (byte[] p in pngs) w.Write(p);
            }
        }
    }
}
