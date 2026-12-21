using Tazkarti.Api.Contracts.Bookings;

namespace Tazkarti.Api.Services;

public interface IPaymentService
{
    /// <summary>Validates and authorizes a demo payment. Never charges anything.</summary>
    PaymentAuthorization Authorize(PaymentRequest request, decimal amount);
}

/// <summary>
/// Result of a demo authorization. <see cref="IsInvalid"/> means the details were malformed (400);
/// otherwise a failed result means the demo processor declined the payment (402).
/// </summary>
public sealed record PaymentAuthorization(
    bool Approved,
    bool IsInvalid,
    string? Error,
    string? CardLast4,
    string? TransactionReference)
{
    public static PaymentAuthorization Invalid(string error) => new(false, true, error, null, null);
    public static PaymentAuthorization Declined(string error) => new(false, false, error, null, null);
    public static PaymentAuthorization Success(string? cardLast4, string reference) =>
        new(true, false, null, cardLast4, reference);
}
