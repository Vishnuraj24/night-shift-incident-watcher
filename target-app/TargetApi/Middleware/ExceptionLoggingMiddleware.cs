using System.Net;
using System.Text.Json;

namespace TargetApi.Middleware;

public class ExceptionLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionLoggingMiddleware> _logger;
    private readonly string _logFilePath;

    public ExceptionLoggingMiddleware(RequestDelegate next, ILogger<ExceptionLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
        // ../../logs/app.log relative to TargetApi root
        var logDir = Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "logs");
        Directory.CreateDirectory(logDir);
        _logFilePath = Path.Combine(logDir, "app.log");
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await LogExceptionAsync(ex);
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task LogExceptionAsync(Exception ex)
    {
        var logEntry = $"[{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss.fff}] {ex.GetType().Name}: {ex.Message}{Environment.NewLine}{ex.StackTrace}{Environment.NewLine}{new string('-', 80)}{Environment.NewLine}";
        try
        {
            await File.AppendAllTextAsync(_logFilePath, logEntry);
        }
        catch (Exception fileEx)
        {
            _logger.LogError(fileEx, "Failed to write exception to log file.");
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception ex)
    {
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;

        var response = new
        {
            error = "Internal server error",
            message = ex.Message,
            type = ex.GetType().Name
        };

        return context.Response.WriteAsync(JsonSerializer.Serialize(response));
    }
}
