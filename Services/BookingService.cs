using Microsoft.EntityFrameworkCore;
using Tazkarti.Api.Contracts.Bookings;
using Tazkarti.Api.Data;
using Tazkarti.Api.Models;

namespace Tazkarti.Api.Services;

public sealed class BookingService : IBookingService
{
    private readonly TazkartiDbContext _db;
    private readonly IPaymentService _paymentService;

    public BookingService(TazkartiDbContext db, IPaymentService paymentService)
    {
        _db = db;
        _paymentService = paymentService;
    }

    public async Task<IReadOnlyList<BookingResponse>> GetClientBookingsAsync(
        string userId,
        int offset,
        int limit,
        CancellationToken cancellationToken)
    {
        var bookings = await BookingQuery()
            .Where(booking => booking.UserId == userId)
            .OrderByDescending(booking => booking.CreatedAt)
            .ThenByDescending(booking => booking.Id)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return bookings.Select(MapBooking).ToArray();
    }

    public async Task<BookingResponse?> GetClientBookingAsync(
        int bookingId,
        string userId,
        CancellationToken cancellationToken)
    {
        var booking = await BookingQuery()
            .SingleOrDefaultAsync(
                item => item.Id == bookingId && item.UserId == userId,
                cancellationToken);

        return booking is null ? null : MapBooking(booking);
    }

    public async Task<IReadOnlyList<SeatResponse>?> GetActiveEventSeatsAsync(
        int eventId,
        CancellationToken cancellationToken)
    {
        var isActive = await _db.Events
            .AnyAsync(item => item.Id == eventId && item.IsActive, cancellationToken);
        if (!isActive)
        {
            return null;
        }

        return await _db.Seats
            .AsNoTracking()
            .Where(seat => seat.EventId == eventId)
            .OrderBy(seat => seat.RowLabel)
            .ThenBy(seat => seat.SeatNumber)
            .Select(seat => new SeatResponse(
                seat.Id,
                seat.RowLabel,
                seat.SeatNumber,
                seat.IsBooked))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<BookingOperationResult> CreateBookingAsync(
        string userId,
        CreateBookingRequest request,
        CancellationToken cancellationToken)
    {
        var requestedIds = request.SeatIds.Distinct().ToArray();
        if (requestedIds.Length != request.SeatIds.Length || requestedIds.Any(id => id <= 0))
        {
            return new BookingOperationResult(
                null,
                BookingFailureKind.InvalidRequest,
                "Seat IDs must be positive and unique.");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var eventItem = await _db.Events
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == request.EventId && item.IsActive,
                cancellationToken);
        if (eventItem is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new BookingOperationResult(null, BookingFailureKind.NotFound, "Active event not found.");
        }

        if (eventItem.EventDate <= DateTime.UtcNow)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new BookingOperationResult(
                null,
                BookingFailureKind.Conflict,
                "This event has already taken place, so it can no longer be booked.");
        }

        var seats = await _db.Seats
            .AsNoTracking()
            .Where(seat => seat.EventId == request.EventId && requestedIds.Contains(seat.Id))
            .OrderBy(seat => seat.RowLabel)
            .ThenBy(seat => seat.SeatNumber)
            .ToListAsync(cancellationToken);
        if (seats.Count != requestedIds.Length)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new BookingOperationResult(
                null,
                BookingFailureKind.InvalidRequest,
                "One or more selected seats do not belong to this event.");
        }

        var amount = eventItem.TicketPrice * seats.Count;
        var authorization = _paymentService.Authorize(request.Payment, amount);
        if (!authorization.Approved)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new BookingOperationResult(
                null,
                authorization.IsInvalid ? BookingFailureKind.InvalidRequest : BookingFailureKind.PaymentDeclined,
                authorization.Error);
        }

        var changedSeats = await _db.Seats
            .Where(seat => seat.EventId == request.EventId
                && requestedIds.Contains(seat.Id)
                && !seat.IsBooked)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(seat => seat.IsBooked, true),
                cancellationToken);

        if (changedSeats != requestedIds.Length)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new BookingOperationResult(
                null,
                BookingFailureKind.Conflict,
                "At least one selected seat is already booked. Refresh the seat map and try again.");
        }

        var booking = new Booking
        {
            UserId = userId,
            EventId = request.EventId,
            UnitPrice = eventItem.TicketPrice,
            CreatedAt = DateTimeOffset.UtcNow,
            Status = BookingStatus.Confirmed,
            Seats = seats.Select(seat => new BookingSeat { SeatId = seat.Id }).ToList(),
            Payment = new Payment
            {
                Amount = amount,
                Method = request.Payment.Method,
                Status = PaymentStatus.Paid,
                CardLast4 = authorization.CardLast4,
                TransactionReference = authorization.TransactionReference!,
                PaidAt = DateTimeOffset.UtcNow
            }
        };

        _db.Bookings.Add(booking);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new BookingOperationResult(new BookingResponse(
            booking.Id,
            eventItem.Id,
            eventItem.Title,
            eventItem.Location,
            BookingMapper.ToUtcOffset(eventItem.EventDate),
            booking.UnitPrice,
            booking.UnitPrice * seats.Count,
            booking.CreatedAt,
            booking.Status,
            seats.Select(seat => new SeatResponse(
                seat.Id,
                seat.RowLabel,
                seat.SeatNumber,
                IsBooked: true)).ToArray(),
            BookingMapper.MapPayment(booking.Payment)));
    }

    public async Task<BookingOperationResult> CancelBookingAsync(
        int bookingId,
        string userId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var booking = await _db.Bookings
            .Include(item => item.Seats)
            .Include(item => item.Payment)
            .SingleOrDefaultAsync(
                item => item.Id == bookingId && item.UserId == userId,
                cancellationToken);

        if (booking is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new BookingOperationResult(null, BookingFailureKind.NotFound, "Booking not found.");
        }

        if (booking.Status != BookingStatus.Confirmed)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new BookingOperationResult(
                null,
                BookingFailureKind.Conflict,
                "Only confirmed bookings can be cancelled.");
        }

        var seatIds = booking.Seats.Select(item => item.SeatId).ToArray();
        var releasedSeats = await _db.Seats
            .Where(seat => seat.EventId == booking.EventId
                && seatIds.Contains(seat.Id)
                && seat.IsBooked)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(seat => seat.IsBooked, false),
                cancellationToken);

        if (releasedSeats != seatIds.Length)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new BookingOperationResult(
                null,
                BookingFailureKind.Conflict,
                "The booking seat state changed unexpectedly. No cancellation was applied.");
        }

        booking.Status = BookingStatus.Cancelled;
        if (booking.Payment is { Status: PaymentStatus.Paid } payment)
        {
            payment.Status = PaymentStatus.Refunded;
            payment.RefundedAt = DateTimeOffset.UtcNow;
        }

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new BookingOperationResult(null);
    }

    private IQueryable<Booking> BookingQuery() => _db.Bookings
        .AsNoTracking()
        .Include(booking => booking.Event)
        .Include(booking => booking.Payment)
        .Include(booking => booking.Seats)
            .ThenInclude(bookingSeat => bookingSeat.Seat);

    private static BookingResponse MapBooking(Booking booking)
    {
        var seats = booking.Seats
            .Where(item => item.Seat is not null)
            .Select(item => new SeatResponse(
                item.Seat!.Id,
                item.Seat.RowLabel,
                item.Seat.SeatNumber,
                item.Seat.IsBooked))
            .OrderBy(seat => seat.RowLabel)
            .ThenBy(seat => seat.SeatNumber)
            .ToArray();
        var price = booking.UnitPrice;

        return new BookingResponse(
            booking.Id,
            booking.EventId,
            booking.Event?.Title ?? string.Empty,
            booking.Event?.Location ?? string.Empty,
            BookingMapper.ToUtcOffset(booking.Event?.EventDate ?? default),
            price,
            price * seats.Length,
            booking.CreatedAt,
            booking.Status,
            seats,
            BookingMapper.MapPayment(booking.Payment));
    }
}