using System.ComponentModel.DataAnnotations;

namespace Tazkarti.Api.Contracts.Bookings;

/// <summary>Event, seat identifiers and payment details for a new reservation.</summary>
public sealed record CreateBookingRequest
{
    [Range(1, int.MaxValue)]
    public required int EventId { get; init; }

    [Required, MinLength(1), MaxLength(20)]
    public required int[] SeatIds { get; init; }

    [Required]
    public required PaymentRequest Payment { get; init; }
}
