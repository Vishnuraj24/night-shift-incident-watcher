namespace WatcherApi.Services;

public interface ICheckRunner
{
    Task<string> RunChecksAsync(string incidentMessage);
}

public class CheckRunner : ICheckRunner
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<CheckRunner> _logger;

    public CheckRunner(IConfiguration configuration, ILogger<CheckRunner> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<string> RunChecksAsync(string incidentMessage)
    {
        var sonarqubeStatus = _configuration["SonarQube:Status"] ?? "Verified";
        _logger.LogInformation("Evaluating Tirion and SonarQube Cloud quality gate status: {Status}", sonarqubeStatus);

        // Simulate lightweight quality gate evaluation without secrets
        await Task.CompletedTask;

        return sonarqubeStatus.Equals("Verified", StringComparison.OrdinalIgnoreCase) ? "Verified" : "PendingCiGate";
    }
}
