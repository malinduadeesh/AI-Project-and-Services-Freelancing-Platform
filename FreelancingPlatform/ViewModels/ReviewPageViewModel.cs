namespace FreelancingPlatform.ViewModels;

public sealed class ReviewPageViewModel
{
    public IReadOnlyList<ReviewCardViewModel> Reviews { get; init; } = [];
    public decimal? AverageRating { get; init; }
}
