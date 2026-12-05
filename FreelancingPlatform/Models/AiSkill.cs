using System;
using System.Collections.Generic;

namespace FreelancingPlatform.Models;

public partial class AiSkill
{
    public int SkillId { get; set; }

    public string Skill { get; set; } = null!;

    public virtual ICollection<Freelancer> Freelancers { get; set; } = new List<Freelancer>();

    public virtual ICollection<Project> Projects { get; set; } = new List<Project>();
}
