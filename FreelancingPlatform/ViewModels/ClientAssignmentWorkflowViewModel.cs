namespace FreelancingPlatform.ViewModels;

public sealed class ClientAssignmentWorkflowViewModel
{
    public IReadOnlyList<ProjectOption> Projects { get; init; } = [];
    public IReadOnlyList<FreelancerOption> Freelancers { get; init; } = [];
    public IReadOnlyList<AssignmentRow> Assignments { get; init; } = [];

    public sealed record ProjectOption(int Id, string Title);
    public sealed record FreelancerOption(int Id, string Name);
    public sealed record AssignmentRow(
        int ProjectId,
        int FreelancerId,
        string Project,
        string Freelancer,
        DateOnly RequestedDate,
        decimal? Price,
        string Status);
}