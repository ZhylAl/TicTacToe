using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using TicTacToe.WinFormsUI.Services;

namespace TicTacToe.WinFormsUI.Views
{
    public class AuthView : UserControl
    {
        private readonly ApiClient _apiClient;
        private readonly Func<Task> _onAuthenticated;

        private bool _isRegisterMode;

        private readonly Button _guestButton;
        private readonly Label _usernameLabel;
        private readonly TextBox _usernameBox;
        private readonly TextBox _emailBox;
        private readonly TextBox _passwordBox;

        private readonly Button _submitButton;
        private readonly LinkLabel _toggleModeLink;
        private readonly Label _statusLabel;

        public AuthView(ApiClient apiClient, Func<Task> onAuthenticated)
        {
            _apiClient = apiClient;
            _onAuthenticated = onAuthenticated;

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
            container.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
            container.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            container.RowStyles.Add(new RowStyle(SizeType.Percent, 55));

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
                Text = "TIC-TAC-TOE",
                Font = new Font("Segoe UI", 24, FontStyle.Bold),
                ForeColor = Color.Cyan,
                TextAlign = ContentAlignment.MiddleCenter,
                Width = 320,
                Height = 50
            };

            var subtitleLabel = new Label
            {
                Text = "Play vs Bot or Friend online",
                Font = new Font("Segoe UI", 10),
                ForeColor = Color.Silver,
                TextAlign = ContentAlignment.MiddleCenter,
                Width = 320,
                Height = 25,
                Margin = new Padding(0, 0, 0, 15)
            };

            _guestButton = CreateButton("⚡ Play as Guest", Color.FromArgb(0, 150, 136), 44);
            _guestButton.Click += async (_, _) => await HandleGuestAsync();

            var dividerLabel = new Label
            {
                Text = "─── or sign in with account ───",
                ForeColor = Color.Gray,
                TextAlign = ContentAlignment.MiddleCenter,
                Width = 320,
                Height = 35
            };

            _usernameLabel = CreateFieldLabel("Username");
            _usernameBox = CreateTextBox();

            var emailLabel = CreateFieldLabel("Email");
            _emailBox = CreateTextBox();

            var passwordLabel = CreateFieldLabel("Password");
            _passwordBox = CreateTextBox(isPassword: true);

            _submitButton = CreateButton("🔑 Login", Color.FromArgb(41, 128, 185), 42);
            _submitButton.Margin = new Padding(0, 15, 0, 8);
            _submitButton.Click += async (_, _) => await HandleSubmitAsync();

            _toggleModeLink = new LinkLabel
            {
                Width = 320,
                Height = 25,
                TextAlign = ContentAlignment.MiddleCenter,
                LinkColor = Color.Cyan,
                ActiveLinkColor = Color.White,
                Font = new Font("Segoe UI", 9)
            };
            _toggleModeLink.LinkClicked += (_, _) => SetMode(!_isRegisterMode);

            _statusLabel = new Label
            {
                ForeColor = Color.IndianRed,
                Font = new Font("Segoe UI", 9),
                MaximumSize = new Size(320, 0),
                AutoSize = true,
                Margin = new Padding(0, 6, 0, 0)
            };

            card.Controls.Add(titleLabel);
            card.Controls.Add(subtitleLabel);
            card.Controls.Add(_guestButton);
            card.Controls.Add(dividerLabel);
            card.Controls.Add(_usernameLabel);
            card.Controls.Add(_usernameBox);
            card.Controls.Add(emailLabel);
            card.Controls.Add(_emailBox);
            card.Controls.Add(passwordLabel);
            card.Controls.Add(_passwordBox);
            card.Controls.Add(_submitButton);
            card.Controls.Add(_toggleModeLink);
            card.Controls.Add(_statusLabel);

            container.Controls.Add(card, 1, 1);
            Controls.Add(container);

            SetMode(registerMode: false);
        }

        private void SetMode(bool registerMode)
        {
            _isRegisterMode = registerMode;
            _usernameLabel.Visible = registerMode;
            _usernameBox.Visible = registerMode;

            _submitButton.Text = registerMode ? "📝 Create Account" : "🔑 Login";
            _toggleModeLink.Text = registerMode
                ? "Already have an account? Back to Login"
                : "Don't have an account? Register";
            _statusLabel.Text = string.Empty;
        }

        private async Task HandleGuestAsync()
        {
            await ExecuteAuthActionAsync("Creating guest session...", async () =>
            {
                var success = await _apiClient.GuestLoginAsync();
                if (!success)
                {
                    ShowError("Failed to create guest session. Check if API is running.");
                    return;
                }

                await _onAuthenticated();
            });
        }

        private async Task HandleSubmitAsync()
        {
            var email = _emailBox.Text.Trim();
            var password = _passwordBox.Text;
            var username = _usernameBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password) ||
                (_isRegisterMode && string.IsNullOrWhiteSpace(username)))
            {
                ShowError("Please fill in all required fields.");
                return;
            }

            if (!System.Net.Mail.MailAddress.TryCreate(email, out _))
            {
                ShowError("Please enter a valid email address.");
                return;
            }

            await ExecuteAuthActionAsync(_isRegisterMode ? "Registering..." : "Logging in...", async () =>
            {
                if (_isRegisterMode)
                {
                    var (registered, error) = await _apiClient.RegisterAsync(email, username, password);
                    if (!registered)
                    {
                        ShowError($"Registration failed:\n{error}");
                        return;
                    }
                }

                var loggedIn = await _apiClient.LoginAsync(email, password);
                if (!loggedIn)
                {
                    ShowError("Invalid email or password.");
                    return;
                }

                await _onAuthenticated();
            });
        }

        private async Task ExecuteAuthActionAsync(string loadingMessage, Func<Task> action)
        {
            SetLoading(true, loadingMessage);
            try
            {
                await action();
            }
            catch (Exception ex)
            {
                ShowError($"Connection error: {ex.Message}");
            }
            finally
            {
                if (!IsDisposed)
                {
                    SetLoading(false);
                }
            }
        }

        private void SetLoading(bool isLoading, string message = "")
        {
            _guestButton.Enabled = !isLoading;
            _submitButton.Enabled = !isLoading;
            _toggleModeLink.Enabled = !isLoading;

            if (isLoading)
            {
                _statusLabel.ForeColor = Color.LightGray;
                _statusLabel.Text = message;
            }
        }

        private void ShowError(string message)
        {
            _statusLabel.ForeColor = Color.IndianRed;
            _statusLabel.Text = message;
        }

        private static Button CreateButton(string text, Color backColor, int height)
        {
            return new Button
            {
                Text = text,
                Width = 320,
                Height = height,
                FlatStyle = FlatStyle.Flat,
                BackColor = backColor,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Cursor = Cursors.Hand,
                FlatAppearance = { BorderSize = 0 }
            };
        }

        private static Label CreateFieldLabel(string text)
        {
            return new Label
            {
                Text = text,
                ForeColor = Color.Silver,
                Font = new Font("Segoe UI", 9),
                Width = 320,
                Height = 20,
                Margin = new Padding(0, 6, 0, 2)
            };
        }

        private static TextBox CreateTextBox(bool isPassword = false)
        {
            return new TextBox
            {
                Width = 320,
                Font = new Font("Segoe UI", 11),
                BackColor = Color.FromArgb(35, 39, 48),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                UseSystemPasswordChar = isPassword
            };
        }
    }
}