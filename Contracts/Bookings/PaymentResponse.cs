using Tazkarti.Api.Models;

namespace Tazkarti.Api.Contracts.Bookings;

/// <summary>Receipt details for a booking's demo payment.</summary>
public sealed record PaymentResponse(
    decimal Amount,
    PaymentMethod Method,
    PaymentStatus Status,
    string? CardLast4,
    string TransactionReference,
    DateTimeOffset PaidAt,
    DateTimeOffset? RefundedAt);
