using Microsoft.AspNetCore.Mvc;
using Tazkarti.Api.Contracts.Bookings;
using Tazkarti.Api.Services;

namespace Tazkarti.Api.Controllers;

/// <summary>Seat-map data for active events.</summary>
[ApiController]
[Route("api/events/{eventId:int}/seats")]
public sealed class SeatsController : ControllerBase
{
    private readonly IBookingService _bookingService;

    public SeatsController(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    /// <summary>Returns seat labels and booking availability for an active event.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<SeatResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<SeatResponse>>> GetForEvent(
        int eventId,
        CancellationToken cancellationToken)
    {
        var seats = await _bookingService.GetActiveEventSeatsAsync(eventId, cancellationToken);
        return seats is null
            ? NotFound(new ProblemDetails { Title = "Active event not found." })
            : Ok(seats);
    }
}