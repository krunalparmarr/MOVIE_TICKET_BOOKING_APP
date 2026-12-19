using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ShowService.Contracts;
using ShowService.Data;
using ShowService.Domain;
using ShowService.Entities;
using ShowService.Exceptions;
using ShowService.Services;

namespace ShowService.Controllers;

[ApiController]
[Route("api/shows")]
public sealed class ShowsController : ControllerBase
{
    private readonly ShowDbContext _db;
    private readonly SeatHoldService _seatHolds;
    private readonly ShowOptions _options;

    public ShowsController(ShowDbContext db, SeatHoldService seatHolds, IOptions<ShowOptions> options)
    {
        _db = db;
        _seatHolds = seatHolds;
        _options = options.Value;
    }

    [HttpGet]
    public async Task<IReadOnlyList<ShowSummaryDto>> GetShows(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var cutoff = now.AddMinutes(_options.BookingCutoffMinutes);

        var rows = await _db.Shows.AsNoTracking()
            .Where(s => s.StartTime > now)
            .OrderBy(s => s.StartTime)
            .Select(s => new
            {
                s.Id,
                s.MovieId,
                MovieTitle = s.Movie.Title,
                s.Movie.Description,
                s.Movie.DurationMinutes,
                s.TheaterName,
                s.StartTime,
                TotalSeats = s.Seats.Count,

                AvailableSeats = s.Seats.Count(x => x.Status == SeatStatus.Available
                    || (x.Status == SeatStatus.Held && x.HoldExpiresAt != null && x.HoldExpiresAt <= now)),
                FromPrice = s.Seats.Any() ? s.Seats.Min(x => x.Price) : 0m
            })
            .ToListAsync(ct);

        return rows.Select(s => new ShowSummaryDto(
            s.Id,
            s.MovieId,
            s.MovieTitle,
            s.Description,
            s.DurationMinutes,
            s.TheaterName,
            s.StartTime,
            s.StartTime.AddMinutes(-_options.BookingCutoffMinutes),
            s.TotalSeats,
            s.AvailableSeats,
            s.FromPrice,
            s.StartTime > cutoff)).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ShowDetailDto> GetShow(int id, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var cutoff = now.AddMinutes(_options.BookingCutoffMinutes);

        var show = await _db.Shows.AsNoTracking()
            .Include(s => s.Movie)
            .Include(s => s.Seats)
            .FirstOrDefaultAsync(s => s.Id == id, ct)
            ?? throw AppException.NotFound($"Show {id} was not found.");

        var seats = show.Seats
            .OrderBy(s => s.SeatNumber, StringComparer.Ordinal)
            .Select(s => new SeatDto(s.Id, s.SeatNumber, s.Category.ToString(), s.Price, EffectiveStatus(s, now)))
            .ToList();

        return new ShowDetailDto(
            show.Id,
            show.MovieId,
            show.Movie.Title,
            show.Movie.Description,
            show.Movie.DurationMinutes,
            show.TheaterName,
            show.StartTime,
            show.StartTime.AddMinutes(-_options.BookingCutoffMinutes),
            show.StartTime > cutoff,
            seats);
    }

    [HttpPost("{showId:int}/seats/hold")]
    public async Task<ActionResult<HoldSeatsResponse>> HoldSeats(int showId, [FromBody] HoldSeatsRequest request, CancellationToken ct)
    {
        var response = await _seatHolds.HoldAsync(showId, request, ct);
        return Ok(response);
    }

    [HttpPost("{showId:int}/seats/release")]
    public async Task<ActionResult<ReleaseSeatsResponse>> ReleaseSeats(int showId, [FromBody] ReleaseSeatsRequest request, CancellationToken ct)
    {
        var response = await _seatHolds.ReleaseAsync(showId, request, ct);
        return Ok(response);
    }

    [HttpPost("{showId:int}/seats/confirm")]
    public async Task<ActionResult<ConfirmSeatsResponse>> ConfirmSeats(int showId, [FromBody] ConfirmSeatsRequest request, CancellationToken ct)
    {
        var response = await _seatHolds.ConfirmAsync(showId, request, ct);
        return Ok(response);
    }

    private static string EffectiveStatus(ShowSeat seat, DateTime now) => seat.Status switch
    {
        SeatStatus.Booked => "Booked",
        SeatStatus.Held when seat.HoldExpiresAt is not null && seat.HoldExpiresAt > now => "Held",
        _ => "Available"
    };
}
