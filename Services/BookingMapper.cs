using Tazkarti.Api.Contracts.Bookings;
using Tazkarti.Api.Models;

namespace Tazkarti.Api.Services;

internal static class BookingMapper
{
    public static DateTimeOffset ToUtcOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    public static PaymentResponse? MapPayment(Payment? payment) => payment is null
        ? null
        : new PaymentResponse(
            payment.Amount,
            payment.Method,
            payment.Status,
            payment.CardLast4,
            payment.TransactionReference,
            payment.PaidAt,
            payment.RefundedAt);
}
