using System;
using System.Collections.Generic;

namespace FreelancingPlatform.Models;

public partial class ProjectRequiredSkill
{
    public int ProjectId { get; set; }

    public int SkillId { get; set; }

    public virtual Project Project { get; set; } = null!;

    public virtual AiSkill Skill { get; set; } = null!;
}