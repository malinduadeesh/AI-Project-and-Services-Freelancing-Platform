namespace FreelancingPlatform.ViewModels;

public sealed class FreelancerReviewsViewModel
{
    public decimal? AverageRating { get; init; }
    public IReadOnlyList<ReviewRow> Reviews { get; init; } = [];

    public sealed record ReviewRow(string Reviewer, decimal Rating, string Comment);
}