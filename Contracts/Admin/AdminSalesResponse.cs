using Tazkarti.Api.Models;

namespace Tazkarti.Api.Contracts.Admin;

/// <summary>Sales and revenue report for the Admin portal.</summary>
public sealed record AdminSalesResponse(
    decimal NetRevenue,
    decimal RefundedAmount,
    int TicketsSold,
    int ConfirmedBookings,
    int CancelledBookings,
    decimal AverageBookingValue,
    IReadOnlyList<PaymentMethodSales> ByPaymentMethod,
    IReadOnlyList<EventSales> ByEvent);

/// <summary>Paid (not refunded) payments grouped by method.</summary>
public sealed record PaymentMethodSales(PaymentMethod Method, int Payments, decimal Amount);

/// <summary>Ticket sales, revenue and refunds for one event.</summary>
public sealed record EventSales(
    int EventId,
    string Title,
    DateTimeOffset EventDate,
    bool IsActive,
    int SeatCount,
    int TicketsSold,
    decimal Revenue,
    decimal Refunded,
    double OccupancyPercent);
