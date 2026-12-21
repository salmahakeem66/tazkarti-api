using System.ComponentModel.DataAnnotations;

namespace Tazkarti.Api.Contracts.Admin;

/// <summary>Event details and the number of seats to create in each row.</summary>
public sealed record CreateEventRequest : IValidatableObject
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

    [Range(1, 26)]
    public required int RowCount { get; init; }

    [Range(1, 100)]
    public required int SeatsPerRow { get; init; }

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
