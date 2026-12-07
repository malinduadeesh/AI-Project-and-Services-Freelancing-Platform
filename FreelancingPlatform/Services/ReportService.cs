using System.Globalization;
using FreelancingPlatform.Data;
using FreelancingPlatform.Models;
using Microsoft.EntityFrameworkCore;

namespace FreelancingPlatform.Services;

/// <summary>
/// Builds the manager reports. To add a report: add it to Types, add a case in BuildAsync,
/// and write a method that fills a ReportResult (KPIs, optional chart, table).
/// </summary>
public class ReportService
{
    public static readonly (string Key, string Title)[] Types =
    {
        ("summary",     "Platform summary"),
        ("projects",    "Projects"),
        ("payments",    "Payments"),
        ("assignments", "Assignments"),
        ("freelancers", "Freelancer performance"),
        ("complaints",  "Complaints"),
        ("users",       "Users by role"),
    };

    private readonly FreelancingDbContext _db;
    private readonly DateTime? _from;        // inclusive, for DATETIME columns
    private readonly DateTime? _toExclusive; // exclusive (end date + 1 day)
    private readonly DateOnly _fromD;        // for DATE columns
    private readonly DateOnly _toD;

    public ReportService(FreelancingDbContext db, DateTime? from, DateTime? to)
    {
        _db = db;
        _from = from?.Date;
        _toExclusive = to?.Date.AddDays(1);
        _fromD = from.HasValue ? DateOnly.FromDateTime(from.Value) : DateOnly.MinValue;
        _toD = to.HasValue ? DateOnly.FromDateTime(to.Value) : DateOnly.MaxValue;
    }

    public Task<ReportResult?> BuildAsync(string? type) => type switch
    {
        "summary"     => Summary(),
        "projects"    => Projects(),
        "payments"    => Payments(),
        "assignments" => Assignments(),
        "freelancers" => Freelancers(),
        "complaints"  => Complaints(),
        "users"       => UsersByRole(),
        _             => Task.FromResult<ReportResult?>(null)
    };

    // ---------- helpers ----------
    private static string Money(decimal v) => v.ToString("0.00", CultureInfo.InvariantCulture);
    private static string Day(DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static string Day(DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static string Dash(string? s) => string.IsNullOrWhiteSpace(s) ? "–" : s;

    private static List<ReportPoint> CountBy<T>(IEnumerable<T> items, Func<T, string?> key) =>
        items.GroupBy(i => Dash(key(i)))
             .OrderByDescending(g => g.Count())
             .Select(g => new ReportPoint(g.Key, g.Count()))
             .ToList();

    // ---------- reports ----------
    private async Task<ReportResult?> Summary()
    {
        var from = _from; var to = _toExclusive; var fromD = _fromD; var toD = _toD;

        var projects = _db.Projects.AsNoTracking()
            .Where(p => (from == null || p.ProjectDate >= from) && (to == null || p.ProjectDate < to));
        var assignments = _db.ProjectAssignments.AsNoTracking()
            .Where(a => a.AssignedDate >= fromD && a.AssignedDate <= toD);
        var payments = _db.Payments.AsNoTracking()
            .Where(p => p.PaymentDate >= fromD && p.PaymentDate <= toD);
        var complaints = _db.Complaints.AsNoTracking()
            .Where(c => (from == null || c.ComplaintDate >= from) && (to == null || c.ComplaintDate < to));

        var projectCount = await projects.CountAsync();
        var assignmentCount = await assignments.CountAsync();
        var paymentCount = await payments.CountAsync();
        var paymentTotal = await payments.SumAsync(p => (decimal?)p.Amount) ?? 0;
        var complaintCount = await complaints.CountAsync();
        var userCount = await _db.Users.CountAsync();

        var projectStatus = await projects.GroupBy(p => p.ProjectStatus).Select(g => new { Key = g.Key, N = g.Count() }).ToListAsync();
        var assignStatus = await assignments.GroupBy(a => a.AssignmentStatus).Select(g => new { Key = g.Key, N = g.Count() }).ToListAsync();
        var payStatus = await payments.GroupBy(p => p.PaymentStatus).Select(g => new { Key = g.Key, N = g.Count() }).ToListAsync();
        var complaintStatus = await complaints.GroupBy(c => c.ComplaintStatus).Select(g => new { Key = g.Key, N = g.Count() }).ToListAsync();

        var r = new ReportResult
        {
            Key = "summary",
            Title = "Platform summary",
            Note = "User counts are all-time (users have no registration date). Everything else follows the date range.",
            ChartTitle = "Activity in the selected period",
            Chart =
            {
                new("Projects posted", projectCount),
                new("Assignments made", assignmentCount),
                new("Payments made", paymentCount),
                new("Complaints raised", complaintCount)
            },
            Kpis =
            {
                new("Users (all time)", userCount.ToString()),
                new("Projects posted", projectCount.ToString()),
                new("Assignments made", assignmentCount.ToString()),
                new("Payments total", Money(paymentTotal)),
                new("Complaints raised", complaintCount.ToString())
            },
            Columns = { "Area", "Status", "Count" }
        };
        foreach (var x in projectStatus) r.Rows.Add(new() { "Projects", Dash(x.Key), x.N.ToString() });
        foreach (var x in assignStatus) r.Rows.Add(new() { "Assignments", Dash(x.Key), x.N.ToString() });
        foreach (var x in payStatus) r.Rows.Add(new() { "Payments", Dash(x.Key), x.N.ToString() });
        foreach (var x in complaintStatus) r.Rows.Add(new() { "Complaints", Dash(x.Key), x.N.ToString() });
        return r;
    }

    private async Task<ReportResult?> Projects()
    {
        var from = _from; var to = _toExclusive;
        var rows = await _db.Projects.AsNoTracking()
            .Where(p => (from == null || p.ProjectDate >= from) && (to == null || p.ProjectDate < to))
            .OrderByDescending(p => p.ProjectDate).ThenByDescending(p => p.ProjectId)
            .Select(p => new
            {
                p.ProjectId,
                p.ProjectTitle,
                Client = p.Client.ClientNavigation.Firstname + " " + p.Client.ClientNavigation.Lastname,
                p.ProjectDate,
                p.ProjectStatus,
                Assigned = p.ProjectAssignments.Count(),
                Skills = p.Skills.Select(s => s.Skill).ToList()
            })
            .ToListAsync();

        var r = new ReportResult
        {
            Key = "projects",
            Title = "Projects report",
            ChartTitle = "Projects by status",
            Chart = CountBy(rows, x => x.ProjectStatus),
            Kpis =
            {
                new("Projects", rows.Count.ToString()),
                new("With a freelancer assigned", rows.Count(x => x.Assigned > 0).ToString()),
                new("Not yet assigned", rows.Count(x => x.Assigned == 0).ToString()),
                new("Clients posting", rows.Select(x => x.Client).Distinct().Count().ToString())
            },
            Columns = { "ID", "Title", "Client", "Date", "Status", "Freelancers assigned", "Required skills" }
        };
        foreach (var x in rows)
            r.Rows.Add(new() { x.ProjectId.ToString(), x.ProjectTitle, x.Client, Day(x.ProjectDate), x.ProjectStatus,
                               x.Assigned.ToString(), string.Join(", ", x.Skills) });
        return r;
    }

    private async Task<ReportResult?> Payments()
    {
        var fromD = _fromD; var toD = _toD;
        var rows = await _db.Payments.AsNoTracking()
            .Where(p => p.PaymentDate >= fromD && p.PaymentDate <= toD)
            .OrderByDescending(p => p.PaymentDate).ThenByDescending(p => p.PaymentId)
            .Select(p => new
            {
                p.PaymentId,
                Client = p.Project.Client.ClientNavigation.Firstname + " " + p.Project.Client.ClientNavigation.Lastname,
                Freelancer = p.Freelancer.FreelancerNavigation.Firstname + " " + p.Freelancer.FreelancerNavigation.Lastname,
                Project = p.Project.ProjectTitle,
                p.Amount,
                p.PaymentDate,
                p.PaymentStatus
            })
            .ToListAsync();

        var byMonth = rows
            .GroupBy(x => new DateTime(x.PaymentDate.Year, x.PaymentDate.Month, 1))
            .OrderBy(g => g.Key)
            .Select(g => new ReportPoint(g.Key.ToString("MMM yyyy", CultureInfo.InvariantCulture), g.Sum(x => x.Amount), Money(g.Sum(x => x.Amount))))
            .ToList();

        var total = rows.Sum(x => x.Amount);
        var r = new ReportResult
        {
            Key = "payments",
            Title = "Payments report",
            ChartTitle = "Amount paid per month",
            Chart = byMonth,
            Kpis =
            {
                new("Payments", rows.Count.ToString()),
                new("Total amount", Money(total)),
                new("Average payment", Money(rows.Count > 0 ? total / rows.Count : 0)),
                new("Largest payment", Money(rows.Count > 0 ? rows.Max(x => x.Amount) : 0))
            },
            Columns = { "ID", "Client", "Freelancer", "Project", "Amount", "Date", "Status" }
        };
        foreach (var x in rows)
            r.Rows.Add(new() { x.PaymentId.ToString(), x.Client, x.Freelancer, x.Project, Money(x.Amount),
                               Day(x.PaymentDate), Dash(x.PaymentStatus) });
        return r;
    }

    private async Task<ReportResult?> Assignments()
    {
        var fromD = _fromD; var toD = _toD;
        var rows = await _db.ProjectAssignments.AsNoTracking()
            .Where(a => a.AssignedDate >= fromD && a.AssignedDate <= toD)
            .OrderByDescending(a => a.AssignedDate)
            .Select(a => new
            {
                Project = a.Project.ProjectTitle,
                Client = a.Project.Client.ClientNavigation.Firstname + " " + a.Project.Client.ClientNavigation.Lastname,
                Freelancer = a.Freelancer.FreelancerNavigation.Firstname + " " + a.Freelancer.FreelancerNavigation.Lastname,
                a.Price,
                a.AssignedDate,
                a.AssignmentStatus
            })
            .ToListAsync();

        var priced = rows.Where(x => x.Price.HasValue).ToList();
        var r = new ReportResult
        {
            Key = "assignments",
            Title = "Assignments report",
            ChartTitle = "Assignments by status",
            Chart = CountBy(rows, x => x.AssignmentStatus),
            Kpis =
            {
                new("Assignments", rows.Count.ToString()),
                new("Total agreed value", Money(priced.Sum(x => x.Price!.Value))),
                new("Average price", Money(priced.Count > 0 ? priced.Average(x => x.Price!.Value) : 0)),
                new("Freelancers involved", rows.Select(x => x.Freelancer).Distinct().Count().ToString())
            },
            Columns = { "Project", "Client", "Freelancer", "Price", "Assigned", "Status" }
        };
        foreach (var x in rows)
            r.Rows.Add(new() { x.Project, x.Client, x.Freelancer, x.Price.HasValue ? Money(x.Price.Value) : "–",
                               Day(x.AssignedDate), Dash(x.AssignmentStatus) });
        return r;
    }

    private async Task<ReportResult?> Freelancers()
    {
        var fromD = _fromD; var toD = _toD;
        var rows = (await _db.Freelancers.AsNoTracking()
            .Select(f => new
            {
                Name = f.FreelancerNavigation.Firstname + " " + f.FreelancerNavigation.Lastname,
                Assignments = f.ProjectAssignments.Count(a => a.AssignedDate >= fromD && a.AssignedDate <= toD),
                Paid = f.Payments.Where(p => p.PaymentDate >= fromD && p.PaymentDate <= toD)
                                 .Sum(p => (decimal?)p.Amount) ?? 0,
                Rating = f.FreelancerNavigation.ReviewReceivers.Average(rv => (decimal?)rv.ReviewRating),
                Reviews = f.FreelancerNavigation.ReviewReceivers.Count()
            })
            .ToListAsync())
            .OrderByDescending(x => x.Paid).ThenByDescending(x => x.Assignments).ThenBy(x => x.Name)
            .ToList();

        var anyPaid = rows.Any(x => x.Paid > 0);
        var rated = rows.Where(x => x.Rating.HasValue).ToList();
        var top = rows.Take(10).ToList();

        var r = new ReportResult
        {
            Key = "freelancers",
            Title = "Freelancer performance",
            Note = "Ratings are all-time (reviews have no date). Assignments and payments follow the date range.",
            ChartTitle = anyPaid ? "Top 10 freelancers by amount paid" : "Top 10 freelancers by assignments",
            Chart = top.Select(x => anyPaid
                        ? new ReportPoint(x.Name, x.Paid, Money(x.Paid))
                        : new ReportPoint(x.Name, x.Assignments)).ToList(),
            Kpis =
            {
                new("Freelancers", rows.Count.ToString()),
                new("Active in period", rows.Count(x => x.Assignments > 0 || x.Paid > 0).ToString()),
                new("Total paid", Money(rows.Sum(x => x.Paid))),
                new("Average rating", rated.Count > 0 ? rated.Average(x => x.Rating!.Value).ToString("0.0", CultureInfo.InvariantCulture) : "–")
            },
            Columns = { "Freelancer", "Assignments", "Paid", "Avg rating", "Reviews" }
        };
        foreach (var x in rows)
            r.Rows.Add(new() { x.Name, x.Assignments.ToString(), Money(x.Paid),
                               x.Rating.HasValue ? x.Rating.Value.ToString("0.0", CultureInfo.InvariantCulture) : "–",
                               x.Reviews.ToString() });
        return r;
    }

    private async Task<ReportResult?> Complaints()
    {
        var from = _from; var to = _toExclusive;
        var rows = await _db.Complaints.AsNoTracking()
            .Where(c => (from == null || c.ComplaintDate >= from) && (to == null || c.ComplaintDate < to))
            .OrderByDescending(c => c.ComplaintDate)
            .Select(c => new
            {
                c.ComplaintId,
                RaisedBy = c.User.Firstname + " " + c.User.Lastname,
                c.Complaint1,
                c.ComplaintStatus,
                c.ComplaintDate,
                HandledBy = c.Admin == null ? null : c.Admin.Firstname + " " + c.Admin.Lastname
            })
            .ToListAsync();

        var r = new ReportResult
        {
            Key = "complaints",
            Title = "Complaints report",
            ChartTitle = "Complaints by status",
            Chart = CountBy(rows, x => x.ComplaintStatus),
            Kpis =
            {
                new("Complaints", rows.Count.ToString()),
                new("Pending", rows.Count(x => x.ComplaintStatus == "Pending").ToString()),
                new("Users complaining", rows.Select(x => x.RaisedBy).Distinct().Count().ToString()),
                new("Handled by an admin", rows.Count(x => x.HandledBy != null).ToString())
            },
            Columns = { "ID", "Raised by", "Complaint", "Date", "Status", "Handled by" }
        };
        foreach (var x in rows)
            r.Rows.Add(new() { x.ComplaintId.ToString(), x.RaisedBy, x.Complaint1, Day(x.ComplaintDate),
                               x.ComplaintStatus, Dash(x.HandledBy) });
        return r;
    }

    private async Task<ReportResult?> UsersByRole()
    {
        var rows = await _db.VwUsers.AsNoTracking().OrderBy(u => u.Role).ThenBy(u => u.Username).ToListAsync();
        var r = new ReportResult
        {
            Key = "users",
            Title = "Users by role",
            Note = "Users have no registration date, so the date range does not apply to this report.",
            ChartTitle = "Users by role",
            Chart = CountBy(rows, x => x.Role),
            Kpis = { new("Total users", rows.Count.ToString()) },
            Columns = { "Username", "Name", "Email", "Contact", "Role" }
        };
        foreach (var g in rows.GroupBy(x => x.Role).OrderByDescending(g => g.Count()))
            r.Kpis.Add(new(g.Key + "s", g.Count().ToString()));
        foreach (var x in rows)
            r.Rows.Add(new() { x.Username, x.Name, x.Email, Dash(x.ContactNum), x.Role });
        return r;
    }
}
