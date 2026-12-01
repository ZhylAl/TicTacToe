using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using TicTacToe.WinFormsUI.Services;

namespace TicTacToe.WinFormsUI.Views
{
    public class HistoryView : UserControl
    {
        private readonly ApiClient _apiClient;
        private readonly DataGridView _grid;
        private readonly Label _statusLabel;
        private readonly Button _refreshButton;

        public HistoryView(ApiClient apiClient, Action onBack)
        {
            _apiClient = apiClient;

            BackColor = Color.FromArgb(24, 26, 32);
            ForeColor = Color.White;
            Padding = new Padding(16);

            var titleLabel = new Label
            {
                Text = "📜 Recent Games History",
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                ForeColor = Color.Gold,
                Dock = DockStyle.Top,
                Height = 42
            };

            _statusLabel = new Label
            {
                Text = "Loading...",
                ForeColor = Color.Silver,
                Dock = DockStyle.Top,
                Height = 24
            };

            _grid = CreateGrid();

            var bottomPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 48,
                FlowDirection = FlowDirection.RightToLeft
            };

            var backButton = CreateButton("⬅ Back to Menu", Color.FromArgb(80, 86, 102));
            backButton.Click += (_, _) => onBack();

            _refreshButton = CreateButton("🔄 Refresh", Color.FromArgb(41, 128, 185));
            _refreshButton.Click += async (_, _) => await LoadHistoryAsync();

            bottomPanel.Controls.Add(backButton);
            bottomPanel.Controls.Add(_refreshButton);

            Controls.Add(_grid);
            Controls.Add(_statusLabel);
            Controls.Add(titleLabel);
            Controls.Add(bottomPanel);

            Load += async (_, _) => await LoadHistoryAsync();
        }

        private async Task LoadHistoryAsync()
        {
            _refreshButton.Enabled = false;
            _statusLabel.Text = "Loading history from server...";
            _grid.Rows.Clear();

            try
            {
                var games = await _apiClient.GetHistoryAsync();
                if (IsDisposed) return;

                foreach (var game in games)
                {
                    int rowIndex = _grid.Rows.Add(
                        game.Id.ToString()[..8],
                        game.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
                        game.PlayerXName,
                        game.PlayerOName ?? "Waiting...",
                        game.Status,
                        game.Result ?? "-"
                    );

                    _grid.Rows[rowIndex].Cells[0].ToolTipText = game.Id.ToString();
                }

                _statusLabel.Text = games.Count == 0
                    ? "No games found yet. Play some matches first!"
                    : $"Showing last {games.Count} games (UTC time)";
            }
            catch (Exception ex)
            {
                _statusLabel.Text = $"Failed to load history: {ex.Message}";
            }
            finally
            {
                if (!IsDisposed)
                {
                    _refreshButton.Enabled = true;
                }
            }
        }

        private static DataGridView CreateGrid()
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.FromArgb(30, 33, 40),
                BorderStyle = BorderStyle.None,
                GridColor = Color.FromArgb(50, 55, 65),
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeight = 34,
                RowTemplate = { Height = 30 }
            };

            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(40, 44, 52);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.Cyan;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9, FontStyle.Bold);

            grid.DefaultCellStyle.BackColor = Color.FromArgb(30, 33, 40);
            grid.DefaultCellStyle.ForeColor = Color.White;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(52, 73, 94);

            grid.Columns.Add("Id", "Game ID");
            grid.Columns[0].FillWeight = 65;
            grid.Columns.Add("Date", "Date");
            grid.Columns.Add("PlayerX", "Player X");
            grid.Columns.Add("PlayerO", "Player O");
            grid.Columns.Add("Status", "Status");
            grid.Columns.Add("Result", "Result");

            return grid;
        }

        private static Button CreateButton(string text, Color backColor)
        {
            return new Button
            {
                Text = text,
                Width = 140,
                Height = 36,
                FlatStyle = FlatStyle.Flat,
                BackColor = backColor,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand,
                FlatAppearance = { BorderSize = 0 }
            };
        }
    }
}