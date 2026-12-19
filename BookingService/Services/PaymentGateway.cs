namespace BookingService.Services;

public sealed record PaymentOutcome(bool Success, string? Reference, string? FailureReason);

public interface IPaymentGateway
{
    PaymentOutcome Charge(Guid bookingId, decimal amount, bool simulateSuccess);
}

public sealed class SimulatedPaymentGateway : IPaymentGateway
{
    public PaymentOutcome Charge(Guid bookingId, decimal amount, bool simulateSuccess)
    {
        if (!simulateSuccess)
        {
            return new PaymentOutcome(false, null, "Payment declined by gateway (simulated failure).");
        }

        var reference = $"PAY-{DateTime.UtcNow:yyyyMMddHHmmss}-{bookingId.ToString("N")[..8].ToUpperInvariant()}";
        return new PaymentOutcome(true, reference, null);
    }
}
