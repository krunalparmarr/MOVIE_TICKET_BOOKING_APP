namespace ShowService.Contracts;

public sealed record ShowSummaryDto(
    int Id,
    int MovieId,
    string MovieTitle,
    string Description,
    int DurationMinutes,
    string TheaterName,
    DateTime StartTime,
    DateTime BookingClosesAt,
    int TotalSeats,
    int AvailableSeats,
    decimal FromPrice,
    bool IsBookable);

public sealed record ShowDetailDto(
    int Id,
    int MovieId,
    string MovieTitle,
    string Description,
    int DurationMinutes,
    string TheaterName,
    DateTime StartTime,
    DateTime BookingClosesAt,
    bool IsBookable,
    IReadOnlyList<SeatDto> Seats);

public sealed record SeatDto(
    int Id,
    string SeatNumber,
    string Category,
    decimal Price,
    string Status);

public sealed record HoldSeatsRequest(
    IReadOnlyList<int>? SeatIds,
    Guid HoldToken,
    string? UserId);

public sealed record HeldSeatDto(
    int SeatId,
    string SeatNumber,
    string Category,
    decimal Price);

public sealed record HoldSeatsResponse(
    Guid HoldToken,
    int ShowId,
    DateTime ExpiresAt,
    IReadOnlyList<HeldSeatDto> Seats,
    decimal Total);

public sealed record ReleaseSeatsRequest(
    Guid HoldToken,
    IReadOnlyList<int>? SeatIds);

public sealed record ReleaseSeatsResponse(int ReleasedCount);

public sealed record ConfirmSeatsRequest(
    Guid HoldToken,
    IReadOnlyList<int>? SeatIds);

public sealed record ConfirmSeatsResponse(
    int ShowId,
    Guid HoldToken,
    IReadOnlyList<int> SeatIds,
    string Status);
