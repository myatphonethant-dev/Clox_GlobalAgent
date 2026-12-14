using Clox.AI.Gemini;
using Clox.Core.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Clox.AI;

public static class DependencyInjection
{
    public static IServiceCollection AddCloxAI(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<GeminiOptions>(
            configuration.GetSection(GeminiOptions.SectionName));

        services.AddHttpClient<IAiProvider, GeminiAiProvider>()
            .AddStandardResilienceHandler();

        return services;
    }
}