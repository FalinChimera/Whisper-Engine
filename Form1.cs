using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using WMPLib;


// ================= WHISPER ENGINE ====================
// ================= CREATED BY ========================
// ================= JESS @FALINTOUDEN =================

namespace MalkavianWhispers
{
    public partial class Form1 : Form
    {
        // ================= CORE =================
        private WindowsMediaPlayer player = new WindowsMediaPlayer();
        private Random rand = new Random();

        // ================= TIMERS =================
        private Timer moodTimer = new Timer();
        private Timer testTimer = new Timer();
        private Timer statsTimer = new Timer();

        // ================= STATE =================
        private string currentMood = "None";
        private string currentFolder = "";
        private int minDelay;
        private int maxDelay;

        // ================= UI =================
        private Button btnIdle;
        private Button btnStressed;
        private Button btnTest;
        private Label lblMood;
        private Label lblStats;

        // ================= FONT =================
        private PrivateFontCollection fonts = new PrivateFontCollection();
        private Font uiFont;

        // ================= CPU =================
        private PerformanceCounter cpuCounter;

        public Form1()
        {
            InitializeComponent();

            // ===== WINDOW =====
            this.Text = "Malkavian Whispers";
            this.BackColor = Color.Black;
            this.ClientSize = new Size(320, 220);

            // ===== LOAD FONT (THIS IS CRITICAL) =====
            LoadEmbeddedFont();
            uiFont = new Font(fonts.Families[0], 14, FontStyle.Regular);

            // ===== AUDIO =====
            player.settings.volume = 50;

            // ===== TIMERS =====
            moodTimer.Tick += MoodTimer_Tick;

            testTimer.Interval = 10000;
            testTimer.Tick += TestTimer_Tick;

            statsTimer.Interval = 10000;
            statsTimer.Tick += StatsTimer_Tick;
            statsTimer.Start();

            // ===== CPU COUNTER =====
            cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
            cpuCounter.NextValue();

            // ===== BUTTONS =====
            btnIdle = MakeButton("Idle", 10, 10);
            btnIdle.Click += (s, e) => SetMood("idle", 30, 60000, 120000);

            btnStressed = MakeButton("Stressed", 10, 50);
            btnStressed.Click += (s, e) => SetMood("stressed", 80, 45000, 60000);

            btnTest = MakeButton("Test", 10, 0);
            btnTest.Click += BtnTest_Click;

            // ===== LABELS =====
            lblMood = MakeLabel("Current mood: None", 10, 100, 300, 25);
            lblStats = MakeLabel("RAM: ...\nCPU: ...", 10, 130, 300, 45);

            // ===== ADD CONTROLS =====
            Controls.Add(btnIdle);
            Controls.Add(btnStressed);
            Controls.Add(lblMood);
            Controls.Add(lblStats);
            Controls.Add(btnTest);

            Resize += (s, e) => PositionTestButton();
            PositionTestButton();
        }

        // ================= FONT LOADER =================
        private void LoadEmbeddedFont()
        {
            var asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream("MalkavianWhispers.Malkavian.ttf"))
            {
                if (s == null)
                {
                    MessageBox.Show("FONT NOT FOUND AS EMBEDDED RESOURCE");
                    return;
                }

                byte[] data = new byte[s.Length];
                s.Read(data, 0, data.Length);

                IntPtr ptr = System.Runtime.InteropServices.Marshal.AllocCoTaskMem(data.Length);
                System.Runtime.InteropServices.Marshal.Copy(data, 0, ptr, data.Length);

                fonts.AddMemoryFont(ptr, data.Length);
                System.Runtime.InteropServices.Marshal.FreeCoTaskMem(ptr);
            }
        }

        // ================= UI HELPERS =================
        private Button MakeButton(string text, int x, int y)
        {
            return new Button
            {
                Text = text,
                Left = x,
                Top = y,
                Width = 120,
                Height = 30,
                BackColor = Color.Black,
                ForeColor = Color.White,
                Font = uiFont
            };
        }

        private Label MakeLabel(string text, int x, int y, int w, int h)
        {
            return new Label
            {
                Text = text,
                Left = x,
                Top = y,
                Width = w,
                Height = h,
                BackColor = Color.Black,
                ForeColor = Color.White,
                Font = uiFont
            };
        }

        private void PositionTestButton()
        {
            btnTest.Top = ClientSize.Height - btnTest.Height - 10;
        }

        // ================= MOODS =================
        private void SetMood(string mood, int volume, int minMs, int maxMs)
        {
            currentMood = mood;
            currentFolder = Path.Combine("audio", mood);
            minDelay = minMs;
            maxDelay = maxMs;

            lblMood.Text = "Current mood: " + char.ToUpper(mood[0]) + mood.Substring(1);
            player.settings.volume = volume;

            testTimer.Stop();
            player.controls.stop();

            ScheduleNext();
        }

        private void ScheduleNext()
        {
            moodTimer.Stop();
            moodTimer.Interval = rand.Next(minDelay, maxDelay);
            moodTimer.Start();
        }

        private void MoodTimer_Tick(object sender, EventArgs e)
        {
            moodTimer.Stop();
            PlayRandom(currentFolder);
            ScheduleNext();
        }

        // ================= TEST =================
        private void BtnTest_Click(object sender, EventArgs e)
        {
            moodTimer.Stop();
            player.controls.stop();

            PlayRandom(Path.Combine("audio", "test"));
            testTimer.Start();
        }

        private void TestTimer_Tick(object sender, EventArgs e)
        {
            PlayRandom(Path.Combine("audio", "test"));
        }

        // ================= AUDIO =================
        private void PlayRandom(string folder)
        {
            if (!Directory.Exists(folder)) return;

            List<string> files = new List<string>();
            files.AddRange(Directory.GetFiles(folder, "*.wav"));
            files.AddRange(Directory.GetFiles(folder, "*.mp3"));

            if (files.Count == 0) return;

            string file = files[rand.Next(files.Count)];
            player.URL = file;
            player.controls.play();

            Text = "Now playing: " + Path.GetFileName(file);
        }

        // ================= STATS =================
        private void StatsTimer_Tick(object sender, EventArgs e)
        {
            Process p = Process.GetCurrentProcess();
            double ram = p.WorkingSet64 / (1024.0 * 1024.0);
            float cpu = cpuCounter.NextValue();

            lblStats.Text = $"RAM: {ram:F1} MB\nCPU: {cpu:F1}%";
        }
    }
}