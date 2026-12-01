using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using TicTacToe.Contracts.DTO;
using TicTacToe.Contracts.Enums;
using TicTacToe.WinFormsUI.Services;

namespace TicTacToe.WinFormsUI.Views
{
    public class GameView : UserControl
    {
        private static readonly int[][] WinConditions =
        {
            new[] { 0, 1, 2 },
            new[] { 3, 4, 5 },
            new[] { 6, 7, 8 },
            new[] { 0, 3, 6 },
            new[] { 1, 4, 7 },
            new[] { 2, 5, 8 },
            new[] { 0, 4, 8 },
            new[] { 2, 4, 6 }
        };

        private readonly GameHubClient _hubClient;
        private readonly string _playerXName;
        private readonly string _playerOName;
        private readonly bool _isVsBot;

        private GameResponse _currentGame;
        private bool _isWaitingForServer;

        private readonly Label _statusLabel;
        private readonly Button[] _cells = new Button[9];

        public GameView(
            GameResponse initialGame,
            string playerXName,
            string playerOName,
            bool isVsBot,
            GameHubClient hubClient,
            Action onBackToMenu)
        {
            _currentGame = initialGame;
            _playerXName = playerXName;
            _playerOName = playerOName;
            _isVsBot = isVsBot;
            _hubClient = hubClient;

            BackColor = Color.FromArgb(24, 26, 32);
            ForeColor = Color.White;
            Padding = new Padding(20);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));  // Matchup header
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 45));  // Turn / result status
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // 3x3 Board
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 55));  // Bottom controls

            var matchupLabel = new Label
            {
                Text = $"{playerXName} (X)   vs   {playerOName} (O)",
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = Color.Silver,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill
            };

            _statusLabel = new Label
            {
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill
            };

            var boardContainer = CreateBoardGrid();

            var backButton = new Button
            {
                Text = "⬅ Back to Menu",
                Width = 180,
                Height = 40,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(80, 86, 102),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.None,
                TabStop = false,
                FlatAppearance = { BorderSize = 0 }
            };
            backButton.Click += (_, _) => onBackToMenu();

            layout.Controls.Add(matchupLabel, 0, 0);
            layout.Controls.Add(_statusLabel, 0, 1);
            layout.Controls.Add(boardContainer, 0, 2);
            layout.Controls.Add(backButton, 0, 3);

            Controls.Add(layout);

            _hubClient.OnGameUpdated += HandleGameUpdated;
            UpdateBoardUI();
        }

        private Panel CreateBoardGrid()
        {
            var grid = new TableLayoutPanel
            {
                Size = new Size(330, 330),
                ColumnCount = 3,
                RowCount = 3,
                BackColor = Color.FromArgb(45, 50, 62),
                Padding = new Padding(4)
            };

            for (int i = 0; i < 3; i++)
            {
                grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
                grid.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));
            }

            for (int i = 0; i < 9; i++)
            {
                int cellIndex = i;
                var btn = new Button
                {
                    Dock = DockStyle.Fill,
                    Margin = new Padding(4),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(30, 34, 42),
                    Font = new Font("Segoe UI", 32, FontStyle.Bold),
                    Cursor = Cursors.Hand,
                    TabStop = false,
                    FlatAppearance = { BorderSize = 0 }
                };

                btn.Click += async (_, _) => await OnCellClickedAsync(cellIndex);
                _cells[i] = btn;
                grid.Controls.Add(btn, i % 3, i / 3);
            }

            var wrapper = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 3
            };
            wrapper.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            wrapper.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            wrapper.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            wrapper.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            wrapper.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            wrapper.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

            wrapper.Controls.Add(grid, 1, 1);
            return wrapper;
        }

        private async Task OnCellClickedAsync(int position)
        {
            if (_isWaitingForServer || _currentGame.Status != GameStatus.InProgress)
                return;

            if (_isVsBot && _currentGame.CurrentTurn != CellState.X)
                return;

            if (_currentGame.Board[position] != CellState.Empty)
                return;

            _isWaitingForServer = true;
            UpdateBoardUI();

            try
            {
                await _hubClient.MakeMoveAsync(_currentGame.Id, position);
            }
            catch (Exception ex)
            {
                _isWaitingForServer = false;
                UpdateBoardUI();
                MessageBox.Show($"Move failed:\n{ex.Message}", "Game Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void HandleGameUpdated(GameResponse updatedGame)
        {
            if (updatedGame.Id != _currentGame.Id || IsDisposed)
                return;

            // Marshal update from SignalR background thread onto the WinForms UI thread
            if (InvokeRequired)
            {
                BeginInvoke(() => ApplyGameState(updatedGame));
                return;
            }

            ApplyGameState(updatedGame);
        }

        private void ApplyGameState(GameResponse updatedGame)
        {
            _currentGame = updatedGame;
            _isWaitingForServer = false;
            UpdateBoardUI();
        }

        private void UpdateBoardUI()
        {
            bool isFinished = _currentGame.Status == GameStatus.Finished;
            bool isBotTurn = _isVsBot && _currentGame.CurrentTurn == CellState.O && !isFinished;

            var winningCells = isFinished && _currentGame.WinnerId != null
                ? GetWinningCells(_currentGame.Board)
                : new HashSet<int>();

            for (int i = 0; i < 9; i++)
            {
                var cell = _cells[i];
                var state = _currentGame.Board[i];
                bool canClick = !isFinished && !isBotTurn && !_isWaitingForServer && state == CellState.Empty;
                bool isWinningCell = winningCells.Contains(i);

                cell.Text = state switch
                {
                    CellState.X => "X",
                    CellState.O => "O",
                    _ => string.Empty
                };

                cell.ForeColor = state switch
                {
                    CellState.X => Color.Cyan,
                    CellState.O => Color.Gold,
                    _ => Color.White
                };

                cell.BackColor = isWinningCell
                    ? Color.FromArgb(26, 92, 56)
                    : state == CellState.Empty
                        ? Color.FromArgb(30, 34, 42)
                        : Color.FromArgb(36, 41, 52);

                cell.FlatAppearance.BorderSize = isWinningCell ? 2 : 0;
                cell.FlatAppearance.BorderColor = Color.LimeGreen;

                cell.Cursor = canClick ? Cursors.Hand : Cursors.Default;
                cell.FlatAppearance.MouseOverBackColor = canClick
                    ? Color.FromArgb(46, 52, 66)
                    : cell.BackColor;
                cell.FlatAppearance.MouseDownBackColor = canClick
                    ? Color.FromArgb(56, 63, 80)
                    : cell.BackColor;
            }

            if (isFinished)
            {
                if (_currentGame.WinnerId != null)
                {
                    var isXWinner = _currentGame.WinnerId == _currentGame.PlayerXId;
                    var winnerName = isXWinner ? _playerXName : _playerOName;
                    _statusLabel.ForeColor = Color.LimeGreen;
                    _statusLabel.Text = $"🏆 Winner: {winnerName}!";
                }
                else
                {
                    _statusLabel.ForeColor = Color.Gold;
                    _statusLabel.Text = "🤝 It's a Draw!";
                }
            }
            else if (isBotTurn)
            {
                _statusLabel.ForeColor = Color.Gold;
                _statusLabel.Text = $"🤖 {_playerOName} is thinking...";
            }
            else
            {
                bool isXTurn = _currentGame.CurrentTurn == CellState.X;
                _statusLabel.ForeColor = isXTurn ? Color.Cyan : Color.Gold;
                _statusLabel.Text = isXTurn
                    ? $"Turn: {_playerXName} (X)"
                    : $"Turn: {_playerOName} (O)";
            }
        }

        private static HashSet<int> GetWinningCells(CellState[] board)
        {
            foreach (var line in WinConditions)
            {
                var first = board[line[0]];
                if (first != CellState.Empty &&
                    first == board[line[1]] &&
                    first == board[line[2]])
                {
                    return new HashSet<int>(line);
                }
            }

            return new HashSet<int>();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _hubClient.OnGameUpdated -= HandleGameUpdated;
            }
            base.Dispose(disposing);
        }
    }
}