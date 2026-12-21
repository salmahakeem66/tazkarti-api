namespace Tazkarti.Api.Models;

public class Seat
{
    public int Id { get; set; }
    public int EventId { get; set; }
    public string RowLabel { get; set; } = string.Empty;
    public int SeatNumber { get; set; }
    public bool IsBooked { get; set; }
    public ICollection<BookingSeat> BookingSeats { get; set; } = new List<BookingSeat>();
}