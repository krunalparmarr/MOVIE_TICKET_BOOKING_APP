namespace BookingService.Integrations;

public sealed record ShowSeatResponse(
    int Id,
    string SeatNumber,
    string Category,
    decimal Price,
    string Status);

public sealed record ShowDetailResponse(
    int Id,
    int MovieId,
    string MovieTitle,
    string Description,
    int DurationMinutes,
    string TheaterName,
    DateTime StartTime,
    DateTime BookingClosesAt,
    bool IsBookable,
    IReadOnlyList<ShowSeatResponse> Seats);

public sealed record HoldSeatsRequest(
    IReadOnlyList<int> SeatIds,
    Guid HoldToken,
    string? UserId);

public sealed record HeldSeatResponse(
    int SeatId,
    string SeatNumber,
    string Category,
    decimal Price);

public sealed record HoldSeatsResponse(
    Guid HoldToken,
    int ShowId,
    DateTime ExpiresAt,
    IReadOnlyList<HeldSeatResponse> Seats,
    decimal Total);

public sealed record ReleaseSeatsRequest(
    Guid HoldToken,
    IReadOnlyList<int> SeatIds);

public sealed record ReleaseSeatsResponse(int ReleasedCount);

public sealed record ConfirmSeatsRequest(
    Guid HoldToken,
    IReadOnlyList<int> SeatIds);

public sealed record ConfirmSeatsResponse(
    int ShowId,
    Guid HoldToken,
    IReadOnlyList<int> SeatIds,
    string Status);

public sealed class ShowServiceException : Exception
{
    public int StatusCode { get; }
    public string Code { get; }

    public ShowServiceException(int statusCode, string code, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        StatusCode = statusCode;
        Code = code;
    }
}
