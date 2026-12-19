namespace TargetApi.Services;

public interface IReportService
{
    DateTime ParseReport(string? dateStr);
}

public class ReportService : IReportService
{
    public DateTime ParseReport(string? dateStr)
    {
        // Intentional FormatException when parsing invalid date string
        return DateTime.Parse(dateStr ?? "invalid");
    }
}
