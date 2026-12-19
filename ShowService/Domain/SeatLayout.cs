using ShowService.Entities;

namespace ShowService.Domain;

public static class SeatLayout
{
    public const string Rows = "ABCDEF";
    public const int SeatsPerRow = 8;
    public const int MaxSeatsPerBooking = 6;
    public const decimal RegularPrice = 200m;
    public const decimal PremiumPrice = 350m;
    public const char PremiumFromRow = 'E';

    public static bool IsPremiumRow(char row) => row >= PremiumFromRow;

    public static SeatCategory CategoryFor(string seatNumber)
        => seatNumber.Length > 0 && IsPremiumRow(seatNumber[0]) ? SeatCategory.Premium : SeatCategory.Regular;

    public static decimal PriceFor(SeatCategory category)
        => category == SeatCategory.Premium ? PremiumPrice : RegularPrice;

    public static int SeatCount => Rows.Length * SeatsPerRow;

    public static IEnumerable<string> AllSeatNumbers()
    {
        foreach (var row in Rows)
        {
            for (var number = 1; number <= SeatsPerRow; number++)
            {
                yield return $"{row}{number}";
            }
        }
    }
}
