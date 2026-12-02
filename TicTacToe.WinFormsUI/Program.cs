using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using TicTacToe.Shared;

namespace TicTacToe.WinFormsUI
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            // Global UI exception handler so the app shows a friendly dialog instead of crashing
            Application.ThreadException += (sender, args) =>
            {
                MessageBox.Show(
                    args.Exception.Message,
                    "Unexpected Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            };

            var builder = Host.CreateApplicationBuilder();
            ConfigureServices(builder);

            using var host = builder.Build();

            var mainForm = host.Services.GetRequiredService<MainForm>();
            Application.Run(mainForm);
        }

        private static void ConfigureServices(HostApplicationBuilder builder)
        {
            builder.Services.AddTicTacToeClient();
            builder.Services.AddTransient<MainForm>();
        }
    }
}