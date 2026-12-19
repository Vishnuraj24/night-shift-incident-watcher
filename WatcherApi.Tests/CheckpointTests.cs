using Xunit;
using WatcherApi.Models;
using WatcherApi.Services;

namespace WatcherApi.Tests;

public class CheckpointTests
{
    [Fact]
    public async Task CheckpointService_LoadAndSave_PersistsState()
    {
        var service = new CheckpointService();
        var state = new CheckpointState
        {
            LastProcessedLogOffset = 1234,
            Status = "Testing",
            TotalIncidentsProcessed = 5
        };

        await service.SaveCheckpointAsync(state);
        var loaded = await service.LoadCheckpointAsync();

        Assert.Equal(1234, loaded.LastProcessedLogOffset);
        Assert.Equal("Testing", loaded.Status);
        Assert.Equal(5, loaded.TotalIncidentsProcessed);
    }
}
