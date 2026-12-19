namespace ShowService.Entities;

public class Show
{
    public int Id { get; set; }
    public int MovieId { get; set; }
    public Movie Movie { get; set; } = null!;
    public DateTime StartTime { get; set; }
    public string TheaterName { get; set; } = string.Empty;
    public ICollection<ShowSeat> Seats { get; set; } = new List<ShowSeat>();
}
