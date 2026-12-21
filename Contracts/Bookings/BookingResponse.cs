using Tazkarti.Api.Models;

namespace Tazkarti.Api.Contracts.Bookings;

/// <summary>Booking details, the seats reserved by the client and the payment receipt.</summary>
public sealed record BookingResponse(
    int Id,
    int EventId,
    string EventTitle,
    string EventLocation,
    DateTimeOffset EventDate,
    decimal TicketPrice,
    decimal TotalPrice,
    DateTimeOffset CreatedAt,
    BookingStatus Status,
    IReadOnlyList<SeatResponse> Seats,
    PaymentResponse? Payment);
