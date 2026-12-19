using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ShowService.Domain;
using ShowService.Entities;

namespace ShowService.Data;

public static class DbInitializer
{

    public static async Task InitializeAsync(IServiceProvider services, ILogger logger)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ShowDbContext>();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<ShowOptions>>().Value;

        await db.Database.MigrateAsync();

        var now = DateTime.UtcNow;
        var hasFutureShows = await db.Shows
            .AnyAsync(s => s.StartTime > now.AddMinutes(options.BookingCutoffMinutes + 30));

        if (hasFutureShows)
        {
            return;
        }

        var movies = await db.Movies.AsNoTracking().OrderBy(m => m.Id).ToListAsync();
        if (movies.Count == 0)
        {
            return;
        }

        var tomorrow = now.Date.AddDays(1);
        var startTimes = new[] { tomorrow.AddHours(12).AddMinutes(30), tomorrow.AddHours(15).AddMinutes(30), tomorrow.AddDays(1).AddHours(13) };
        var added = 0;

        foreach (var movie in movies)
        {
            foreach (var startTime in startTimes)
            {
                var show = new Show
                {
                    MovieId = movie.Id,
                    TheaterName = "PVR Grand - Screen 1",
                    StartTime = startTime
                };

                var index = 0;
                foreach (var seatNumber in SeatLayout.AllSeatNumbers())
                {
                    index++;
                    var category = SeatLayout.CategoryFor(seatNumber);
                    show.Seats.Add(new ShowSeat
                    {
                        SeatNumber = seatNumber,
                        Category = category,
                        Price = SeatLayout.PriceFor(category),
                        Status = SeatStatus.Available
                    });
                }

                db.Shows.Add(show);
                added++;
            }
        }

        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {ShowCount} rolling shows for future dates because no bookable shows existed", added);
    }
}
