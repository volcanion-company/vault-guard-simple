using Microsoft.Extensions.DependencyInjection;
using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;
using Polly.Timeout;

namespace VaultGuard.Api.Configuration;

/// <summary>
/// Extension methods for configuring Polly resilience policies.
/// </summary>
public static class ResiliencePoliciesExtensions
{
    /// <summary>
    /// Adds resilience policies for database operations and external services.
    /// </summary>
    public static IServiceCollection AddResiliencePolicies(this IServiceCollection services)
    {
        // Add Polly registry
        services.AddResiliencePipeline("database-resilience", builder =>
        {
            // Retry policy with exponential backoff
            builder.AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = 3,
                Delay = TimeSpan.FromSeconds(1),
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = true,
                ShouldHandle = new PredicateBuilder().Handle<TimeoutException>()
                    .Handle<HttpRequestException>()
                    .Handle<Npgsql.NpgsqlException>()
            });

            // Circuit breaker to prevent cascading failures
            builder.AddCircuitBreaker(new CircuitBreakerStrategyOptions
            {
                FailureRatio = 0.5, // Break if 50% of requests fail
                MinimumThroughput = 10, // Minimum 10 requests before evaluating
                SamplingDuration = TimeSpan.FromSeconds(30),
                BreakDuration = TimeSpan.FromSeconds(30), // Stay open for 30 seconds
                ShouldHandle = new PredicateBuilder().Handle<TimeoutException>()
                    .Handle<HttpRequestException>()
                    .Handle<Npgsql.NpgsqlException>()
            });

            // Timeout policy
            builder.AddTimeout(new TimeoutStrategyOptions
            {
                Timeout = TimeSpan.FromSeconds(30)
            });
        });

        // Resilience for external HTTP calls (if any)
        services.AddResiliencePipeline("http-resilience", builder =>
        {
            builder.AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = 2,
                Delay = TimeSpan.FromMilliseconds(500),
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = true,
                ShouldHandle = new PredicateBuilder()
                    .Handle<HttpRequestException>()
                    .Handle<TimeoutException>()
            });

            builder.AddCircuitBreaker(new CircuitBreakerStrategyOptions
            {
                FailureRatio = 0.5,
                MinimumThroughput = 5,
                SamplingDuration = TimeSpan.FromSeconds(20),
                BreakDuration = TimeSpan.FromSeconds(15),
                ShouldHandle = new PredicateBuilder()
                    .Handle<HttpRequestException>()
                    .Handle<TimeoutException>()
            });

            builder.AddTimeout(new TimeoutStrategyOptions
            {
                Timeout = TimeSpan.FromSeconds(10)
            });
        });

        // Resilience for Redis operations
        services.AddResiliencePipeline("redis-resilience", builder =>
        {
            builder.AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = 2,
                Delay = TimeSpan.FromMilliseconds(100),
                BackoffType = DelayBackoffType.Linear,
                ShouldHandle = new PredicateBuilder()
                    .Handle<StackExchange.Redis.RedisConnectionException>()
                    .Handle<StackExchange.Redis.RedisTimeoutException>()
            });

            builder.AddCircuitBreaker(new CircuitBreakerStrategyOptions
            {
                FailureRatio = 0.7, // More tolerant for cache
                MinimumThroughput = 5,
                SamplingDuration = TimeSpan.FromSeconds(15),
                BreakDuration = TimeSpan.FromSeconds(10),
                ShouldHandle = new PredicateBuilder()
                    .Handle<StackExchange.Redis.RedisConnectionException>()
                    .Handle<StackExchange.Redis.RedisTimeoutException>()
            });

            builder.AddTimeout(new TimeoutStrategyOptions
            {
                Timeout = TimeSpan.FromSeconds(5)
            });
        });

        return services;
    }
}
