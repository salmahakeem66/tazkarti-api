namespace Tazkarti.Api.Models;

public sealed class Booking
{
    public int Id { get; set; }
    public required string UserId { get; set; }
    public int EventId { get; set; }
    public decimal UnitPrice { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public BookingStatus Status { get; set; } = BookingStatus.Confirmed;

    public AppUser? User { get; set; }
    public Event? Event { get; set; }
    public ICollection<BookingSeat> Seats { get; set; } = new List<BookingSeat>();
    public Payment? Payment { get; set; }
}