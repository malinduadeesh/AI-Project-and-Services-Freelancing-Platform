namespace FreelancingPlatform.Models;

// One generic shape for every report, so a single view and the CSV export work for all of them.

public record ReportKpi(string Label, string Value);

public record ReportPoint(string Label, decimal Value, string? Display = null);

public class ReportResult
{
    public string Key { get; set; } = "";
    public string Title { get; set; } = "";
    public string? Note { get; set; }                 // e.g. "Date range does not apply to this report"
    public List<ReportKpi> Kpis { get; set; } = new();
    public string? ChartTitle { get; set; }
    public List<ReportPoint> Chart { get; set; } = new();
    public List<string> Columns { get; set; } = new();
    public List<List<string>> Rows { get; set; } = new();
}

public class ReportsPageVm
{
    public string Type { get; set; } = "summary";
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public ReportResult? Result { get; set; }
    public string? Error { get; set; }
}
