using System.Security.Cryptography;
using Tazkarti.Api.Contracts.Bookings;
using Tazkarti.Api.Models;

namespace Tazkarti.Api.Services;

/// <summary>
/// Simulated payment processor for the Tazkarti demo. It validates the details the way a real
/// gateway would (card checksum, expiry, CVV, wallet number) and approves or declines, but it
/// never charges money and never stores full card numbers or CVVs.
/// Demo decline triggers: card number 4000 0000 0000 0002, or wallet number 01000000000.
/// </summary>
public sealed class PaymentService : IPaymentService
{
    private const string DeclinedCardNumber = "4000000000000002";
    private const string DeclinedWalletNumber = "01000000000";

    public PaymentAuthorization Authorize(PaymentRequest request, decimal amount)
    {
        if (amount <= 0)
        {
            return PaymentAuthorization.Invalid("The payment amount must be greater than zero.");
        }

        return request.Method switch
        {
            PaymentMethod.Card => AuthorizeCard(request),
            PaymentMethod.MobileWallet => AuthorizeWallet(request),
            _ => PaymentAuthorization.Invalid("Choose a supported payment method.")
        };
    }

    private static PaymentAuthorization AuthorizeCard(PaymentRequest request)
    {
        var name = request.CardholderName?.Trim();
        if (string.IsNullOrWhiteSpace(name) || name.Length < 2)
        {
            return PaymentAuthorization.Invalid("Enter the cardholder name.");
        }

        var digits = new string((request.CardNumber ?? string.Empty).Where(char.IsDigit).ToArray());
        if (digits.Length is < 13 or > 19 || !PassesLuhnCheck(digits))
        {
            return PaymentAuthorization.Invalid("The card number is not valid.");
        }

        if (request.ExpiryMonth is not int month || request.ExpiryYear is not int year)
        {
            return PaymentAuthorization.Invalid("Enter the card expiry month and year.");
        }

        var now = DateTime.UtcNow;
        if (year < now.Year || (year == now.Year && month < now.Month))
        {
            return PaymentAuthorization.Invalid("The card has expired.");
        }

        var cvv = request.Cvv?.Trim() ?? string.Empty;
        if (cvv.Length is < 3 or > 4 || !cvv.All(char.IsDigit))
        {
            return PaymentAuthorization.Invalid("The CVV must be 3 or 4 digits.");
        }

        if (digits == DeclinedCardNumber)
        {
            return PaymentAuthorization.Declined("Your card was declined. Try another card or payment method.");
        }

        return PaymentAuthorization.Success(digits[^4..], NewReference());
    }

    private static PaymentAuthorization AuthorizeWallet(PaymentRequest request)
    {
        var digits = new string((request.WalletNumber ?? string.Empty).Where(char.IsDigit).ToArray());
        if (digits.Length != 11 || !digits.StartsWith("01", StringComparison.Ordinal))
        {
            return PaymentAuthorization.Invalid("Enter an 11-digit mobile wallet number starting with 01.");
        }

        if (digits == DeclinedWalletNumber)
        {
            return PaymentAuthorization.Declined("The wallet payment was declined. Try another payment method.");
        }

        return PaymentAuthorization.Success(null, NewReference());
    }

    private static bool PassesLuhnCheck(string digits)
    {
        var sum = 0;
        var doubleDigit = false;
        for (var index = digits.Length - 1; index >= 0; index--)
        {
            var value = digits[index] - '0';
            if (doubleDigit)
            {
                value *= 2;
                if (value > 9)
                {
                    value -= 9;
                }
            }

            sum += value;
            doubleDigit = !doubleDigit;
        }

        return sum % 10 == 0;
    }

    private static string NewReference() =>
        $"TZK-{DateTime.UtcNow:yyyyMMdd}-{Convert.ToHexString(RandomNumberGenerator.GetBytes(4))}";
}
