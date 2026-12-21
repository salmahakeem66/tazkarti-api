namespace Tazkarti.Api.Contracts.Admin;

/// <summary>System-wide event, booking, and confirmed-sales summary.</summary>
public sealed record AdminSummaryResponse(
    int TotalEvents,
    int ActiveEvents,
    int TotalBookings,
    int ConfirmedBookings,
    int CancelledBookings,
    decimal ConfirmedRevenue);