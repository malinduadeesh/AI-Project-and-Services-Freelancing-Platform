using System;
using System.Collections.Generic;

namespace FreelancingPlatform.Models;

public partial class AiService
{
    public int ServiceId { get; set; }

    public string Service { get; set; } = null!;

    public virtual ICollection<Freelancer> Freelancers { get; set; } = new List<Freelancer>();

    public virtual ICollection<Project> Projects { get; set; } = new List<Project>();
}
