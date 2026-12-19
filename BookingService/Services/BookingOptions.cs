namespace BookingService.Services;

public sealed class BookingOptions
{
    public const string SectionName = "Booking";

    public string ShowServiceBaseUrl { get; set; } = "http://localhost:5283/";

    public int BookingClosingMinutesBeforeShow { get; set; } = 15;

    public int MaintenanceIntervalSeconds { get; set; } = 10;

    public int StuckProcessingTimeoutMinutes { get; set; } = 2;

    public int HttpTimeoutSeconds { get; set; } = 5;

    public int HttpRetryCount { get; set; } = 3;

    public int HttpRetryBaseDelayMs { get; set; } = 200;
}
