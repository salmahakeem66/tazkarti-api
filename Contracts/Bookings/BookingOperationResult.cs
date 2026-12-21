namespace Tazkarti.Api.Contracts.Bookings;

public enum BookingFailureKind
{
    None,
    InvalidRequest,
    NotFound,
    Conflict,
    PaymentDeclined
}

/// <summary>Service outcome mapped by the controller to an HTTP response.</summary>
public sealed record BookingOperationResult(
    BookingResponse? Response,
    BookingFailureKind FailureKind = BookingFailureKind.None,
    string? Error = null);