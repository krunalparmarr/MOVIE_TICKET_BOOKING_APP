using Microsoft.EntityFrameworkCore;
using ShowService.Domain;
using ShowService.Entities;

namespace ShowService.Data;

public static class SeedData
{
    private static readonly (int Id, int MovieId, string Theater, DateTime StartTime)[] ShowSeed =
    {
        (1, 1, "PVR Grand - Screen 1", new DateTime(2027, 2, 12, 12, 30, 0, DateTimeKind.Utc)),
        (2, 1, "PVR Grand - Screen 2", new DateTime(2027, 2, 12, 15, 30, 0, DateTimeKind.Utc)),
        (3, 2, "PVR Grand - Screen 1", new DateTime(2027, 2, 13, 9, 0, 0, DateTimeKind.Utc)),
        (4, 2, "PVR Grand - Screen 3", new DateTime(2027, 2, 13, 13, 0, 0, DateTimeKind.Utc)),
        (5, 3, "PVR Grand - Screen 1", new DateTime(2027, 2, 14, 11, 30, 0, DateTimeKind.Utc)),
        (6, 3, "PVR Grand - Screen 2", new DateTime(2027, 2, 14, 15, 0, 0, DateTimeKind.Utc))
    };

    public static void Seed(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Movie>().HasData(
            new Movie
            {
                Id = 1,
                Title = "Interstellar",
                Description = "A team of explorers travels through a wormhole in space in an attempt to ensure humanity's survival.",
                DurationMinutes = 169
            },
            new Movie
            {
                Id = 2,
                Title = "The Dark Knight",
                Description = "Batman raises the stakes in his war on crime when the Joker plunges Gotham into chaos.",
                DurationMinutes = 152
            },
            new Movie
            {
                Id = 3,
                Title = "Inception",
                Description = "A thief who steals corporate secrets through dream-sharing technology is given a chance at redemption.",
                DurationMinutes = 148
            });

        modelBuilder.Entity<Show>().HasData(
            ShowSeed.Select(s => new Show
            {
                Id = s.Id,
                MovieId = s.MovieId,
                TheaterName = s.Theater,
                StartTime = s.StartTime
            }));

        var seats = new List<ShowSeat>();
        foreach (var show in ShowSeed)
        {
            seats.AddRange(BuildSeats(show.Id));
        }

        modelBuilder.Entity<ShowSeat>().HasData(seats);
    }

    private static IEnumerable<ShowSeat> BuildSeats(int showId)
    {
        var index = 0;
        foreach (var seatNumber in SeatLayout.AllSeatNumbers())
        {
            index++;
            var category = SeatLayout.CategoryFor(seatNumber);
            yield return new ShowSeat
            {
                Id = showId * 1000 + index,
                ShowId = showId,
                SeatNumber = seatNumber,
                Category = category,
                Price = SeatLayout.PriceFor(category),
                Status = SeatStatus.Available
            };
        }
    }
}
