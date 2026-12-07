using System;
using System.Collections.Generic;

namespace FreelancingPlatform.Models;

public partial class Client
{
    public int ClientId { get; set; }

    public string? ClientDescription { get; set; }

    public virtual User ClientNavigation { get; set; } = null!;

    public virtual ICollection<Project> Projects { get; set; } = new List<Project>();
}
