namespace ShowService.Entities;

public class ShowSeat
{
    public int Id { get; set; }
    public int ShowId { get; set; }
    public Show Show { get; set; } = null!;
    public string SeatNumber { get; set; } = string.Empty;
    public SeatCategory Category { get; set; } = SeatCategory.Regular;
    public decimal Price { get; set; }
    public SeatStatus Status { get; set; } = SeatStatus.Available;
    public Guid? HoldToken { get; set; }
    public DateTime? HoldExpiresAt { get; set; }
}

public enum SeatStatus
{
    Available = 0,
    Held = 1,
    Booked = 2
}

public enum SeatCategory
{
    Regular = 0,
    Premium = 1
}
