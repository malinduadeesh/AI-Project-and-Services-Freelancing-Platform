using System;
using System.Collections.Generic;

namespace FreelancingPlatform.Models;

public partial class ProjectService
{
    public int ProjectId { get; set; }

    public int ServiceId { get; set; }

    public virtual Project Project { get; set; } = null!;

    public virtual AiService Service { get; set; } = null!;
}
