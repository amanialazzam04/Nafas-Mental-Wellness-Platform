using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Nafas.Services.LocalAi;

public static class OllamaFoundationRegistration
{
    public static IServiceCollection AddOllamaFoundation(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<OllamaFoundationOptions>(configuration.GetSection(OllamaFoundationOptions.SectionName));
        services.AddHttpClient(OllamaFoundationClient.HttpClientName, client =>
            {
                client.Timeout = Timeout.InfiniteTimeSpan;
                client.MaxResponseContentBufferSize = 1024 * 1024;
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                UseProxy = false,
                ConnectTimeout = TimeSpan.FromSeconds(2)
            })
            .RemoveAllLoggers();
        return services.AddSingleton<OllamaFoundationClient>();
    }
}
