using System.Text.Json;
using WatcherApi.Models;

namespace WatcherApi.Services;

public interface ICheckpointService
{
    Task<CheckpointState> LoadCheckpointAsync();
    Task SaveCheckpointAsync(CheckpointState state);
}

public class CheckpointService : ICheckpointService
{
    private readonly string _checkpointPath;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public CheckpointService()
    {
        var runsDir = Path.Combine(Directory.GetCurrentDirectory(), "..", "runs");
        Directory.CreateDirectory(runsDir);
        _checkpointPath = Path.Combine(runsDir, "checkpoint.json");
    }

    public async Task<CheckpointState> LoadCheckpointAsync()
    {
        await _lock.WaitAsync();
        try
        {
            if (!File.Exists(_checkpointPath))
            {
                return new CheckpointState();
            }

            var json = await File.ReadAllTextAsync(_checkpointPath);
            return JsonSerializer.Deserialize<CheckpointState>(json) ?? new CheckpointState();
        }
        catch
        {
            return new CheckpointState();
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task SaveCheckpointAsync(CheckpointState state)
    {
        await _lock.WaitAsync();
        try
        {
            state.LastUpdated = DateTime.UtcNow;
            var json = JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true });
            var tempPath = _checkpointPath + ".tmp";
            await File.WriteAllTextAsync(tempPath, json);
            if (File.Exists(_checkpointPath))
            {
                File.Delete(_checkpointPath);
            }
            File.Move(tempPath, _checkpointPath);
        }
        finally
        {
            _lock.Release();
        }
    }
}
