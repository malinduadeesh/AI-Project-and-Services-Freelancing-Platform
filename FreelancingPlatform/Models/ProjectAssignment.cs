using System;
using System.Collections.Generic;

namespace FreelancingPlatform.Models;

public partial class ProjectAssignment
{
    public int ProjectId { get; set; }

    public int FreelancerId { get; set; }

    public DateOnly AssignedDate { get; set; }

    public decimal? Price { get; set; }

    public string? AssignmentStatus { get; set; }

    public virtual Freelancer Freelancer { get; set; } = null!;

    public virtual Project Project { get; set; } = null!;
}
