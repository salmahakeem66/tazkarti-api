namespace Tazkarti.Api.Models;

public sealed class BookingSeat
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public int SeatId { get; set; }

    public Booking? Booking { get; set; }
    public Seat? Seat { get; set; }
}