using System.Security.Cryptography;
using System.Text;
using WatcherApi.Models;

namespace WatcherApi.Services;

public class LogWatcherBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<LogWatcherBackgroundService> _logger;
    private readonly string _logFilePath;
    private readonly string _runsDirPath;
    private readonly HashSet<string> _processedFingerprints = new(StringComparer.OrdinalIgnoreCase);

    public LogWatcherBackgroundService(IServiceProvider serviceProvider, IConfiguration configuration, ILogger<LogWatcherBackgroundService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;

        var repoRoot = configuration["RepoRoot"] ?? AppContext.BaseDirectory;
        // If running in bin/Debug/net8.0, navigate up to repo root if needed, or use relative fallback
        var logDir = Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "logs");
        if (!Directory.Exists(logDir))
        {
            logDir = Path.Combine(Directory.GetCurrentDirectory(), "logs");
        }
        Directory.CreateDirectory(logDir);
        _logFilePath = Path.Combine(logDir, "app.log");

        var runsDir = Path.Combine(Directory.GetCurrentDirectory(), "..", "runs");
        if (!Directory.Exists(runsDir))
        {
            runsDir = Path.Combine(Directory.GetCurrentDirectory(), "runs");
        }
        Directory.CreateDirectory(runsDir);
        _runsDirPath = runsDir;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("LogWatcherBackgroundService started, monitoring log file: {Path}", _logFilePath);

        // Preload existing incident reports to populate deduplication set
        LoadExistingFingerprints();

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var checkpointService = scope.ServiceProvider.GetRequiredService<ICheckpointService>();
                var incidentsService = scope.ServiceProvider.GetRequiredService<IIncidentsService>();
                var checkRunner = scope.ServiceProvider.GetRequiredService<ICheckRunner>();
                var agentRunner = scope.ServiceProvider.GetRequiredService<IAgentRunner>();

                var checkpoint = await checkpointService.LoadCheckpointAsync();
                long lastPosition = checkpoint.LastProcessedLogOffset;

                if (File.Exists(_logFilePath))
                {
                    using var fs = new FileStream(_logFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    if (fs.Length > lastPosition)
                    {
                        fs.Seek(lastPosition, SeekOrigin.Begin);
                        using var reader = new StreamReader(fs);
                        string? line;
                        while ((line = await reader.ReadLineAsync(stoppingToken)) != null)
                        {
                            if (line.Contains("Exception:") || line.StartsWith("["))
                            {
                                var exceptionType = ExtractExceptionType(line);
                                var message = line;
                                var stackTrace = await reader.ReadLineAsync(stoppingToken) ?? string.Empty;

                                var incident = new IncidentRecord
                                {
                                    Message = message,
                                    ExceptionType = exceptionType,
                                    StackTrace = stackTrace
                                };

                                incidentsService.AddIncident(incident);

                                // Compute fingerprint hash for deduplication
                                var fingerprint = ComputeFingerprint(exceptionType, message);
                                
                                if (exceptionType.Contains("FormatException") && !_processedFingerprints.Contains(fingerprint))
                                {
                                    _processedFingerprints.Add(fingerprint);
                                    
                                    // Invoke Omega Agent runner for FormatException analysis
                                    var analysisReport = await agentRunner.AnalyzeIncidentAsync(exceptionType, message, stackTrace, stoppingToken);
                                    
                                    // Write review-ready report under runs/ atomically
                                    var reportPath = Path.Combine(_runsDirPath, $"incident-report-{fingerprint}.md");
                                    var tempReportPath = reportPath + ".tmp";
                                    await File.WriteAllTextAsync(tempReportPath, analysisReport, stoppingToken);
                                    if (File.Exists(reportPath)) File.Delete(reportPath);
                                    File.Move(tempReportPath, reportPath);
                                    
                                    _logger.LogInformation("Generated Omega incident report for FormatException: {Path}", reportPath);
                                }

                                // Run Tirion / SonarQube quality gate check
                                var checkStatus = await checkRunner.RunChecksAsync(incident.Message);
                                incident.CheckStatus = checkStatus;

                                checkpoint.TotalIncidentsProcessed++;
                                checkpoint.LastIncidentMessage = incident.Message;
                                checkpoint.Status = checkStatus == "Verified" ? "Healthy" : "PendingCiGate";
                            }
                        }

                        lastPosition = fs.Position;
                        checkpoint.LastProcessedLogOffset = lastPosition;
                        await checkpointService.SaveCheckpointAsync(checkpoint);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing logs in background service.");
            }

            await Task.Delay(2000, stoppingToken);
        }
    }

    private void LoadExistingFingerprints()
    {
        try
        {
            if (Directory.Exists(_runsDirPath))
            {
                foreach (var file in Directory.GetFiles(_runsDirPath, "incident-report-*.md"))
                {
                    var fileName = Path.GetFileNameWithoutExtension(file);
                    if (fileName.StartsWith("incident-report-"))
                    {
                        var fp = fileName["incident-report-".Length..];
                        _processedFingerprints.Add(fp);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load existing incident report fingerprints.");
        }
    }

    private static string ExtractExceptionType(string line)
    {
        if (line.Contains(':'))
        {
            var parts = line.Split(':');
            foreach (var part in parts)
            {
                if (part.Contains("Exception"))
                {
                    return part.Trim();
                }
            }
            return parts[0].Trim();
        }
        return "UnknownException";
    }

    private static string ComputeFingerprint(string exceptionType, string message)
    {
        // Normalize message by removing timestamps and specific dynamic values
        var normalized = new StringBuilder(exceptionType);
        foreach (var ch in message)
        {
            if (!char.IsDigit(ch))
            {
                normalized.Append(ch);
            }
        }

        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(normalized.ToString()));
        return Convert.ToHexString(bytes)[..12].ToLowerInvariant();
    }
}
