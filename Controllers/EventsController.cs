using Microsoft.AspNetCore.Mvc;
using Tazkarti.Api.Models;
using Tazkarti.Api.Services;

namespace Tazkarti.Api.Controllers;

[ApiController]
[Route("api/events")]
public class EventsController : ControllerBase
{
    private readonly EventService _eventService;

    public EventsController(EventService eventService)
    {
        _eventService = eventService;
    }

    [HttpGet("{eventId:int}")]
    public async Task<ActionResult<Event>> GetById(int eventId, CancellationToken cancellationToken)
    {
        var eventItem = await _eventService.GetActiveEventByIdAsync(eventId, cancellationToken);
        return eventItem is null ? NotFound() : Ok(eventItem);
    }

    [HttpGet]
    public async Task<ActionResult<List<Event>>> Get(
        [FromQuery] string? search,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] int offset = 0,
        [FromQuery] int limit = 10)
    {
        if (from.HasValue && to.HasValue && from.Value > to.Value)
        {
            return BadRequest("The start date must be on or before the end date.");
        }

        if (offset < 0 || limit < 1 || limit > 100)
        {
            return BadRequest("Offset must be zero or greater, and limit must be between 1 and 100.");
        }

        return await _eventService.GetActiveEventsAsync(search, from, to, offset, limit);
    }
}