using System;
using System.Net.Http;
using System.Windows.Forms;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using TicTacToe.WinFormsUI.Services;
using TicTacToe.WinFormsUI.Settings;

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

            // Fail-fast check: triggers DataAnnotations validation on startup
            _ = host.Services.GetRequiredService<IOptions<ApiSettings>>().Value;

            var mainForm = host.Services.GetRequiredService<MainForm>();
            Application.Run(mainForm);
        }

        private static void ConfigureServices(HostApplicationBuilder builder)
        {
            builder.Services.AddOptions<ApiSettings>()
                .BindConfiguration(ApiSettings.SectionName)
                .ValidateDataAnnotations()
                .ValidateOnStart();

            builder.Services.AddHttpClient("GameApi", (sp, client) =>
            {
                var settings = sp.GetRequiredService<IOptions<ApiSettings>>().Value;
                client.BaseAddress = new Uri(settings.BaseUrl.TrimEnd('/') + "/");
            });

            builder.Services.AddSingleton<ApiClient>(sp =>
            {
                var factory = sp.GetRequiredService<IHttpClientFactory>();
                return new ApiClient(factory.CreateClient("GameApi"));
            });

            builder.Services.AddSingleton<GameHubClient>();
            builder.Services.AddTransient<MainForm>();
        }
    }
}