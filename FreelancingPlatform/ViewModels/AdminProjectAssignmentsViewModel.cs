namespace FreelancingPlatform.ViewModels;

public sealed class AdminProjectAssignmentsViewModel
{
    public IReadOnlyList<AssignmentRow> Assignments { get; init; } = [];

    public sealed record AssignmentRow(
        string Freelancer,
        string Project,
        string Client,
        DateOnly Date,
        decimal? Price,
        string Status);
}