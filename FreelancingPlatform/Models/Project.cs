using System;
using System.Collections.Generic;

namespace FreelancingPlatform.Models;

public partial class Project
{
    public int ProjectId { get; set; }

    public int ClientId { get; set; }

    public string ProjectTitle { get; set; } = null!;

    public string? ProjectDescription { get; set; }

    public DateTime ProjectDate { get; set; }

    public string ProjectStatus { get; set; } = null!;

    public byte[]? ProjectFile { get; set; }

    public virtual Client Client { get; set; } = null!;

    public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();

    public virtual ICollection<ProjectAssignment> ProjectAssignments { get; set; } = new List<ProjectAssignment>();

    public virtual ICollection<AiService> Services { get; set; } = new List<AiService>();

    public virtual ICollection<AiSkill> Skills { get; set; } = new List<AiSkill>();
}
