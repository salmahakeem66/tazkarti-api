using System.ComponentModel.DataAnnotations;

namespace Tazkarti.Api.Contracts.Admin;

/// <summary>Editable event information; seat inventory is not changed by an edit.</summary>
public sealed record UpdateEventRequest : IValidatableObject
{
    [Required, StringLength(200, MinimumLength = 2)]
    public required string Title { get; init; }

    [Required, StringLength(4000, MinimumLength = 1)]
    public required string Description { get; init; }

    [Required, StringLength(200, MinimumLength = 1)]
    public required string Location { get; init; }

    public required DateTimeOffset EventDate { get; init; }

    [Range(typeof(decimal), "0.01", "1000000")]
    public required decimal TicketPrice { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EventDate <= DateTimeOffset.UtcNow)
        {
            yield return new ValidationResult(
                "The event date and time must be in the future.",
                [nameof(EventDate)]);
        }
    }
}
