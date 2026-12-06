namespace FreelancingPlatform.ViewModels;

public sealed class PaymentListItemViewModel
{
    public int PaymentId { get; init; }
    public string ProjectTitle { get; init; } = string.Empty;
    public string ClientName { get; init; } = string.Empty;
    public string FreelancerName { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public DateOnly PaymentDate { get; init; }
    public string Status { get; init; } = string.Empty;
}
