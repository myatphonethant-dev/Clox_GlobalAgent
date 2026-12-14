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

        services.AddHttpClient<IAiProvider, GeminiAiProvider>(client =>
            {
                client.Timeout = TimeSpan.FromMinutes(3);
            })
            .AddStandardResilienceHandler(options =>
            {
                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(60);
                options.TotalRequestTimeout.Timeout = TimeSpan.FromMinutes(3);
                options.CircuitBreaker.SamplingDuration = TimeSpan.FromMinutes(2);
            });

        return services;
    }
}