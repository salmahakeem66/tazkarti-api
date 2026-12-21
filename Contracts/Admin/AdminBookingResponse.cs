using Tazkarti.Api.Contracts.Bookings;

namespace Tazkarti.Api.Contracts.Admin;

/// <summary>Booking details augmented with the client identity for Admin review.</summary>
public sealed record AdminBookingResponse(
    BookingResponse Booking,
    string ClientEmail,
    string ClientName);