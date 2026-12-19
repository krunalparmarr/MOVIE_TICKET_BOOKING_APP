using BookingService.Contracts;
using BookingService.Exceptions;
using BookingService.Services;
using Microsoft.AspNetCore.Mvc;

namespace BookingService.Controllers;

[ApiController]
[Route("api/bookings")]
public sealed class BookingsController : ControllerBase
{
    private const string UserHeader = "X-User-Id";
    private const string IdempotencyHeader = "Idempotency-Key";
    private const int MaxUserIdLength = 100;

    private readonly BookingManager _bookings;

    public BookingsController(BookingManager bookings)
    {
        _bookings = bookings;
    }

    [HttpPost]
    public async Task<ActionResult<BookingDto>> Create([FromBody] CreateBookingRequest request, CancellationToken ct)
    {
        var userId = RequireUserId();
        var idempotencyKey = Request.Headers[IdempotencyHeader].FirstOrDefault();

        var (booking, created) = await _bookings.CreateAsync(userId, idempotencyKey, request, ct);

        return created
            ? CreatedAtAction(nameof(GetById), new { id = booking.Id }, booking)
            : Ok(booking);
    }

    [HttpGet("{id:guid}")]
    public async Task<BookingDto> GetById(Guid id, CancellationToken ct)
        => await _bookings.GetAsync(id, ct);

    [HttpGet]
    public async Task<IReadOnlyList<BookingDto>> GetMine(CancellationToken ct)
        => await _bookings.GetForUserAsync(RequireUserId(), ct);

    [HttpPost("{id:guid}/pay")]
    public async Task<BookingDto> Pay(Guid id, [FromBody] PayBookingRequest request, CancellationToken ct)
        => await _bookings.PayAsync(id, RequireUserId(), request, ct);

    private string RequireUserId()
    {
        var userId = Request.Headers[UserHeader].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw AppException.Validation($"Header '{UserHeader}' is required.");
        }

        userId = userId.Trim();
        if (userId.Length > MaxUserIdLength)
        {
            throw AppException.Validation($"Header '{UserHeader}' is too long (max {MaxUserIdLength} characters).");
        }

        return userId;
    }
}
