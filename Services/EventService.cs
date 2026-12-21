using Microsoft.EntityFrameworkCore;
using Tazkarti.Api.Data;
using Tazkarti.Api.Models;

namespace Tazkarti.Api.Services;

public class EventService
{
    private readonly TazkartiDbContext _db;

    public EventService(TazkartiDbContext db)
    {
        _db = db;
    }

    public Task<Event?> GetActiveEventByIdAsync(int eventId, CancellationToken cancellationToken) =>
        _db.Events
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == eventId && item.IsActive, cancellationToken);

   public Task<List<Event>> GetActiveEventsAsync(
    string? search, DateOnly? from, DateOnly? to, int offset, int limit){
    var query = _db.Events
        .AsNoTracking()
        .Where(eventItem => eventItem.IsActive && eventItem.EventDate >= DateTime.UtcNow);

    if (!string.IsNullOrWhiteSpace(search))
    {
        var term = search.Trim();
        query = query.Where(eventItem =>
            eventItem.Title.Contains(term) ||
            eventItem.Location.Contains(term));
    }
        if (from is DateOnly startDate)
        {
            var start = startDate.ToDateTime(TimeOnly.MinValue);
            query = query.Where(e => e.EventDate >= start);
        }

        if (to is DateOnly endDate)
        {
            var end = endDate.ToDateTime(TimeOnly.MinValue);
            query = query.Where(e => e.EventDate.Date <= end);
        }
  return query
    .OrderBy(e => e.EventDate)
    .ThenBy(e => e.Id)
    .Skip(offset)
    .Take(limit)
    .ToListAsync();
}
}