namespace Tazkarti.Api.Contracts.Admin;

/// <summary>Event management data with current seat counts.</summary>
public sealed record AdminEventResponse(
    int Id,
    string Title,
    string Description,
    string Location,
    DateTimeOffset EventDate,
    decimal TicketPrice,
    bool IsActive,
    int SeatCount,
    int BookedSeatCount);