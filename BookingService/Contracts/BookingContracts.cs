namespace BookingService.Contracts;

public sealed record CreateBookingRequest(
    int ShowId,
    IReadOnlyList<int>? SeatIds);

public sealed record PayBookingRequest(
    string? SimulateResult);

public sealed record BookingSeatDto(
    int SeatId,
    string SeatNumber,
    string Category,
    decimal UnitPrice);

public sealed record BookingDto(
    Guid Id,
    string UserId,
    int ShowId,
    string MovieTitle,
    string TheaterName,
    DateTime ShowStartTime,
    string Status,
    string Message,
    decimal TotalAmount,
    DateTime HoldExpiresAt,
    DateTime CreatedAt,
    DateTime? PaidAt,
    DateTime? ConfirmedAt,
    DateTime? CancelledAt,
    string? PaymentReference,
    string? LastError,
    IReadOnlyList<BookingSeatDto> Seats);
