using Tazkarti.Api.Contracts.Bookings;

namespace Tazkarti.Api.Services;

public interface IBookingService
{
    Task<IReadOnlyList<BookingResponse>> GetClientBookingsAsync(string userId, int offset, int limit, CancellationToken cancellationToken);
    Task<BookingResponse?> GetClientBookingAsync(int bookingId, string userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<SeatResponse>?> GetActiveEventSeatsAsync(int eventId, CancellationToken cancellationToken);
    Task<BookingOperationResult> CreateBookingAsync(string userId, CreateBookingRequest request, CancellationToken cancellationToken);
    Task<BookingOperationResult> CancelBookingAsync(int bookingId, string userId, CancellationToken cancellationToken);
}