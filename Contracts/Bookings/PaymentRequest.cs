using System.ComponentModel.DataAnnotations;
using Tazkarti.Api.Models;

namespace Tazkarti.Api.Contracts.Bookings;

/// <summary>
/// Demo payment details sent with a booking. Card fields are required for <see cref="PaymentMethod.Card"/>
/// and the wallet number for <see cref="PaymentMethod.MobileWallet"/>; the service validates which applies.
/// Nothing here is charged or stored in full.
/// </summary>
public sealed record PaymentRequest
{
    [EnumDataType(typeof(PaymentMethod))]
    public required PaymentMethod Method { get; init; }

    [StringLength(100)]
    public string? CardholderName { get; init; }

    [StringLength(23)]
    public string? CardNumber { get; init; }

    [Range(1, 12)]
    public int? ExpiryMonth { get; init; }

    [Range(2000, 2100)]
    public int? ExpiryYear { get; init; }

    [StringLength(4)]
    public string? Cvv { get; init; }

    [StringLength(15)]
    public string? WalletNumber { get; init; }
}
