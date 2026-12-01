using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using TicTacToe.Contracts.Enums;

namespace TicTacToe.WinFormsUI.Views
{
    public class MenuView : UserControl
    {
        private readonly TextBox _friendNameBox;
        private readonly ComboBox _difficultyCombo;
        private readonly Button _hotSeatButton;
        private readonly Button _vsBotButton;
        private readonly Button _historyButton;
        private readonly Button _logoutButton;

        public MenuView(
            string username,
            Func<string, Task> onPlayHotSeat,
            Func<BotDifficulty, Task> onPlayVsBot,
            Action onShowHistory,
            Action onLogout)
        {
            BackColor = Color.FromArgb(24, 26, 32);
            ForeColor = Color.White;

            var container = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 3
            };
            container.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            container.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 340));
            container.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            container.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
            container.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            container.RowStyles.Add(new RowStyle(SizeType.Percent, 60));

            var card = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                Width = 340,
                Padding = new Padding(10)
            };

            var titleLabel = new Label
            {
                Text = "MAIN MENU",
                Font = new Font("Segoe UI", 20, FontStyle.Bold),
                ForeColor = Color.Cyan,
                TextAlign = ContentAlignment.MiddleCenter,
                Width = 320,
                Height = 40
            };

            var userLabel = new Label
            {
                Text = $"Logged in as: {username}",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = Color.Gold,
                TextAlign = ContentAlignment.MiddleCenter,
                Width = 320,
                Height = 28,
                Margin = new Padding(0, 0, 0, 20)
            };

            // Hot-Seat section
            var friendLabel = new Label
            {
                Text = "Player O Nickname (Hot-Seat):",
                ForeColor = Color.Silver,
                Width = 320,
                Height = 20
            };

            _friendNameBox = new TextBox
            {
                Text = "Friend",
                Width = 320,
                Font = new Font("Segoe UI", 11),
                BackColor = Color.FromArgb(35, 39, 48),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Margin = new Padding(0, 2, 0, 8)
            };

            _hotSeatButton = CreateButton("👥 Play with Friend (Hot-Seat)", Color.FromArgb(41, 128, 185));
            _hotSeatButton.Margin = new Padding(0, 0, 0, 18);
            _hotSeatButton.Click += async (_, _) =>
            {
                var friendName = string.IsNullOrWhiteSpace(_friendNameBox.Text) ? "Friend" : _friendNameBox.Text.Trim();
                await ExecuteAsync(() => onPlayHotSeat(friendName));
            };

            // Vs Bot section
            var botLabel = new Label
            {
                Text = "Bot Difficulty:",
                ForeColor = Color.Silver,
                Width = 320,
                Height = 20
            };

            _difficultyCombo = new ComboBox
            {
                Width = 320,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 11),
                BackColor = Color.FromArgb(35, 39, 48),
                ForeColor = Color.White,
                DataSource = Enum.GetValues<BotDifficulty>(),
                Margin = new Padding(0, 2, 0, 8)
            };

            _vsBotButton = CreateButton("🤖 Play vs Bot", Color.FromArgb(0, 150, 136));
            _vsBotButton.Margin = new Padding(0, 0, 0, 22);
            _vsBotButton.Click += async (_, _) =>
            {
                var difficulty = (BotDifficulty)_difficultyCombo.SelectedItem!;
                await ExecuteAsync(() => onPlayVsBot(difficulty));
            };

            // History & Logout
            _historyButton = CreateButton("📜 Game History", Color.FromArgb(80, 86, 102));
            _historyButton.Margin = new Padding(0, 0, 0, 10);
            _historyButton.Click += (_, _) => onShowHistory();

            _logoutButton = CreateButton("🚪 Logout", Color.FromArgb(140, 50, 50));
            _logoutButton.Click += (_, _) => onLogout();

            card.Controls.Add(titleLabel);
            card.Controls.Add(userLabel);
            card.Controls.Add(friendLabel);
            card.Controls.Add(_friendNameBox);
            card.Controls.Add(_hotSeatButton);
            card.Controls.Add(botLabel);
            card.Controls.Add(_difficultyCombo);
            card.Controls.Add(_vsBotButton);
            card.Controls.Add(_historyButton);
            card.Controls.Add(_logoutButton);

            container.Controls.Add(card, 1, 1);
            Controls.Add(container);
        }

        private async Task ExecuteAsync(Func<Task> action)
        {
            SetButtonsEnabled(false);
            try
            {
                await action();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error starting game:\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!IsDisposed)
                {
                    SetButtonsEnabled(true);
                }
            }
        }

        private void SetButtonsEnabled(bool enabled)
        {
            _hotSeatButton.Enabled = enabled;
            _vsBotButton.Enabled = enabled;
            _historyButton.Enabled = enabled;
            _logoutButton.Enabled = enabled;
        }

        private static Button CreateButton(string text, Color backColor)
        {
            return new Button
            {
                Text = text,
                Width = 320,
                Height = 42,
                Margin = new Padding(0),
                FlatStyle = FlatStyle.Flat,
                BackColor = backColor,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Cursor = Cursors.Hand,
                FlatAppearance = { BorderSize = 0 }
            };
        }
    }
}