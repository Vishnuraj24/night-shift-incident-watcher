using System.Collections.Concurrent;
using WatcherApi.Models;

namespace WatcherApi.Services;

public interface IIncidentsService
{
    void AddIncident(IncidentRecord incident);
    IEnumerable<IncidentRecord> GetIncidents();
}

public class IncidentsService : IIncidentsService
{
    private readonly ConcurrentBag<IncidentRecord> _incidents = new();

    public void AddIncident(IncidentRecord incident)
    {
        _incidents.Add(incident);
    }

    public IEnumerable<IncidentRecord> GetIncidents()
    {
        return _incidents.OrderByDescending(i => i.Timestamp);
    }
}
