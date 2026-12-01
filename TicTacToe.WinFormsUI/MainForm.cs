using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using TicTacToe.Contracts.DTO;
using TicTacToe.Contracts.Enums;
using TicTacToe.WinFormsUI.Services;
using TicTacToe.WinFormsUI.Views;

namespace TicTacToe.WinFormsUI
{
    public partial class MainForm : Form
    {
        private readonly ApiClient _apiClient;
        private readonly GameHubClient _hubClient;
        private readonly Panel _contentPanel;

        public MainForm(ApiClient apiClient, GameHubClient hubClient)
        {
            InitializeComponent();

            _apiClient = apiClient;
            _hubClient = hubClient;

            _contentPanel = new Panel
            {
                Dock = DockStyle.Fill
            };

            ConfigureWindow();
            ShowAuthView();
        }

        private void ConfigureWindow()
        {
            Text = "Tic-Tac-Toe";
            Size = new Size(560, 660);
            MinimumSize = new Size(500, 600);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(24, 26, 32);
            ForeColor = Color.White;

            Controls.Add(_contentPanel);
        }

        private void ShowView(UserControl nextView)
        {
            foreach (Control oldControl in _contentPanel.Controls)
            {
                oldControl.Dispose();
            }
            _contentPanel.Controls.Clear();

            nextView.Dock = DockStyle.Fill;
            _contentPanel.Controls.Add(nextView);
        }

        public void ShowAuthView()
        {
            var authView = new AuthView(_apiClient, OnAuthenticatedAsync);
            ShowView(authView);
        }

        public void ShowMenuView()
        {
            var menuView = new MenuView(
                username: _apiClient.CurrentUsername ?? "Player",
                onPlayHotSeat: StartHotSeatAsync,
                onPlayVsBot: StartVsBotAsync,
                onShowHistory: ShowHistoryView,
                onLogout: ShowAuthView);

            ShowView(menuView);
        }

        public void ShowHistoryView()
        {
            var historyView = new HistoryView(_apiClient, onBack: ShowMenuView);
            ShowView(historyView);
        }

        private async Task OnAuthenticatedAsync()
        {
            try
            {
                await _hubClient.ConnectAsync(_apiClient.Token!);
                ShowMenuView();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Failed to connect to SignalR hub:\n{ex.Message}\n\nMake sure TicTacToe.Api is running.",
                    "Connection Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        public void ShowGameView(GameResponse game, string playerXName, string playerOName, bool isVsBot)
        {
            var gameView = new GameView(
                game,
                playerXName,
                playerOName,
                isVsBot,
                _hubClient,
                onBackToMenu: ShowMenuView);

            ShowView(gameView);
        }

        private async Task StartHotSeatAsync(string playerOName)
        {
            var game = await _apiClient.CreateGameAsync(new CreateGameRequest(GameMode.HotSeat));
            await _hubClient.WaitForGameAsync(game.Id);

            var playerXName = _apiClient.CurrentUsername ?? "Player X";
            ShowGameView(game, playerXName, playerOName, isVsBot: false);
        }

        private async Task StartVsBotAsync(BotDifficulty difficulty)
        {
            var game = await _apiClient.CreateGameAsync(new CreateGameRequest(GameMode.VsBot, difficulty));
            await _hubClient.WaitForGameAsync(game.Id);

            var playerXName = _apiClient.CurrentUsername ?? "Player";
            ShowGameView(game, playerXName, $"Bot ({difficulty})", isVsBot: true);
        }
    }
}