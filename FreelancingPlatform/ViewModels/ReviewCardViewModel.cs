namespace FreelancingPlatform.ViewModels;

public sealed class ReviewCardViewModel
{
    public string ReviewerName { get; init; } = string.Empty;
    public decimal Rating { get; init; }
    public string Comment { get; init; } = string.Empty;
}
