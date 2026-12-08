namespace FreelancingPlatform.ViewModels;
public sealed class AdminMarketplaceViewModel
{
    public IReadOnlyList<PaymentRow> Payments { get; init; } = [];
    public IReadOnlyList<FreelancerRow> Freelancers { get; init; } = [];
    public IReadOnlyList<AssignmentRow> Assignments { get; init; } = [];
    public IReadOnlyList<ReviewRow> Reviews { get; init; } = [];
    public sealed record PaymentRow(int Id, string Project, string Client, string Freelancer, decimal Amount, DateOnly Date, string Status);
    public sealed record FreelancerRow(int Id, string Name, string Username, string Email, bool Active, decimal Earnings, int Assignments);
    public sealed record AssignmentRow(int FreelancerId, string Freelancer, string Project, string Client, DateOnly Date, decimal? Price, string Status);
    public sealed record ReviewRow(int Id, string From, string FromRole, string For, string ForRole, decimal Rating, string Comment);
}
