namespace BookingService.Entities;

public class BookingSeat
{
    public int Id { get; set; }
    public Guid BookingId { get; set; }
    public Booking Booking { get; set; } = null!;
    public int ShowId { get; set; }
    public int ShowSeatId { get; set; }
    public string SeatNumber { get; set; } = string.Empty;
    public SeatCategory Category { get; set; } = SeatCategory.Regular;
    public decimal UnitPrice { get; set; }
    public bool IsActive { get; set; } = true;
}

public enum SeatCategory
{
    Regular = 0,
    Premium = 1
}
