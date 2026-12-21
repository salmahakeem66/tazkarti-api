namespace Tazkarti.Api.Contracts.Bookings;

/// <summary>Seat label and current availability for an active event.</summary>
public sealed record SeatResponse(int Id, string RowLabel, int SeatNumber, bool IsBooked);