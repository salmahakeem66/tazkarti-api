using Microsoft.EntityFrameworkCore;
using Tazkarti.Api.Models;

namespace Tazkarti.Api.Data;

/// <summary>
/// Development-only sample events. Runs on every startup in Development and is idempotent:
/// events are matched by title, and a seat map is only added to an event that has none.
/// Event times are stored in UTC; the samples are written in Cairo time (UTC+2 in winter).
/// </summary>
public static class DevelopmentSeeder
{
    private sealed record SampleEvent(
        string Title,
        string Description,
        string Location,
        DateTime EventDateUtc,
        decimal TicketPrice,
        int Rows,
        int SeatsPerRow);

    // Earlier builds stored 19:00 as if it were already UTC, which showed as 21:00 in Cairo.
    private static readonly DateTime LegacyCairoMusicNightDate = new(2027, 1, 15, 19, 0, 0);

    private static readonly SampleEvent[] Samples =
    [
        new("Cairo Music Night",
            "A live music concert.",
            "Cairo",
            CairoWinterTimeToUtc(2027, 1, 15, 19, 0),
            200m, 5, 10),
        new("Salma's Christmas Gathering",
            "Cosy Christmas evening at Salma's: tree lights, hot chocolate, a gift swap and way too many cookies. Bring a small wrapped gift!",
            "Salma's place, New Cairo",
            CairoWinterTimeToUtc(2026, 12, 25, 18, 0),
            150m, 4, 8),
        new("Farah's Dish Party",
            "Potluck night hosted by Farah. Everyone brings one dish they're proud of; best dish wins bragging rights for a year.",
            "Farah's place, Heliopolis",
            CairoWinterTimeToUtc(2027, 1, 9, 20, 0),
            120m, 3, 8),
        new("Your Next Workout Session | Coach Ziad",
            "High-energy small-group training with Coach Ziad: strength circuits, core and a stretch cool-down. All fitness levels welcome; bring water and a towel.",
            "Coach Ziad's Studio, Maadi",
            CairoWinterTimeToUtc(2027, 1, 5, 7, 30),
            250m, 2, 6),
        new("Jana's Trip to Aswan",
            "A weekend escape to Aswan with Jana: Nile felucca ride, Philae Temple, the Nubian village and sunset at the river. Departs early from Cairo.",
            "Aswan (departs from Cairo)",
            CairoWinterTimeToUtc(2027, 2, 12, 6, 0),
            4500m, 10, 4),
    ];

    public static async Task SeedAsync(TazkartiDbContext db, CancellationToken cancellationToken = default)
    {
        foreach (var sample in Samples)
        {
            var eventItem = await db.Events
                .SingleOrDefaultAsync(item => item.Title == sample.Title, cancellationToken);

            if (eventItem is null)
            {
                eventItem = new Event
                {
                    Title = sample.Title,
                    Description = sample.Description,
                    Location = sample.Location,
                    EventDate = sample.EventDateUtc,
                    TicketPrice = sample.TicketPrice,
                    IsActive = true
                };
                db.Events.Add(eventItem);
                await db.SaveChangesAsync(cancellationToken);
            }
            else if (eventItem.EventDate == LegacyCairoMusicNightDate && sample.Title == "Cairo Music Night")
            {
                eventItem.EventDate = sample.EventDateUtc;
                await db.SaveChangesAsync(cancellationToken);
            }

            if (!await db.Seats.AnyAsync(seat => seat.EventId == eventItem.Id, cancellationToken))
            {
                var seats = Enumerable.Range(0, sample.Rows)
                    .Select(index => ((char)('A' + index)).ToString())
                    .SelectMany(row => Enumerable.Range(1, sample.SeatsPerRow).Select(number => new Seat
                    {
                        EventId = eventItem.Id,
                        RowLabel = row,
                        SeatNumber = number,
                        IsBooked = false
                    }));

                db.Seats.AddRange(seats);
                await db.SaveChangesAsync(cancellationToken);
            }
        }
    }

    private static DateTime CairoWinterTimeToUtc(int year, int month, int day, int hour, int minute) =>
        new DateTime(year, month, day, hour, minute, 0, DateTimeKind.Utc).AddHours(-2);
}
