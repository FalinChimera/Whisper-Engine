using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using WMPLib;

namespace MalkavianWhispers
{
    // ================= GRADIENT LABEL =================
    public class GradientLabel : Label
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle rect = ClientRectangle;
            using (LinearGradientBrush brush = new LinearGradientBrush(
                rect,
                Color.FromArgb(91, 206, 250),
                Color.FromArgb(245, 169, 184),
                LinearGradientMode.Horizontal))
            {
                ColorBlend blend = new ColorBlend
                {
                    Colors = new[] { Color.FromArgb(91, 206, 250), Color.FromArgb(245, 169, 184), Color.White, Color.FromArgb(245, 169, 184), Color.FromArgb(91, 206, 250) },
                    Positions = new[] { 0f, 0.25f, 0.5f, 0.75f, 1f }
                };
                brush.InterpolationColors = blend;

                StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                e.Graphics.DrawString(Text, Font, brush, rect, sf);
            }
        }
    }

    public partial class Form1 : Form
    {
        // ================= CORE =================
        private WindowsMediaPlayer player = new WindowsMediaPlayer();
        private Random rand = new Random();

        // ================= TIMERS =================
        private Timer moodTimer = new Timer();
        private Timer testTimer = new Timer();
        private Timer statsTimer = new Timer();
        private Timer frenzyLockTimer = new Timer();
        private Timer shakeTimer = new Timer();

        // ================= STATE =================
        private string currentMood = "";
        private string currentFolder = "";
        private int minDelay, maxDelay;
        private bool frenzyActive = false;
        private Point originalLocation;

        // ================= UI =================
        private Button btnIdle, btnStressed, btnFrenzy, btnTest, btnCredits;
        private Label lblMood, lblStats;

        // ================= FONT =================
        private PrivateFontCollection fonts = new PrivateFontCollection();
        private Font uiFont;

        // ================= CPU =================
        private PerformanceCounter cpuCounter;

        public Form1()
        {
            try
            {
                // ===== WINDOW =====
                Text = "Whisper Engine";
                BackColor = Color.Black;
                ClientSize = new Size(320, 220);
                FormBorderStyle = FormBorderStyle.FixedSingle;
                MaximizeBox = false;

                // ===== FONT =====
                LoadEmbeddedFont();
                uiFont = new Font(fonts.Families[0], 14, FontStyle.Regular);

                // ===== AUDIO =====
                player.settings.volume = 50;

                // ===== CPU =====
                cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
                cpuCounter.NextValue();

                // ===== BUTTONS =====
                btnIdle = MakeButton("Idle", 10, 10);
                btnStressed = MakeButton("Stressed", 10, 50);
                btnFrenzy = MakeButton("Frenzy", 10, 90);
                btnTest = MakeButton("Test", 10, 0);
                btnCredits = MakeButton("Credits", 0, 0);

                btnIdle.Click += (s, e) => SetMood("idle", 30, 60000, 120000);
                btnStressed.Click += (s, e) => SetMood("stressed", 80, 45000, 60000);
                btnFrenzy.Click += Frenzy_Click;
                btnTest.Click += BtnTest_Click;
                btnCredits.Click += BtnCredits_Click;

                // ===== LABELS =====
                lblMood = MakeLabel("Current mood: None", 10, 130, 300, 25);
                lblStats = MakeLabel("RAM: ...\nCPU: ...", 10, 155, 300, 45);

                Controls.AddRange(new Control[] { btnIdle, btnStressed, btnFrenzy, btnTest, btnCredits, lblMood, lblStats });

                // ===== TIMERS =====
                statsTimer.Interval = 10000;
                statsTimer.Tick += StatsTimer_Tick;
                statsTimer.Start();

                moodTimer.Tick += MoodTimer_Tick;
                testTimer.Interval = 10000;
                testTimer.Tick += TestTimer_Tick;

                frenzyLockTimer.Interval = 60000;
                frenzyLockTimer.Tick += FrenzyLockTimer_Tick;

                shakeTimer.Interval = 40;
                shakeTimer.Tick += ShakeTimer_Tick;

                Resize += (s, e) => { PositionButtons(); };
                PositionButtons();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error initializing Whisper Engine:\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Environment.Exit(1);
            }
        }

        // ================= MOODS =================
        private void SetMood(string mood, int volume, int minMs, int maxMs)
        {
            try
            {
                currentMood = mood;
                currentFolder = Path.Combine("audio", mood);
                minDelay = minMs;
                maxDelay = maxMs;

                lblMood.Text = $"Current mood: {char.ToUpper(mood[0]) + mood.Substring(1)}";
                player.settings.volume = volume;

                // Stop test audio
                testTimer.Stop();

                // Stop current mood audio
                moodTimer.Stop();
                player.controls.stop();

                ScheduleNext();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error setting mood:\n{ex.Message}");
            }
        }

        private void ScheduleNext()
        {
            moodTimer.Interval = rand.Next(minDelay, maxDelay);
            moodTimer.Start();
        }

        private void MoodTimer_Tick(object sender, EventArgs e)
        {
            moodTimer.Stop();
            PlayRandom(currentFolder);
            ScheduleNext();
        }

        // ================= TEST AUDIO =================
        private void BtnTest_Click(object sender, EventArgs e)
        {
            try
            {
                moodTimer.Stop();
                player.controls.stop();
                PlayRandom(Path.Combine("audio", "test"));
                testTimer.Start();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error playing test audio:\n{ex.Message}");
            }
        }

        private void TestTimer_Tick(object sender, EventArgs e)
        {
            PlayRandom(Path.Combine("audio", "test"));
        }

        // ================= AUDIO PLAYBACK =================
        private void PlayRandom(string folder)
        {
            try
            {
                if (!Directory.Exists(folder)) return;

                var files = new List<string>();
                files.AddRange(Directory.GetFiles(folder, "*.wav"));
                files.AddRange(Directory.GetFiles(folder, "*.mp3"));
                if (files.Count == 0) return;

                player.URL = files[rand.Next(files.Count)];
                player.controls.play();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error playing audio:\n{ex.Message}");
            }
        }

        // ================= FRENZY =================
        private void Frenzy_Click(object sender, EventArgs e)
        {
            SetMood("frenzy", 100, 20000, 30000);
            frenzyActive = true;
            originalLocation = Location;

            // Lock other buttons
            btnIdle.Enabled = false;
            btnStressed.Enabled = false;
            btnCredits.Enabled = false;

            // Red UI
            SetUIColor(Color.Red);

            shakeTimer.Start();
            frenzyLockTimer.Start();
        }

        private void ShakeTimer_Tick(object sender, EventArgs e)
        {
            Location = new Point(originalLocation.X + rand.Next(-4, 5), originalLocation.Y + rand.Next(-4, 5));
        }

        private void FrenzyLockTimer_Tick(object sender, EventArgs e)
        {
            frenzyLockTimer.Stop();
            shakeTimer.Stop();
            Location = originalLocation;
            frenzyActive = false;

            btnIdle.Enabled = true;
            btnStressed.Enabled = true;
            btnCredits.Enabled = true;

            SetUIColor(Color.White);
        }

        private void SetUIColor(Color c)
        {
            lblMood.ForeColor = c;
            lblStats.ForeColor = c;
            btnIdle.ForeColor = c;
            btnStressed.ForeColor = c;
            btnFrenzy.ForeColor = c;
            btnTest.ForeColor = c;
            btnCredits.ForeColor = c;
        }

        // ================= STATS =================
        private void StatsTimer_Tick(object sender, EventArgs e)
        {
            try
            {
                Process p = Process.GetCurrentProcess();
                lblStats.Text = $"RAM: {p.WorkingSet64 / 1024.0 / 1024.0:F1} MB\nCPU: {cpuCounter.NextValue():F1}%";
            }
            catch { }
        }

        // ================= CREDITS =================
        private void BtnCredits_Click(object sender, EventArgs e)
        {
            Form f = new Form
            {
                Text = "Whisper Engine — Credits",
                Size = new Size(320, 260),
                BackColor = Color.Black,
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false
            };

            GradientLabel g = new GradientLabel
            {
                Text = "Jess / Emory",
                Font = new Font(uiFont.FontFamily, 18, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 50
            };

            Label l = new Label
            {
                Text = "Additional Credits\n\nCheems — Voice Work\nValentine — Voice Work",
                ForeColor = Color.LightGray,
                Font = new Font(uiFont.FontFamily, 12),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.TopCenter
            };

            f.Controls.Add(l);
            f.Controls.Add(g);
            f.ShowDialog();
        }

        // ================= UI HELPERS =================
        private Button MakeButton(string text, int x, int y) =>
            new Button { Text = text, Left = x, Top = y, Width = 120, Height = 30, BackColor = Color.Black, ForeColor = Color.White, Font = uiFont, FlatStyle = FlatStyle.Flat };

        private Label MakeLabel(string text, int x, int y, int w, int h) =>
            new Label { Text = text, Left = x, Top = y, Width = w, Height = h, ForeColor = Color.White, BackColor = Color.Black, Font = uiFont };

        private void PositionButtons()
        {
            btnTest.Top = ClientSize.Height - btnTest.Height - 10;
            btnCredits.Left = ClientSize.Width - btnCredits.Width - 10;
            btnCredits.Top = ClientSize.Height - btnCredits.Height - 10;
        }

        private void LoadEmbeddedFont()
        {
            var asm = Assembly.GetExecutingAssembly();
            var s = asm.GetManifestResourceStream("MalkavianWhispers.Malkavian.ttf");
            if (s == null) throw new Exception("Embedded font missing");

            byte[] data = new byte[s.Length];
            s.Read(data, 0, data.Length);
            IntPtr ptr = System.Runtime.InteropServices.Marshal.AllocCoTaskMem(data.Length);
            System.Runtime.InteropServices.Marshal.Copy(data, 0, ptr, data.Length);
            fonts.AddMemoryFont(ptr, data.Length);
            System.Runtime.InteropServices.Marshal.FreeCoTaskMem(ptr);
        }
    }
}