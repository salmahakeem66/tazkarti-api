using Microsoft.EntityFrameworkCore;
using Tazkarti.Api.Contracts.Admin;
using Tazkarti.Api.Contracts.Bookings;
using Tazkarti.Api.Data;
using Tazkarti.Api.Models;

namespace Tazkarti.Api.Services;

public sealed class AdminService : IAdminService
{
    private readonly TazkartiDbContext _db;

    public AdminService(TazkartiDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<AdminEventResponse>> GetEventsAsync(
        int offset,
        int limit,
        CancellationToken cancellationToken)
    {
        var rows = await _db.Events
            .AsNoTracking()
            .OrderBy(item => item.EventDate)
            .ThenBy(item => item.Id)
            .Skip(offset)
            .Take(limit)
            .Select(item => new
            {
                Event = item,
                SeatCount = _db.Seats.Count(seat => seat.EventId == item.Id),
                BookedSeatCount = _db.Seats.Count(seat => seat.EventId == item.Id && seat.IsBooked)
            })
            .ToListAsync(cancellationToken);

        return rows.Select(row => MapEvent(row.Event, row.SeatCount, row.BookedSeatCount)).ToArray();
    }

    public async Task<AdminEventResponse?> GetEventAsync(int eventId, CancellationToken cancellationToken)
    {
        var item = await _db.Events.AsNoTracking()
            .SingleOrDefaultAsync(eventItem => eventItem.Id == eventId, cancellationToken);
        if (item is null)
        {
            return null;
        }

        var seatCount = await _db.Seats.CountAsync(seat => seat.EventId == eventId, cancellationToken);
        var bookedSeatCount = await _db.Seats.CountAsync(
            seat => seat.EventId == eventId && seat.IsBooked,
            cancellationToken);

        return MapEvent(item, seatCount, bookedSeatCount);
    }

    public async Task<AdminEventResponse> CreateEventAsync(
        CreateEventRequest request,
        CancellationToken cancellationToken)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var item = new Event
        {
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Location = request.Location.Trim(),
            EventDate = request.EventDate.UtcDateTime,
            TicketPrice = request.TicketPrice,
            IsActive = true
        };

        _db.Events.Add(item);
        await _db.SaveChangesAsync(cancellationToken);

        var seats = Enumerable.Range(0, request.RowCount)
            .Select(index => ((char)('A' + index)).ToString())
            .SelectMany(row => Enumerable.Range(1, request.SeatsPerRow).Select(number =>
                new Seat
                {
                    EventId = item.Id,
                    RowLabel = row,
                    SeatNumber = number,
                    IsBooked = false
                }));

        _db.Seats.AddRange(seats);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return MapEvent(item, request.RowCount * request.SeatsPerRow, 0);
    }

    public async Task<AdminEventResponse?> UpdateEventAsync(
        int eventId,
        UpdateEventRequest request,
        CancellationToken cancellationToken)
    {
        var item = await _db.Events.SingleOrDefaultAsync(eventItem => eventItem.Id == eventId, cancellationToken);
        if (item is null)
        {
            return null;
        }

        item.Title = request.Title.Trim();
        item.Description = request.Description.Trim();
        item.Location = request.Location.Trim();
        item.EventDate = request.EventDate.UtcDateTime;
        item.TicketPrice = request.TicketPrice;
        await _db.SaveChangesAsync(cancellationToken);

        var seatCount = await _db.Seats.CountAsync(seat => seat.EventId == eventId, cancellationToken);
        var bookedSeatCount = await _db.Seats.CountAsync(
            seat => seat.EventId == eventId && seat.IsBooked,
            cancellationToken);

        return MapEvent(item, seatCount, bookedSeatCount);
    }

    public async Task<AdminEventResponse?> DeactivateEventAsync(
        int eventId,
        CancellationToken cancellationToken)
    {
        var item = await _db.Events.SingleOrDefaultAsync(eventItem => eventItem.Id == eventId, cancellationToken);
        if (item is null)
        {
            return null;
        }

        item.IsActive = false;
        await _db.SaveChangesAsync(cancellationToken);

        var seatCount = await _db.Seats.CountAsync(seat => seat.EventId == eventId, cancellationToken);
        var bookedSeatCount = await _db.Seats.CountAsync(
            seat => seat.EventId == eventId && seat.IsBooked,
            cancellationToken);

        return MapEvent(item, seatCount, bookedSeatCount);
    }

    public async Task<IReadOnlyList<AdminBookingResponse>> GetBookingsAsync(
        int offset,
        int limit,
        CancellationToken cancellationToken)
    {
        var bookings = await BookingQuery()
            .OrderByDescending(booking => booking.CreatedAt)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return bookings.Select(MapAdminBooking).ToArray();
    }

    public async Task<AdminSummaryResponse> GetSummaryAsync(CancellationToken cancellationToken)
    {
        var totalEvents = await _db.Events.CountAsync(cancellationToken);
        var activeEvents = await _db.Events.CountAsync(item => item.IsActive, cancellationToken);
        var totalBookings = await _db.Bookings.CountAsync(cancellationToken);
        var confirmedBookings = await _db.Bookings.CountAsync(
            booking => booking.Status == BookingStatus.Confirmed,
            cancellationToken);
        var cancelledBookings = await _db.Bookings.CountAsync(
            booking => booking.Status == BookingStatus.Cancelled,
            cancellationToken);
        var revenue = await _db.BookingSeats
            .Where(item => item.Booking!.Status == BookingStatus.Confirmed)
            .SumAsync(item => (decimal?)item.Booking!.UnitPrice, cancellationToken) ?? 0m;

        return new AdminSummaryResponse(
            totalEvents,
            activeEvents,
            totalBookings,
            confirmedBookings,
            cancelledBookings,
            revenue);
    }

    public async Task<AdminSalesResponse> GetSalesAsync(CancellationToken cancellationToken)
    {
        var confirmedByEvent = await _db.BookingSeats
            .AsNoTracking()
            .Where(item => item.Booking!.Status == BookingStatus.Confirmed)
            .Select(item => new { item.Booking!.EventId, item.Booking.UnitPrice })
            .GroupBy(item => item.EventId)
            .Select(group => new
            {
                EventId = group.Key,
                Tickets = group.Count(),
                Revenue = group.Sum(item => item.UnitPrice)
            })
            .ToDictionaryAsync(row => row.EventId, cancellationToken);

        var refundsByEvent = await _db.Payments
            .AsNoTracking()
            .Where(payment => payment.Status == PaymentStatus.Refunded)
            .Select(payment => new { payment.Booking!.EventId, payment.Amount })
            .GroupBy(item => item.EventId)
            .Select(group => new { EventId = group.Key, Amount = group.Sum(item => item.Amount) })
            .ToDictionaryAsync(row => row.EventId, row => row.Amount, cancellationToken);

        var byMethod = await _db.Payments
            .AsNoTracking()
            .Where(payment => payment.Status == PaymentStatus.Paid)
            .GroupBy(payment => payment.Method)
            .Select(group => new PaymentMethodSales(group.Key, group.Count(), group.Sum(payment => payment.Amount)))
            .ToListAsync(cancellationToken);

        var events = await _db.Events
            .AsNoTracking()
            .Select(item => new
            {
                item.Id,
                item.Title,
                item.EventDate,
                item.IsActive,
                SeatCount = _db.Seats.Count(seat => seat.EventId == item.Id)
            })
            .ToListAsync(cancellationToken);

        var byEvent = events
            .Select(item =>
            {
                confirmedByEvent.TryGetValue(item.Id, out var sold);
                var tickets = sold?.Tickets ?? 0;
                return new EventSales(
                    item.Id,
                    item.Title,
                    BookingMapper.ToUtcOffset(item.EventDate),
                    item.IsActive,
                    item.SeatCount,
                    tickets,
                    sold?.Revenue ?? 0m,
                    refundsByEvent.GetValueOrDefault(item.Id),
                    item.SeatCount == 0 ? 0 : Math.Round(tickets * 100.0 / item.SeatCount, 1));
            })
            .OrderByDescending(item => item.Revenue)
            .ThenBy(item => item.EventDate)
            .ToArray();

        var confirmedBookings = await _db.Bookings.CountAsync(
            booking => booking.Status == BookingStatus.Confirmed,
            cancellationToken);
        var cancelledBookings = await _db.Bookings.CountAsync(
            booking => booking.Status == BookingStatus.Cancelled,
            cancellationToken);
        var netRevenue = byEvent.Sum(item => item.Revenue);

        return new AdminSalesResponse(
            netRevenue,
            byEvent.Sum(item => item.Refunded),
            byEvent.Sum(item => item.TicketsSold),
            confirmedBookings,
            cancelledBookings,
            confirmedBookings == 0 ? 0m : Math.Round(netRevenue / confirmedBookings, 2),
            byMethod.OrderByDescending(item => item.Amount).ToArray(),
            byEvent);
    }

    private IQueryable<Booking> BookingQuery() => _db.Bookings
        .AsNoTracking()
        .Include(booking => booking.User)
        .Include(booking => booking.Event)
        .Include(booking => booking.Payment)
        .Include(booking => booking.Seats)
            .ThenInclude(bookingSeat => bookingSeat.Seat);

    private static AdminEventResponse MapEvent(Event item, int seatCount, int bookedSeatCount) => new(
        item.Id,
        item.Title,
        item.Description,
        item.Location,
        new DateTimeOffset(DateTime.SpecifyKind(item.EventDate, DateTimeKind.Utc)),
        item.TicketPrice,
        item.IsActive,
        seatCount,
        bookedSeatCount);

    private static AdminBookingResponse MapAdminBooking(Booking booking)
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
        var bookingResponse = new BookingResponse(
            booking.Id,
            booking.EventId,
            booking.Event?.Title ?? string.Empty,
            booking.Event?.Location ?? string.Empty,
            BookingMapper.ToUtcOffset(booking.Event?.EventDate ?? default),
            booking.UnitPrice,
            booking.UnitPrice * seats.Length,
            booking.CreatedAt,
            booking.Status,
            seats,
            BookingMapper.MapPayment(booking.Payment));

        return new AdminBookingResponse(
            bookingResponse,
            booking.User?.Email ?? string.Empty,
            booking.User?.DisplayName ?? string.Empty);
    }
}