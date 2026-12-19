namespace BookingService.Entities;

public class Booking
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public int ShowId { get; set; }
    public string MovieTitle { get; set; } = string.Empty;
    public string TheaterName { get; set; } = string.Empty;
    public DateTime ShowStartTime { get; set; }
    public BookingStatus Status { get; set; } = BookingStatus.PendingPayment;
    public decimal TotalAmount { get; set; }
    public Guid HoldToken { get; set; }
    public DateTime HoldExpiresAt { get; set; }
    public string? IdempotencyKey { get; set; }
    public string? PaymentReference { get; set; }
    public string? LastError { get; set; }
    public int ConfirmAttempts { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? PaidAt { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    public ICollection<BookingSeat> Seats { get; set; } = new List<BookingSeat>();
}

public enum BookingStatus
{
    PendingPayment = 1,
    Processing = 2,
    PaymentReceived = 3,
    Confirmed = 4,
    Cancelled = 5,
    Expired = 6,
    RefundPending = 7
}
