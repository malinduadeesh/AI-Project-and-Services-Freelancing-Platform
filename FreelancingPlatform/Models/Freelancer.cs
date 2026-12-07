using System;
using System.Collections.Generic;

namespace FreelancingPlatform.Models;

public partial class Freelancer
{
    public int FreelancerId { get; set; }

    public string? FreelancerDescription { get; set; }

    public string? Git { get; set; }

    public decimal? Earnings { get; set; }

    public virtual User FreelancerNavigation { get; set; } = null!;

    public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();

    public virtual ICollection<ProjectAssignment> ProjectAssignments { get; set; } = new List<ProjectAssignment>();

    public virtual ICollection<Proposal> Proposals { get; set; } = new List<Proposal>();

    public virtual ICollection<AiService> Services { get; set; } = new List<AiService>();

    public virtual ICollection<AiSkill> Skills { get; set; } = new List<AiSkill>();
}
