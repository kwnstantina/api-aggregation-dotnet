using ApiAggregator.Api.Statistics;

namespace ApiAggregator.Api.Providers;

public static class ProviderRegistration
{
    /// <summary>
    /// Registers one external API: its own named, typed HttpClient with resilience
    /// (timeouts, retries, circuit breaker), exposed as an IExternalApiProvider.
    /// </summary>
    /// <param name="providerName">
    /// Name of the HttpClient. Every provider gets its own client, so base addresses,
    /// headers and circuit breakers are never shared.
    /// </param>
    public static IServiceCollection AddExternalApiProvider<TProvider>(
        this IServiceCollection services,
        string providerName,
        Action<IServiceProvider, HttpClient>? configureClient = null)
        where TProvider : class, IExternalApiProvider
    {
        var httpClient = services.AddHttpClient<TProvider>(providerName, (serviceProvider, client) =>
        {
            client.DefaultRequestHeaders.UserAgent.ParseAdd("ApiAggregator/1.0");
            configureClient?.Invoke(serviceProvider, client);
        });

        // Strategies, outer to inner: total timeout -> retry -> circuit breaker -> attempt timeout.
        // Worst case: 3 attempts x 3 s + backoff (~0.6 s) = ~9.6 s, so the 10 s total covers all attempts.
        httpClient.AddStandardResilienceHandler(resilience =>
        {
            resilience.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(10);
            resilience.AttemptTimeout.Timeout = TimeSpan.FromSeconds(3);

            resilience.Retry.MaxRetryAttempts = 2;
            resilience.Retry.Delay = TimeSpan.FromMilliseconds(200);

            // The default needs 100 calls in the window before the breaker can open;
            // this service makes far fewer, so the breaker would never trip.
            resilience.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(30); // at least 2 x attempt timeout
            resilience.CircuitBreaker.MinimumThroughput = 5;
            resilience.CircuitBreaker.FailureRatio = 0.5;
            resilience.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(15);
        });

    httpClient.AddHttpMessageHandler(serviceProvider => new
            StatisticsHandler(
            serviceProvider.GetRequiredService<IApiStatisticsStore>(),
            providerName,
            serviceProvider.GetRequiredService<TimeProvider>()));
            
    // The aggregation service asks for IEnumerable<IExternalApiProvider> and gets every registered provider.
    services.AddTransient<IExternalApiProvider>(serviceProvider => serviceProvider.GetRequiredService<TProvider>());
    
    return services;
    }
}
