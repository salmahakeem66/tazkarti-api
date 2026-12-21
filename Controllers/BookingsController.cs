using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tazkarti.Api.Contracts.Bookings;
using Tazkarti.Api.Models;
using Tazkarti.Api.Services;

namespace Tazkarti.Api.Controllers;

/// <summary>Client booking history and reservation actions.</summary>
[ApiController]
[Authorize(Policy = RoleNames.Client)]
[Route("api/bookings")]
public sealed class BookingsController : ControllerBase
{
    private readonly IBookingService _bookingService;

    public BookingsController(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    /// <summary>Lists bookings belonging to the authenticated client, newest first, one page at a time.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<BookingResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<BookingResponse>>> GetMine(
        [FromQuery] int offset = 0,
        [FromQuery] int limit = 10,
        CancellationToken cancellationToken = default)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Unauthorized();
        }

        if (offset < 0 || limit is < 1 or > 100)
        {
            return BadRequest(new ProblemDetails { Detail = "Offset must be non-negative and limit must be 1–100." });
        }

        return Ok(await _bookingService.GetClientBookingsAsync(userId, offset, limit, cancellationToken));
    }

    /// <summary>Returns one booking when it belongs to the authenticated client.</summary>
    [HttpGet("{bookingId:int}")]
    [ProducesResponseType<BookingResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<BookingResponse>> GetById(int bookingId, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Unauthorized();
        }

        var booking = await _bookingService.GetClientBookingAsync(bookingId, userId, cancellationToken);
        return booking is null ? NotFound() : Ok(booking);
    }

    /// <summary>Pays for and reserves available seats for the authenticated client (demo payment).</summary>
    [HttpPost]
    [ProducesResponseType<BookingResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status402PaymentRequired)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(
        CreateBookingRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await _bookingService.CreateBookingAsync(userId, request, cancellationToken);
        if (result.Response is null)
        {
            return ToFailureResponse(result);
        }

        return CreatedAtAction(nameof(GetById), new { bookingId = result.Response.Id }, result.Response);
    }

    /// <summary>Cancels a confirmed booking belonging to the authenticated client and refunds its payment.</summary>
    [HttpDelete("{bookingId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Cancel(int bookingId, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await _bookingService.CancelBookingAsync(bookingId, userId, cancellationToken);
        return result.FailureKind == BookingFailureKind.None
            ? NoContent()
            : ToFailureResponse(result);
    }

    private IActionResult ToFailureResponse(BookingOperationResult result)
    {
        var problem = new ProblemDetails
        {
            Detail = result.Error,
            Instance = HttpContext.Request.Path
        };

        return result.FailureKind switch
        {
            BookingFailureKind.InvalidRequest => BadRequest(problem),
            BookingFailureKind.NotFound => NotFound(problem),
            BookingFailureKind.Conflict => Conflict(problem),
            BookingFailureKind.PaymentDeclined => StatusCode(StatusCodes.Status402PaymentRequired, problem),
            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }
}