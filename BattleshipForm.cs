using System;
using System.Drawing;
using System.Linq;
using System.Media;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.IO; // for File.Exists

namespace BattleshipPhase1
{
    public partial class BattleshipForm : Form
    {
        private Board _board;
        private int _roundsRemaining;
        private bool _gameActive;
        private bool _sonarAvailable = true;

        // Extra credit timer (+5): simple game clock in window title
        private readonly Timer _clock = new Timer();
        private DateTime _startTime;

        // === Custom sounds ===
        // Place two WAV files in your project (e.g., under a "Sounds" folder) and set:
        //   - Build Action: Content
        //   - Copy to Output Directory: Copy if newer
        // Example paths used below:
        private SoundPlayer _hitSound;
        private SoundPlayer _missSound;
        private SoundPlayer _repeatSound;

        public BattleshipForm()
        {
            InitializeComponent();

            // Optional: some nicer defaults at runtime (safe if controls exist)
            if (lblBoard != null)
                lblBoard.Font = new Font("Consolas", 12, FontStyle.Regular);

            if (lblStatus != null)
            {
                lblStatus.MaximumSize = new Size(850, 0);
                lblStatus.AutoSize = true;
            }

            // Wire form load if not already set in Designer
            this.Load += BattleshipForm_Load;

            // Game clock
            _clock.Interval = 1000;
            _clock.Tick += (s, e) =>
            {
                var elapsed = DateTime.Now - _startTime;
                this.Text = $"Battleship  —  Time: {elapsed:mm\\:ss}";
            };

            // Wire button events if not already wired in Designer
            if (btnStart != null) btnStart.Click += btnStart_Click;
            if (btnSubmit != null) btnSubmit.Click += btnSubmit_Click;
            if (btnSonar != null) btnSonar.Click += btnSonar_Click;
            if (btnNewGame != null) btnNewGame.Click += btnNewGame_Click;
            if (btnQuit != null) btnQuit.Click += btnQuit_Click;

            // Initialize custom sounds (safe fallback to system sounds if files missing)
            InitSounds();
        }

        private void InitSounds()
        {
            try
            {
                // You can change these paths to match where you added your files.
                // Recommended: add a "Sounds" folder in your project roof.
                string hitPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Sounds", "hit.wav");
                string missPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Sounds", "miss.wav");
                string repeatPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Sounds", "repeat.wav"); // optional

                _hitSound = File.Exists(hitPath) ? new SoundPlayer(hitPath) : null;
                _missSound = File.Exists(missPath) ? new SoundPlayer(missPath) : null;
                _repeatSound = File.Exists(repeatPath) ? new SoundPlayer(repeatPath) : null;

                // Pre-load to avoid first-play delay
                _hitSound?.LoadAsync();
                _missSound?.LoadAsync();
                _repeatSound?.LoadAsync();
            }
            catch
            {
                // If anything fails, we just fall back to SystemSounds in the handlers.
                _hitSound = null;
                _missSound = null;
                _repeatSound = null;
            }
        }

        private void BattleshipForm_Load(object sender, EventArgs e)
        {
            ShowInstructions();
            ResetUiForNewSession();
        }

        private void ShowInstructions()
        {
            if (lblInstructions == null) return;

            lblInstructions.Text =
                "How to play:\n" +
                "• Enter a coordinate like A1..J10 and click Fire.\n" +
                "• Use Sonar once per game to scan a 3×3 area.\n" +
                "• Sink all ships before your rounds run out.";
        }

        private void ResetUiForNewSession()
        {
            _gameActive = false;
            _sonarAvailable = true;
            _roundsRemaining = 0;

            if (lblStatus != null) lblStatus.Text = "";
            if (lblBoard != null) lblBoard.Text = "";
            if (btnSubmit != null) btnSubmit.Enabled = false;
            if (btnSonar != null) btnSonar.Enabled = false;
            if (btnStart != null) btnStart.Enabled = true;
            if (txtRounds != null)
            {
                txtRounds.Enabled = true;
                if (string.IsNullOrWhiteSpace(txtRounds.Text)) txtRounds.Text = "25";
            }
            if (txtCoord != null) txtCoord.Text = "";

            this.Text = "Battleship";
            _clock.Stop();
        }

        private void StartNewGame()
        {
            if (txtRounds == null)
            {
                MessageBox.Show("Rounds textbox (txtRounds) not found on the Form.", "Configuration Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (!int.TryParse(txtRounds.Text.Trim(), out var rounds) || rounds < 1 || rounds > 200)
            {
                MessageBox.Show("Please enter a valid number of rounds (1–200).", "Invalid Rounds",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtRounds.Focus();
                return;
            }

            _board = new Board();
            _board.SetupStandardFleet();

            _roundsRemaining = rounds;
            _sonarAvailable = true;
            _gameActive = true;

            _startTime = DateTime.Now;
            _clock.Start();

            if (btnSubmit != null) btnSubmit.Enabled = true;
            if (btnSonar != null) btnSonar.Enabled = true;
            if (btnStart != null) btnStart.Enabled = false;
            if (txtRounds != null) txtRounds.Enabled = false;
            if (txtCoord != null) txtCoord.Focus();

            UpdateBoard();
            UpdateStatus($"Game started with {_roundsRemaining} rounds. Sink all ships!");
        }

        private void UpdateBoard(bool reveal = false)
        {
            if (lblBoard == null || _board == null) return;
            lblBoard.Text = _board.Render(reveal);
        }

        private void UpdateStatus(string message)
        {
            if (lblStatus == null) return;

            // Use the ? operator per rubric
            string sonarMsg = _sonarAvailable ? "Sonar available (1x)." : "Sonar used.";

            int sunk = _board?.ShipsSunkCount() ?? 0;
            int total = _board?.Ships.Count() ?? 0;

            lblStatus.Text = $"{message}\n{sonarMsg}  Rounds left: {_roundsRemaining}.  Ships sunk: {sunk}/{total}";
        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            StartNewGame();
        }

        private void btnSubmit_Click(object sender, EventArgs e)
        {
            if (!_gameActive || _board == null) return;

            if (txtCoord == null)
            {
                MessageBox.Show("Coordinate textbox (txtCoord) not found on the Form.", "Configuration Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string input = txtCoord.Text.Trim().ToUpper();
            if (!TryParseCoordinate(input, out int row, out int col, out string error))
            {
                MessageBox.Show(error, "Invalid Coordinate", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtCoord.SelectAll();
                txtCoord.Focus();
                return;
            }

            var (valid, alreadyTried, hit, ship) = _board.FireAt(row, col);
            if (!valid)
            {
                PlayRepeat(); // off-board / invalid selection
                UpdateStatus("That shot is off the board. Try again.");
                return;
            }

            if (alreadyTried)
            {
                PlayRepeat();
                UpdateStatus("You already fired there. Pick a different spot.");
                return;
            }

            _roundsRemaining--;

            if (hit)
            {
                PlayHit();
                string msg = ship != null && ship.IsSunk()
                    ? $"HIT! You sank the {ship.Name}!"
                    : $"HIT on {(ship != null ? ship.Name : "Unknown Ship")}!";
                UpdateStatus(msg);
            }
            else
            {

            }
            {
                PlayMiss();
                UpdateStatus("Miss.");
            }

            UpdateBoard();

            // Win / Lose checks
            if (_board.AllSunk())
            {
                _clock.Stop();
                _gameActive = false;
                MessageBox.Show("You win! All enemy ships have been sunk.", "Victory",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                if (btnSubmit != null) btnSubmit.Enabled = false;
                if (btnSonar != null) btnSonar.Enabled = false;
                if (btnStart != null) btnStart.Enabled = true;
                if (txtRounds != null) txtRounds.Enabled = true;
                return;
            }

            if (_roundsRemaining <= 0)
            {
                _clock.Stop();
                _gameActive = false;
                UpdateBoard(reveal: true);
                MessageBox.Show("Out of rounds. Game over!", "Defeat",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                if (btnSubmit != null) btnSubmit.Enabled = false;
                if (btnSonar != null) btnSonar.Enabled = false;
                if (btnStart != null) btnStart.Enabled = true;
                if (txtRounds != null) txtRounds.Enabled = true;
            }

            txtCoord.SelectAll();
            txtCoord.Focus();
        }

        private void btnSonar_Click(object sender, EventArgs e)
        {
            if (!_gameActive || _board == null) return;

            if (!_sonarAvailable)
            {
                MessageBox.Show("You already used your sonar.", "Sonar",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (txtCoord == null)
            {
                MessageBox.Show("Coordinate textbox (txtCoord) not found on the Form.", "Configuration Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string input = txtCoord.Text.Trim().ToUpper();
            if (!TryParseCoordinate(input, out int row, out int col, out string error))
            {
                MessageBox.Show(error, "Invalid Coordinate", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtCoord.SelectAll();
                txtCoord.Focus();
                return;
            }

            int count = _board.SonarPing(row, col);
            _sonarAvailable = false;
            UpdateStatus($"Sonar ping at {input}: detected {count} ship tile(s) in 3×3.");

            txtCoord.SelectAll();
            txtCoord.Focus();
        }

        private void btnNewGame_Click(object sender, EventArgs e)
        {
            if (_gameActive)
            {
                var ans = MessageBox.Show("Quit current game and start a new one?",
                    "New Game", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (ans != DialogResult.Yes) return;
            }

            ResetUiForNewSession();
            StartNewGame();
        }

        private void btnQuit_Click(object sender, EventArgs e)
        {
            if (_gameActive)
            {
                var ans = MessageBox.Show("Are you sure you want to quit?",
                    "Quit", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (ans != DialogResult.Yes) return;
            }
            Close();
        }

        private static bool TryParseCoordinate(string input, out int row, out int col, out string error)
        {
            // Valid inputs: A1..A10, B1..B10, ... J10
            row = col = -1;
            error = "";

            if (string.IsNullOrWhiteSpace(input))
            {
                error = "Please enter a coordinate like A1 or J10.";
                return false;
            }

            // Allow optional whitespace between letter and number
            var m = Regex.Match(input, @"^([A-J])\s*(10|[1-9])$");
            if (!m.Success)
            {
                error = "Coordinate must be in the range A1..J10.";
                return false;
            }

            char rch = m.Groups[1].Value[0];
            row = rch - 'A';
            col = int.Parse(m.Groups[2].Value) - 1;
            return true;
        }

        // === Sound helpers with graceful fallback ===
        private void PlayHit()
        {
            try
            {
                if (_hitSound != null) _hitSound.Play();
                else SystemSounds.Asterisk.Play();
            }
            catch { SystemSounds.Asterisk.Play(); }
        }

        private void PlayMiss()
        {
            try
            {
                if (_missSound != null) _missSound.Play();
                else SystemSounds.Hand.Play();
            }
            catch { SystemSounds.Hand.Play(); }
        }

        private void PlayRepeat()
        {
            try
            {
                if (_repeatSound != null) _repeatSound.Play();
                else SystemSounds.Beep.Play();
            }
            catch { SystemSounds.Beep.Play(); }
        }

        private void txtCoord_TextChanged(object sender, EventArgs e)
        {

        }
    }

    // Small helper to count sunk ships (uses arrays/collections & LINQ per rubric)
    internal static class BoardExtensions
    {
        public static int ShipsSunkCount(this Board b) =>
            b?.Ships.Count(s => s.IsSunk()) ?? 0;
    }
}

