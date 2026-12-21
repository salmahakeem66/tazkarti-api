using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tazkarti.Api.Contracts.Admin;
using Tazkarti.Api.Models;
using Tazkarti.Api.Services;

namespace Tazkarti.Api.Controllers;

/// <summary>Admin-only event, booking, and sales management endpoints.</summary>
[ApiController]
[Authorize(Policy = RoleNames.Admin)]
[Route("api/admin")]
public sealed class AdminController : ControllerBase
{
    private readonly IAdminService _adminService;

    public AdminController(IAdminService adminService)
    {
        _adminService = adminService;
    }

    /// <summary>Lists all events, including inactive events.</summary>
    [HttpGet("events")]
    [ProducesResponseType<IReadOnlyList<AdminEventResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AdminEventResponse>>> GetEvents(
        [FromQuery] int offset = 0,
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        if (!IsValidPage(offset, limit))
        {
            return BadRequest(new ProblemDetails { Detail = "Offset must be non-negative and limit must be 1–100." });
        }

        return Ok(await _adminService.GetEventsAsync(offset, limit, cancellationToken));
    }

    /// <summary>Gets one event for editing.</summary>
    [HttpGet("events/{eventId:int}")]
    [ProducesResponseType<AdminEventResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AdminEventResponse>> GetEventById(int eventId, CancellationToken cancellationToken)
    {
        var item = await _adminService.GetEventAsync(eventId, cancellationToken);
        return item is null ? NotFound() : Ok(item);
    }

    /// <summary>Creates an event and its complete seat map.</summary>
    [HttpPost("events")]
    [ProducesResponseType<AdminEventResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateEvent(CreateEventRequest request, CancellationToken cancellationToken)
    {
        var item = await _adminService.CreateEventAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetEventById), new { eventId = item.Id }, item);
    }

    /// <summary>Updates event details without changing its seat inventory.</summary>
    [HttpPut("events/{eventId:int}")]
    [ProducesResponseType<AdminEventResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AdminEventResponse>> UpdateEvent(
        int eventId,
        UpdateEventRequest request,
        CancellationToken cancellationToken)
    {
        var item = await _adminService.UpdateEventAsync(eventId, request, cancellationToken);
        return item is null ? NotFound() : Ok(item);
    }

    /// <summary>Deactivates an event while retaining its booking history.</summary>
    [HttpPatch("events/{eventId:int}/deactivate")]
    [ProducesResponseType<AdminEventResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AdminEventResponse>> DeactivateEvent(
        int eventId,
        CancellationToken cancellationToken)
    {
        var item = await _adminService.DeactivateEventAsync(eventId, cancellationToken);
        return item is null ? NotFound() : Ok(item);
    }

    /// <summary>Lists bookings across all clients.</summary>
    [HttpGet("bookings")]
    [ProducesResponseType<IReadOnlyList<AdminBookingResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AdminBookingResponse>>> GetBookings(
        [FromQuery] int offset = 0,
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        if (!IsValidPage(offset, limit))
        {
            return BadRequest(new ProblemDetails { Detail = "Offset must be non-negative and limit must be 1–100." });
        }

        return Ok(await _adminService.GetBookingsAsync(offset, limit, cancellationToken));
    }

    /// <summary>Returns event, booking, and confirmed revenue totals.</summary>
    [HttpGet("summary")]
    [ProducesResponseType<AdminSummaryResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AdminSummaryResponse>> GetSummary(CancellationToken cancellationToken)
    {
        return Ok(await _adminService.GetSummaryAsync(cancellationToken));
    }

    /// <summary>Returns revenue, refunds and ticket sales per event and per payment method.</summary>
    [HttpGet("sales")]
    [ProducesResponseType<AdminSalesResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AdminSalesResponse>> GetSales(CancellationToken cancellationToken)
    {
        return Ok(await _adminService.GetSalesAsync(cancellationToken));
    }

    private static bool IsValidPage(int offset, int limit) => offset >= 0 && limit is >= 1 and <= 100;
}