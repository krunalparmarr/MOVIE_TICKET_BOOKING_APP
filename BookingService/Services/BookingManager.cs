using BookingService.Contracts;
using BookingService.Data;
using BookingService.Entities;
using BookingService.Exceptions;
using BookingService.Integrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BookingService.Services;

public sealed class BookingManager
{
    private const int MaxSeatsPerBooking = 6;

    private readonly BookingDbContext _db;
    private readonly ShowServiceClient _showClient;
    private readonly IPaymentGateway _payments;
    private readonly BookingOptions _options;
    private readonly ILogger<BookingManager> _logger;

    public BookingManager(
        BookingDbContext db,
        ShowServiceClient showClient,
        IPaymentGateway payments,
        IOptions<BookingOptions> options,
        ILogger<BookingManager> logger)
    {
        _db = db;
        _showClient = showClient;
        _payments = payments;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<BookingDto> GetAsync(Guid bookingId, CancellationToken ct)
    {
        var booking = await _db.Bookings.AsNoTracking()
            .Include(b => b.Seats)
            .FirstOrDefaultAsync(b => b.Id == bookingId, ct)
            ?? throw AppException.NotFound($"Booking {bookingId} was not found.");

        return ToDto(booking);
    }

    public async Task<IReadOnlyList<BookingDto>> GetForUserAsync(string userId, CancellationToken ct)
    {
        var bookings = await _db.Bookings.AsNoTracking()
            .Include(b => b.Seats)
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.CreatedAt)
            .Take(50)
            .ToListAsync(ct);

        return bookings.Select(ToDto).ToList();
    }

    public async Task<(BookingDto Booking, bool Created)> CreateAsync(
        string userId, string? idempotencyKey, CreateBookingRequest request, CancellationToken ct)
    {
        if (request.ShowId <= 0)
        {
            throw AppException.Validation("showId must be a positive number.");
        }

        var seatIds = NormalizeSeatIds(request.SeatIds);
        var key = string.IsNullOrWhiteSpace(idempotencyKey) ? null : idempotencyKey.Trim();
        if (key is { Length: > 100 })
        {
            throw AppException.Validation("Idempotency-Key header is too long (max 100 characters).");
        }

        if (key is not null)
        {
            var existing = await FindByIdempotencyKeyAsync(userId, key, ct);
            if (existing is not null)
            {
                _logger.LogInformation("Duplicate booking request for user {UserId} (idempotency key {Key}); returning booking {BookingId}",
                    userId, key, existing.Id);
                return (existing, false);
            }
        }

        var now = DateTime.UtcNow;

        ShowDetailResponse show;
        try
        {
            show = await _showClient.GetShowAsync(request.ShowId, ct);
        }
        catch (ShowServiceException ex) when (ex.StatusCode == StatusCodes.Status404NotFound)
        {
            throw AppException.NotFound($"Show {request.ShowId} was not found.");
        }
        catch (ShowServiceException ex)
        {
            _logger.LogError(ex, "Failed to load show {ShowId} from Show Service", request.ShowId);
            throw AppException.DependencyUnavailable("Show Service is currently unavailable. Please try again.");
        }

        var bookingClosesAt = show.StartTime.AddMinutes(-_options.BookingClosingMinutesBeforeShow);
        if (now > bookingClosesAt)
        {
            throw AppException.Conflict("BookingClosed",
                $"Booking for this show is closed. Booking closes {_options.BookingClosingMinutesBeforeShow} minutes before the show starts.");
        }

        var bookingId = Guid.NewGuid();
        var holdToken = bookingId;

        HoldSeatsResponse hold;
        try
        {
            hold = await _showClient.HoldSeatsAsync(request.ShowId, holdToken, seatIds, ct);
        }
        catch (ShowServiceException ex) when (ex.StatusCode == StatusCodes.Status409Conflict)
        {

            if (key is not null)
            {
                var existing = await FindByIdempotencyKeyAsync(userId, key, ct);
                if (existing is not null)
                {
                    return (existing, false);
                }
            }

            throw AppException.Conflict(ex.Code, ex.Message);
        }
        catch (ShowServiceException ex) when (ex.StatusCode == StatusCodes.Status400BadRequest)
        {
            throw AppException.Validation(ex.Message);
        }
        catch (ShowServiceException ex)
        {
            _logger.LogError(ex, "Failed to hold seats on show {ShowId} via Show Service", request.ShowId);
            throw AppException.DependencyUnavailable("Seat hold could not be completed because Show Service is unavailable. Please try again.");
        }

        await ReclaimStaleBookingsAsync(show.Id, seatIds, now, ct);

        var booking = new Booking
        {
            Id = bookingId,
            UserId = userId,
            ShowId = show.Id,
            MovieTitle = show.MovieTitle,
            TheaterName = show.TheaterName,
            ShowStartTime = show.StartTime,
            Status = BookingStatus.PendingPayment,
            TotalAmount = hold.Total,
            HoldToken = holdToken,
            HoldExpiresAt = hold.ExpiresAt,
            IdempotencyKey = key,
            CreatedAt = now,
            UpdatedAt = now,
            Seats = hold.Seats.Select(s => new BookingSeat
            {
                ShowId = show.Id,
                ShowSeatId = s.SeatId,
                SeatNumber = s.SeatNumber,
                Category = ParseCategory(s.Category),
                UnitPrice = s.Price,
                IsActive = true
            }).ToList()
        };

        _db.Bookings.Add(booking);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {

            _db.ChangeTracker.Clear();
            await SafeReleaseAsync(show.Id, holdToken, seatIds, ct);

            if (key is not null)
            {
                var existing = await FindByIdempotencyKeyAsync(userId, key, ct);
                if (existing is not null)
                {
                    return (existing, false);
                }
            }

            _logger.LogWarning(ex, "Booking insert conflicted for show {ShowId} seat(s) {SeatIds}", show.Id, string.Join(",", seatIds));
            throw AppException.Conflict("SeatsUnavailable", "One or more selected seats are no longer available.");
        }

        _logger.LogInformation(
            "Booking {BookingId} created for user {UserId}: show {ShowId}, seats {Seats}, total {Total}, hold expires {ExpiresAt:o}",
            booking.Id, userId, show.Id, string.Join(",", hold.Seats.Select(s => s.SeatNumber)), hold.Total, hold.ExpiresAt);

        return (ToDto(booking), true);
    }

    public async Task<BookingDto> PayAsync(Guid bookingId, string userId, PayBookingRequest request, CancellationToken ct)
    {
        var simulateSuccess = ParseSimulateSuccess(request.SimulateResult);
        var now = DateTime.UtcNow;

        var booking = await _db.Bookings.AsNoTracking()
            .Include(b => b.Seats)
            .FirstOrDefaultAsync(b => b.Id == bookingId, ct)
            ?? throw AppException.NotFound($"Booking {bookingId} was not found.");

        if (!string.Equals(booking.UserId, userId, StringComparison.Ordinal))
        {
            throw AppException.Forbidden("This booking belongs to a different user.");
        }

        switch (booking.Status)
        {
            case BookingStatus.Confirmed:
                return ToDto(booking);
            case BookingStatus.Expired:
                throw AppException.Conflict("BookingExpired", "This booking has expired because payment was not completed within the hold window.");
            case BookingStatus.Cancelled:
                throw AppException.Conflict("BookingCancelled", "This booking was cancelled after a failed payment.");
            case BookingStatus.RefundPending:
                throw AppException.Conflict("BookingRefundPending", "Payment was received but the seats could not be confirmed; this booking is awaiting refund.");
            case BookingStatus.PaymentReceived:

                return await TryConfirmAsync(booking, ct);
        }

        var claimed = await _db.Bookings
            .Where(b => b.Id == bookingId && b.Status == BookingStatus.PendingPayment && b.HoldExpiresAt > now)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(b => b.Status, BookingStatus.Processing)
                .SetProperty(b => b.UpdatedAt, now), ct);

        if (claimed == 0)
        {
            var fresh = await _db.Bookings.AsNoTracking()
                .Include(b => b.Seats)
                .FirstOrDefaultAsync(b => b.Id == bookingId, ct)
                ?? throw AppException.NotFound($"Booking {bookingId} was not found.");

            switch (fresh.Status)
            {
                case BookingStatus.Confirmed:
                    return ToDto(fresh);
                case BookingStatus.PendingPayment:

                    await ExpireBookingAsync(fresh, ct);
                    throw AppException.Conflict("BookingExpired", "The seat hold expired before payment was received. Payment was rejected and the booking was cancelled.");
                case BookingStatus.PaymentReceived:
                    return await TryConfirmAsync(fresh, ct);
                case BookingStatus.Expired:
                    throw AppException.Conflict("BookingExpired", "This booking has expired because payment was not completed within the hold window.");
                case BookingStatus.Cancelled:
                    throw AppException.Conflict("BookingCancelled", "This booking was cancelled after a failed payment.");
                case BookingStatus.RefundPending:
                    throw AppException.Conflict("BookingRefundPending", "Payment was received but the seats could not be confirmed; this booking is awaiting refund.");
                default:
                    throw AppException.Conflict("PaymentInProgress", "A payment for this booking is already being processed.");
            }
        }

        var seatIds = booking.Seats.Select(s => s.ShowSeatId).OrderBy(id => id).ToList();
        var outcome = _payments.Charge(booking.Id, booking.TotalAmount, simulateSuccess);

        if (!outcome.Success)
        {

            await CancelUnconfirmedAsync(booking.Id, BookingStatus.Processing, BookingStatus.Cancelled,
                outcome.FailureReason ?? "Payment declined.", ct);
            await SafeReleaseAsync(booking.ShowId, booking.HoldToken, seatIds, ct);
            _logger.LogInformation("Payment failed for booking {BookingId}; seats released and booking cancelled", booking.Id);
            return await GetAsync(booking.Id, ct);
        }

        var paidAt = DateTime.UtcNow;
        await _db.Bookings
            .Where(b => b.Id == booking.Id && b.Status == BookingStatus.Processing)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(b => b.Status, BookingStatus.PaymentReceived)
                .SetProperty(b => b.PaymentReference, outcome.Reference)
                .SetProperty(b => b.PaidAt, paidAt)
                .SetProperty(b => b.UpdatedAt, paidAt), ct);

        _logger.LogInformation("Payment received for booking {BookingId} (reference {Reference}, amount {Amount})",
            booking.Id, outcome.Reference, booking.TotalAmount);

        var paid = await _db.Bookings.AsNoTracking()
            .Include(b => b.Seats)
            .FirstAsync(b => b.Id == booking.Id, ct);

        return await TryConfirmAsync(paid, ct);
    }

    public async Task RunMaintenanceAsync(CancellationToken ct)
    {
        await ExpireOverdueBookingsAsync(ct);
        await RecoverAwaitingConfirmationAsync(ct);
        await CancelStuckProcessingAsync(ct);
    }

    private async Task ExpireOverdueBookingsAsync(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var overdue = await _db.Bookings.AsNoTracking()
            .Include(b => b.Seats)
            .Where(b => b.Status == BookingStatus.PendingPayment && b.HoldExpiresAt <= now)
            .OrderBy(b => b.HoldExpiresAt)
            .Take(50)
            .ToListAsync(ct);

        foreach (var booking in overdue)
        {
            await ExpireBookingAsync(booking, ct);
        }
    }

    private async Task<bool> ExpireBookingAsync(Booking booking, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var updated = await _db.Bookings
            .Where(b => b.Id == booking.Id && b.Status == BookingStatus.PendingPayment)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(b => b.Status, BookingStatus.Expired)
                .SetProperty(b => b.UpdatedAt, now)
                .SetProperty(b => b.LastError, "Payment was not completed within the hold window."), ct);

        if (updated > 0)
        {
            await _db.BookingSeats.Where(s => s.BookingId == booking.Id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.IsActive, false), ct);
        }

        await tx.CommitAsync(ct);

        if (updated == 0)
        {
            return false;
        }

        await SafeReleaseAsync(booking.ShowId, booking.HoldToken, booking.Seats.Select(s => s.ShowSeatId).ToList(), ct);
        _logger.LogInformation("Booking {BookingId} expired because payment was not completed in time; hold released", booking.Id);
        return true;
    }

    private async Task RecoverAwaitingConfirmationAsync(CancellationToken ct)
    {
        var awaiting = await _db.Bookings.AsNoTracking()
            .Include(b => b.Seats)
            .Where(b => b.Status == BookingStatus.PaymentReceived)
            .OrderBy(b => b.UpdatedAt)
            .Take(20)
            .ToListAsync(ct);

        foreach (var booking in awaiting)
        {
            try
            {
                await TryConfirmAsync(booking, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Recovery attempt failed for booking {BookingId}; will retry", booking.Id);
            }
        }
    }

    private async Task CancelStuckProcessingAsync(CancellationToken ct)
    {
        var threshold = DateTime.UtcNow.AddMinutes(-Math.Max(1, _options.StuckProcessingTimeoutMinutes));
        var stuck = await _db.Bookings.AsNoTracking()
            .Include(b => b.Seats)
            .Where(b => b.Status == BookingStatus.Processing && b.UpdatedAt <= threshold)
            .Take(20)
            .ToListAsync(ct);

        foreach (var booking in stuck)
        {
            var cancelled = await CancelUnconfirmedAsync(booking.Id, BookingStatus.Processing, BookingStatus.Cancelled,
                "Payment processing was interrupted; booking cancelled.", ct);

            if (cancelled)
            {
                await SafeReleaseAsync(booking.ShowId, booking.HoldToken, booking.Seats.Select(s => s.ShowSeatId).ToList(), ct);
                _logger.LogWarning("Booking {BookingId} was stuck in Processing and has been cancelled", booking.Id);
            }
        }
    }

    private async Task<BookingDto> TryConfirmAsync(Booking booking, CancellationToken ct)
    {
        var seatIds = booking.Seats.Select(s => s.ShowSeatId).OrderBy(id => id).ToList();

        try
        {
            await _showClient.ConfirmSeatsAsync(booking.ShowId, booking.HoldToken, seatIds, ct);
            await MarkConfirmedAsync(booking.Id, ct);
        }
        catch (ShowServiceException ex) when (ex.Code is "HoldExpired" or "SeatsUnavailable" or "BookingClosed" or "NotFound" or "ValidationFailed")
        {
            _logger.LogWarning(ex, "Seat confirmation for booking {BookingId} failed with {Code}; attempting to re-hold the seats", booking.Id, ex.Code);

            try
            {
                await _showClient.HoldSeatsAsync(booking.ShowId, booking.HoldToken, seatIds, ct);
                await _showClient.ConfirmSeatsAsync(booking.ShowId, booking.HoldToken, seatIds, ct);
                await MarkConfirmedAsync(booking.Id, ct);
            }
            catch (ShowServiceException ex2) when (ex2.Code is "SeatsUnavailable" or "BookingClosed" or "NotFound" or "ValidationFailed")
            {
                _logger.LogError(ex2, "Booking {BookingId}: payment received but seats could not be re-acquired; marking RefundPending", booking.Id);
                await MarkRefundPendingAsync(booking.Id, ex2.Message, ct);
            }
            catch (ShowServiceException ex2)
            {
                _logger.LogError(ex2, "Booking {BookingId}: seat recovery hit a transient error; will retry", booking.Id);
                await RecordConfirmFailureAsync(booking.Id, ex2.Message, ct);
            }
        }
        catch (ShowServiceException ex)
        {

            _logger.LogError(ex, "Seat confirmation for booking {BookingId} failed ({Code}); background recovery will retry", booking.Id, ex.Code);
            await RecordConfirmFailureAsync(booking.Id, ex.Message, ct);
        }

        return await GetAsync(booking.Id, ct);
    }

    private async Task MarkConfirmedAsync(Guid bookingId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var updated = await _db.Bookings
            .Where(b => b.Id == bookingId && b.Status == BookingStatus.PaymentReceived)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(b => b.Status, BookingStatus.Confirmed)
                .SetProperty(b => b.ConfirmedAt, now)
                .SetProperty(b => b.UpdatedAt, now)
                .SetProperty(b => b.LastError, (string?)null), ct);

        if (updated > 0)
        {
            _logger.LogInformation("Booking {BookingId} confirmed", bookingId);
        }
    }

    private async Task RecordConfirmFailureAsync(Guid bookingId, string error, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        await _db.Bookings
            .Where(b => b.Id == bookingId && b.Status == BookingStatus.PaymentReceived)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(b => b.ConfirmAttempts, b => b.ConfirmAttempts + 1)
                .SetProperty(b => b.LastError, Truncate(error, 500))
                .SetProperty(b => b.UpdatedAt, now), ct);
    }

    private async Task MarkRefundPendingAsync(Guid bookingId, string error, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var updated = await _db.Bookings
            .Where(b => b.Id == bookingId && b.Status == BookingStatus.PaymentReceived)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(b => b.Status, BookingStatus.RefundPending)
                .SetProperty(b => b.ConfirmAttempts, b => b.ConfirmAttempts + 1)
                .SetProperty(b => b.LastError, Truncate(error, 500))
                .SetProperty(b => b.UpdatedAt, now), ct);

        if (updated > 0)
        {

            await _db.BookingSeats.Where(s => s.BookingId == bookingId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.IsActive, false), ct);
        }

        await tx.CommitAsync(ct);
    }

    private async Task<bool> CancelUnconfirmedAsync(Guid bookingId, BookingStatus fromStatus, BookingStatus toStatus, string reason, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var updated = await _db.Bookings
            .Where(b => b.Id == bookingId && b.Status == fromStatus)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(b => b.Status, toStatus)
                .SetProperty(b => b.CancelledAt, now)
                .SetProperty(b => b.UpdatedAt, now)
                .SetProperty(b => b.LastError, Truncate(reason, 500)), ct);

        if (updated > 0)
        {
            await _db.BookingSeats.Where(s => s.BookingId == bookingId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.IsActive, false), ct);
        }

        await tx.CommitAsync(ct);
        return updated > 0;
    }

    private async Task ReclaimStaleBookingsAsync(int showId, IReadOnlyList<int> seatIds, DateTime now, CancellationToken ct)
    {
        var staleIds = await _db.BookingSeats.AsNoTracking()
            .Where(s => s.IsActive && s.ShowId == showId && seatIds.Contains(s.ShowSeatId)
                && _db.Bookings.Any(b => b.Id == s.BookingId && b.Status == BookingStatus.PendingPayment && b.HoldExpiresAt <= now))
            .Select(s => s.BookingId)
            .Distinct()
            .ToListAsync(ct);

        foreach (var staleId in staleIds)
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var updated = await _db.Bookings
                .Where(b => b.Id == staleId && b.Status == BookingStatus.PendingPayment && b.HoldExpiresAt <= now)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(b => b.Status, BookingStatus.Expired)
                    .SetProperty(b => b.UpdatedAt, now)
                    .SetProperty(b => b.LastError, "Payment was not completed within the hold window."), ct);

            if (updated > 0)
            {
                await _db.BookingSeats.Where(s => s.BookingId == staleId)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.IsActive, false), ct);
            }

            await tx.CommitAsync(ct);

            if (updated > 0)
            {
                _logger.LogInformation("Booking {BookingId} expired while its seats were being rebooked", staleId);
            }
        }
    }

    private async Task<BookingDto?> FindByIdempotencyKeyAsync(string userId, string key, CancellationToken ct)
    {
        var existing = await _db.Bookings.AsNoTracking()
            .Include(b => b.Seats)
            .FirstOrDefaultAsync(b => b.UserId == userId && b.IdempotencyKey == key, ct);

        return existing is null ? null : ToDto(existing);
    }

    private async Task SafeReleaseAsync(int showId, Guid holdToken, IReadOnlyList<int> seatIds, CancellationToken ct)
    {
        try
        {
            await _showClient.ReleaseSeatsAsync(showId, holdToken, seatIds, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not release hold {HoldToken} on show {ShowId}; ShowService expiry sweep will release it", holdToken, showId);
        }
    }

    private static bool ParseSimulateSuccess(string? simulateResult)
    {
        if (string.IsNullOrWhiteSpace(simulateResult))
        {
            return true;
        }

        return simulateResult.Trim().ToLowerInvariant() switch
        {
            "success" => true,
            "failure" or "fail" => false,
            _ => throw AppException.Validation("simulateResult must be 'Success' or 'Failure'.")
        };
    }

    private static List<int> NormalizeSeatIds(IReadOnlyList<int>? seatIds)
    {
        if (seatIds is null || seatIds.Count == 0)
        {
            throw AppException.Validation("At least one seat must be selected.");
        }

        if (seatIds.Count > MaxSeatsPerBooking)
        {
            throw AppException.Validation($"A maximum of {MaxSeatsPerBooking} seats can be booked per booking.");
        }

        if (seatIds.Any(id => id <= 0))
        {
            throw AppException.Validation("Seat ids must be positive numbers.");
        }

        var distinct = seatIds.Distinct().ToList();
        if (distinct.Count != seatIds.Count)
        {
            throw AppException.Validation("Duplicate seat ids are not allowed. Each seat may only be listed once.");
        }

        return distinct.OrderBy(id => id).ToList();
    }

    private static SeatCategory ParseCategory(string? category)
        => Enum.TryParse<SeatCategory>(category, ignoreCase: true, out var parsed) ? parsed : SeatCategory.Regular;

    private static string Truncate(string value, int maxLength)
        => value.Length <= maxLength ? value : value[..maxLength];

    private static BookingDto ToDto(Booking booking) => new(
        booking.Id,
        booking.UserId,
        booking.ShowId,
        booking.MovieTitle,
        booking.TheaterName,
        booking.ShowStartTime,
        booking.Status.ToString(),
        BuildMessage(booking.Status),
        booking.TotalAmount,
        booking.HoldExpiresAt,
        booking.CreatedAt,
        booking.PaidAt,
        booking.ConfirmedAt,
        booking.CancelledAt,
        booking.PaymentReference,
        booking.LastError,
        booking.Seats
            .OrderBy(s => s.SeatNumber, StringComparer.Ordinal)
            .Select(s => new BookingSeatDto(s.ShowSeatId, s.SeatNumber, s.Category.ToString(), s.UnitPrice))
            .ToList());

    private static string BuildMessage(BookingStatus status) => status switch
    {
        BookingStatus.PendingPayment => "Seats are held for you. Complete payment before the hold expires.",
        BookingStatus.Processing => "Payment is being processed.",
        BookingStatus.PaymentReceived => "Payment received. Seat confirmation is in progress and will be retried automatically.",
        BookingStatus.Confirmed => "Payment successful. Your booking is confirmed.",
        BookingStatus.Cancelled => "Payment failed. The seats were released and the booking was cancelled.",
        BookingStatus.Expired => "The hold expired because payment was not completed in time. The seats were released.",
        BookingStatus.RefundPending => "Payment was received but the seats could not be confirmed. A refund is pending.",
        _ => string.Empty
    };
}
