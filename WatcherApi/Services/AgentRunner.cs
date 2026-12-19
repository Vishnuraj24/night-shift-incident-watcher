using System.Net.Http.Json;
using System.Text.Json;

namespace WatcherApi.Services;

public interface IAgentRunner
{
    Task<string> AnalyzeIncidentAsync(string exceptionType, string message, string stackTrace, CancellationToken cancellationToken = default);
}

public class OmegaAgentRunner : IAgentRunner
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<OmegaAgentRunner> _logger;
    private readonly string? _omegaEndpoint;
    private readonly string? _omegaApiKey;

    public OmegaAgentRunner(HttpClient httpClient, IConfiguration configuration, ILogger<OmegaAgentRunner> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _omegaEndpoint = configuration["Omega:Endpoint"] ?? Environment.GetEnvironmentVariable("OMEGA_ENDPOINT");
        _omegaApiKey = configuration["Omega:ApiKey"] ?? Environment.GetEnvironmentVariable("OMEGA_API_KEY");
    }

    public async Task<string> AnalyzeIncidentAsync(string exceptionType, string message, string stackTrace, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(_omegaEndpoint))
        {
            _logger.LogWarning("Omega endpoint not configured. Returning [DEGRADED / FALLBACK] report.");
            return GenerateFallbackReport(exceptionType, message, stackTrace, "Omega endpoint not configured.");
        }

        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(15)); // 15-second timeout

            var requestPayload = new
            {
                exception_type = exceptionType,
                message = message,
                stack_trace = stackTrace
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, _omegaEndpoint)
            {
                Content = JsonContent.Create(requestPayload)
            };

            if (!string.IsNullOrEmpty(_omegaApiKey))
            {
                request.Headers.Add("Authorization", $"Bearer {_omegaApiKey}");
            }

            var response = await _httpClient.SendAsync(request, cts.Token);

            if ((int)response.StatusCode == 429)
            {
                _logger.LogWarning("Omega API rate limit (HTTP 429) encountered. Returning [DEGRADED / FALLBACK] report.");
                return GenerateFallbackReport(exceptionType, message, stackTrace, "Omega API Rate Limit Exceeded (HTTP 429).");
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Omega API returned status {StatusCode}. Returning [DEGRADED / FALLBACK] report.", response.StatusCode);
                return GenerateFallbackReport(exceptionType, message, stackTrace, $"Omega API returned status {response.StatusCode}.");
            }

            var jsonResult = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cts.Token);
            if (jsonResult.TryGetProperty("analysis", out var analysisProp) && analysisProp.GetString() is { } analysisText)
            {
                return analysisText;
            }

            return await response.Content.ReadAsStringAsync(cts.Token);
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Omega agent analysis timed out or was cancelled. Returning [DEGRADED / FALLBACK] report.");
            return GenerateFallbackReport(exceptionType, message, stackTrace, "Omega Agent Request Timed Out / Cancelled.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error communicating with Omega agent endpoint. Returning [DEGRADED / FALLBACK] report.");
            return GenerateFallbackReport(exceptionType, message, stackTrace, $"Exception: {ex.Message}");
        }
    }

    private static string GenerateFallbackReport(string exceptionType, string message, string stackTrace, string reason)
    {
        return $@"# Incident Analysis Report [DEGRADED / FALLBACK]

**Timestamp**: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC
**Status**: [DEGRADED / FALLBACK]
**Reason**: {reason}

## Exception Details
- **Type**: `{exceptionType}`
- **Message**: `{message}`

## Stack Trace
```
{stackTrace}
```

## Automated Triage
Due to external crew unavailability, rate-limiting, or timeout, the Omega agent ran in fallback mode.
- **Recommended Action**: Review stack trace and verify input parsing parameters.
";
    }
}
