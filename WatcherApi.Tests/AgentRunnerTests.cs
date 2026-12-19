using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Moq.Protected;
using WatcherApi.Services;
using Xunit;

namespace WatcherApi.Tests;

public class AgentRunnerTests
{
    [Fact]
    public async Task OmegaAgentRunner_ReturnsFallbackReport_WhenEndpointNotConfigured()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>()).Build();
        var httpClient = new HttpClient();
        var runner = new OmegaAgentRunner(httpClient, config, NullLogger<OmegaAgentRunner>.Instance);

        var result = await runner.AnalyzeIncidentAsync("FormatException", "Invalid date", "at ...", CancellationToken.None);

        Assert.Contains("[DEGRADED / FALLBACK]", result);
        Assert.Contains("FormatException", result);
    }

    [Fact]
    public async Task OmegaAgentRunner_ReturnsFallbackReport_WhenHttp429RateLimit()
    {
        var handlerMock = new Mock<HttpMessageHandler>();
        handlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(new HttpResponseMessage(HttpStatusCode.TooManyRequests));

        var httpClient = new HttpClient(handlerMock.Object)
        {
            BaseAddress = new Uri("https://api.omega.ai")
        };

        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            {"Omega:Endpoint", "https://api.omega.ai/analyze"}
        }).Build();

        var runner = new OmegaAgentRunner(httpClient, config, NullLogger<OmegaAgentRunner>.Instance);

        var result = await runner.AnalyzeIncidentAsync("FormatException", "Invalid date", "at ...", CancellationToken.None);

        Assert.Contains("[DEGRADED / FALLBACK]", result);
        Assert.Contains("Rate Limit", result);
    }
}
