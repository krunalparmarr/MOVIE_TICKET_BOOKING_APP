using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ShowService.Contracts;
using ShowService.Data;
using ShowService.Domain;
using ShowService.Entities;
using ShowService.Exceptions;

namespace ShowService.Services;

public sealed class SeatHoldService
{
    private readonly ShowDbContext _db;
    private readonly ShowOptions _options;
    private readonly ILogger<SeatHoldService> _logger;

    public SeatHoldService(ShowDbContext db, IOptions<ShowOptions> options, ILogger<SeatHoldService> logger)
    {
        _db = db;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<HoldSeatsResponse> HoldAsync(int showId, HoldSeatsRequest request, CancellationToken ct)
    {
        if (request.HoldToken == Guid.Empty)
        {
            throw AppException.Validation("holdToken is required.");
        }

        var seatIds = NormalizeSeatIds(request.SeatIds);
        var now = DateTime.UtcNow;

        var show = await _db.Shows.AsNoTracking().FirstOrDefaultAsync(s => s.Id == showId, ct)
            ?? throw AppException.NotFound($"Show {showId} was not found.");

        var bookingClosesAt = show.StartTime.AddMinutes(-_options.BookingCutoffMinutes);
        if (now > bookingClosesAt)
        {
            throw AppException.Conflict("BookingClosed",
                $"Booking for this show is closed. Booking closes {_options.BookingCutoffMinutes} minutes before the show starts.");
        }

        var expiresAt = now.AddMinutes(_options.HoldMinutes);

        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var seats = await _db.ShowSeats.AsNoTracking()
            .Where(s => s.ShowId == showId && seatIds.Contains(s.Id))
            .ToListAsync(ct);

        if (seats.Count != seatIds.Count)
        {
            throw AppException.Validation("One or more seats do not belong to this show.");
        }

        foreach (var seatId in seatIds)
        {

            var affected = await _db.ShowSeats
                .Where(s => s.Id == seatId
                    && s.ShowId == showId
                    && (s.Status == SeatStatus.Available
                        || (s.Status == SeatStatus.Held && s.HoldExpiresAt != null && s.HoldExpiresAt <= now)
                        || (s.Status == SeatStatus.Held && s.HoldToken == request.HoldToken && s.HoldExpiresAt != null && s.HoldExpiresAt > now)))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(s => s.Status, SeatStatus.Held)
                    .SetProperty(s => s.HoldToken, request.HoldToken)
                    .SetProperty(s => s.HoldExpiresAt, expiresAt), ct);

            if (affected == 0)
            {
                await tx.RollbackAsync(ct);
                var seatNumber = seats.First(s => s.Id == seatId).SeatNumber;
                _logger.LogWarning("Hold {HoldToken} rejected: seat {SeatNumber} (id {SeatId}) on show {ShowId} is not available",
                    request.HoldToken, seatNumber, seatId, showId);
                throw AppException.Conflict("SeatsUnavailable", $"Seat {seatNumber} is no longer available.");
            }
        }

        await tx.CommitAsync(ct);

        var heldSeats = seatIds
            .Select(id => seats.First(s => s.Id == id))
            .OrderBy(s => s.SeatNumber, StringComparer.Ordinal)
            .Select(ToHeldSeat)
            .ToList();

        var total = heldSeats.Sum(s => s.Price);

        _logger.LogInformation("Held {SeatCount} seat(s) on show {ShowId} with token {HoldToken} until {ExpiresAt:o} (total {Total})",
            heldSeats.Count, showId, request.HoldToken, expiresAt, total);

        return new HoldSeatsResponse(request.HoldToken, showId, expiresAt, heldSeats, total);
    }

    public async Task<ReleaseSeatsResponse> ReleaseAsync(int showId, ReleaseSeatsRequest request, CancellationToken ct)
    {
        if (request.HoldToken == Guid.Empty)
        {
            throw AppException.Validation("holdToken is required.");
        }

        var query = _db.ShowSeats.Where(s => s.ShowId == showId
            && s.Status == SeatStatus.Held
            && s.HoldToken == request.HoldToken);

        if (request.SeatIds is { Count: > 0 })
        {
            var seatIds = request.SeatIds.Distinct().ToList();
            query = query.Where(s => seatIds.Contains(s.Id));
        }

        var released = await query.ExecuteUpdateAsync(setters => setters
            .SetProperty(s => s.Status, SeatStatus.Available)
            .SetProperty(s => s.HoldToken, (Guid?)null)
            .SetProperty(s => s.HoldExpiresAt, (DateTime?)null), ct);

        _logger.LogInformation("Released {ReleasedCount} held seat(s) on show {ShowId} for token {HoldToken}",
            released, showId, request.HoldToken);

        return new ReleaseSeatsResponse(released);
    }

    public async Task<ConfirmSeatsResponse> ConfirmAsync(int showId, ConfirmSeatsRequest request, CancellationToken ct)
    {
        if (request.HoldToken == Guid.Empty)
        {
            throw AppException.Validation("holdToken is required.");
        }

        var seatIds = NormalizeSeatIds(request.SeatIds);
        var now = DateTime.UtcNow;

        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var seats = await _db.ShowSeats.AsNoTracking()
            .Where(s => s.ShowId == showId && seatIds.Contains(s.Id))
            .ToListAsync(ct);

        if (seats.Count != seatIds.Count)
        {
            throw AppException.Validation("One or more seats do not belong to this show.");
        }

        if (seats.All(s => s.Status == SeatStatus.Booked && s.HoldToken == request.HoldToken))
        {
            await tx.CommitAsync(ct);
            return BuildConfirmResponse(showId, request.HoldToken, seatIds);
        }

        if (seats.Any(s => s.Status == SeatStatus.Booked && s.HoldToken != request.HoldToken))
        {
            throw AppException.Conflict("SeatsUnavailable", "One or more seats are already booked by another customer.");
        }

        var affected = await _db.ShowSeats
            .Where(s => s.ShowId == showId
                && seatIds.Contains(s.Id)
                && s.Status == SeatStatus.Held
                && s.HoldToken == request.HoldToken
                && s.HoldExpiresAt != null
                && s.HoldExpiresAt > now)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(s => s.Status, SeatStatus.Booked)
                .SetProperty(s => s.HoldExpiresAt, (DateTime?)null), ct);

        if (affected == seatIds.Count)
        {
            await tx.CommitAsync(ct);
            _logger.LogInformation("Confirmed {SeatCount} seat(s) on show {ShowId} for token {HoldToken}",
                seatIds.Count, showId, request.HoldToken);
            return BuildConfirmResponse(showId, request.HoldToken, seatIds);
        }

        await tx.RollbackAsync(ct);

        var current = await _db.ShowSeats.AsNoTracking()
            .Where(s => s.ShowId == showId && seatIds.Contains(s.Id))
            .ToListAsync(ct);

        if (current.Count == seatIds.Count && current.All(s => s.Status == SeatStatus.Booked && s.HoldToken == request.HoldToken))
        {
            return BuildConfirmResponse(showId, request.HoldToken, seatIds);
        }

        if (current.Any(s => s.Status == SeatStatus.Held && s.HoldToken == request.HoldToken && s.HoldExpiresAt != null && s.HoldExpiresAt <= now)
            || current.Any(s => s.Status == SeatStatus.Available))
        {
            _logger.LogWarning("Confirmation rejected for token {HoldToken} on show {ShowId}: hold expired or was released",
                request.HoldToken, showId);
            throw AppException.Conflict("HoldExpired", "The seat hold has expired or was released. Payment cannot be confirmed.");
        }

        _logger.LogWarning("Confirmation rejected for token {HoldToken} on show {ShowId}: seats are no longer held by this booking",
            request.HoldToken, showId);
        throw AppException.Conflict("SeatsUnavailable", "One or more seats are no longer available for confirmation.");
    }

    private static ConfirmSeatsResponse BuildConfirmResponse(int showId, Guid holdToken, IReadOnlyList<int> seatIds)
        => new(showId, holdToken, seatIds, "Booked");

    private static List<int> NormalizeSeatIds(IReadOnlyList<int>? seatIds)
    {
        if (seatIds is null || seatIds.Count == 0)
        {
            throw AppException.Validation("At least one seat must be selected.");
        }

        if (seatIds.Count > SeatLayout.MaxSeatsPerBooking)
        {
            throw AppException.Validation($"A maximum of {SeatLayout.MaxSeatsPerBooking} seats can be booked per booking.");
        }

        if (seatIds.Any(id => id <= 0))
        {
            throw AppException.Validation("Seat ids must be positive numbers.");
        }

        var distinct = seatIds.Distinct().OrderBy(id => id).ToList();
        if (distinct.Count != seatIds.Count)
        {
            throw AppException.Validation("Duplicate seat ids are not allowed.");
        }

        return distinct;
    }

    private static HeldSeatDto ToHeldSeat(ShowSeat seat)
        => new(seat.Id, seat.SeatNumber, seat.Category.ToString(), seat.Price);
}
