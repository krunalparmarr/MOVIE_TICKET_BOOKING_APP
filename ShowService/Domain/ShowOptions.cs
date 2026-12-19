namespace ShowService.Domain;

public sealed class ShowOptions
{
    public const string SectionName = "Show";

    public int HoldMinutes { get; set; } = 5;

    public int BookingCutoffMinutes { get; set; } = 15;

    public int CleanupIntervalSeconds { get; set; } = 15;
}
