namespace FreelancingPlatform.ViewModels;

public sealed class AdminPaymentMonitoringViewModel
{
    public IReadOnlyList<PaymentRow> Payments { get; init; } = [];

    public sealed record PaymentRow(
        int Id,
        string Project,
        string Client,
        string Freelancer,
        decimal Amount,
        DateOnly Date,
        string Status);
}