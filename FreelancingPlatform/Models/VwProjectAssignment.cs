using System;
using System.Collections.Generic;

namespace FreelancingPlatform.Models;

public partial class VwProjectAssignment
{
    public string ClientName { get; set; } = null!;

    public string FreelancerName { get; set; } = null!;

    public string ProjectTitle { get; set; } = null!;

    public decimal? Price { get; set; }

    public DateOnly AssignedDate { get; set; }
}
