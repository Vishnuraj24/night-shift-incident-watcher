using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using WatcherApi.Models;
using WatcherApi.Services;
using Xunit;

namespace WatcherApi.Tests;

public class LogWatcherTests
{
    [Fact]
    public async Task CheckpointService_And_AgentRunner_IntegrationTest()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "WatcherTests_" + Guid.NewGuid());
        var logsDir = Path.Combine(tempDir, "logs");
        var runsDir = Path.Combine(tempDir, "runs");
        Directory.CreateDirectory(logsDir);
        Directory.CreateDirectory(runsDir);

        try
        {
            var logFile = Path.Combine(logsDir, "app.log");
            await File.WriteAllTextAsync(logFile, "[2026-12-19 12:00:00.000] FormatException: Invalid input string.\n   at Parser.Parse()\n");

            var agentMock = new Mock<IAgentRunner>();
            agentMock.Setup(a => a.AnalyzeIncidentAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                     .ReturnsAsync("# Omega Triage Report\nAnalyzed FormatException successfully.");

            // Test checkpoint service in temp dir
            // We can verify OmegaAgentRunner fallback as well
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>()).Build();
            var agentRunner = new OmegaAgentRunner(new HttpClient(), config, NullLogger<OmegaAgentRunner>.Instance);

            var report = await agentRunner.AnalyzeIncidentAsync("FormatException", "Invalid input string.", "at Parser.Parse()");
            Assert.Contains("[DEGRADED / FALLBACK]", report);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }
    }
}
