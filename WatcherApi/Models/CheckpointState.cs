namespace WatcherApi.Models;

public class CheckpointState
{
    public long LastProcessedLogOffset { get; set; }
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
    public string Status { get; set; } = "Idle";
    public int TotalIncidentsProcessed { get; set; }
    public string? LastIncidentMessage { get; set; }
}
