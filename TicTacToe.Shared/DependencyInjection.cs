using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TicTacToe.Shared.Services;
using TicTacToe.Shared.Settings;

namespace TicTacToe.Shared
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddTicTacToeClient(this IServiceCollection services)
        {
            services.AddOptions<ApiSettings>()
                .BindConfiguration(ApiSettings.SectionName)
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.AddHttpClient("GameApi", (sp, client) =>
            {
                var settings = sp.GetRequiredService<IOptions<ApiSettings>>().Value;
                client.BaseAddress = new Uri(settings.BaseUrl.TrimEnd('/') + "/");
            });

            services.AddSingleton<ApiClient>(sp =>
            {
                var factory = sp.GetRequiredService<IHttpClientFactory>();
                return new ApiClient(factory.CreateClient("GameApi"));
            });

            services.AddSingleton<GameHubClient>();

            return services;
        }
    }
}