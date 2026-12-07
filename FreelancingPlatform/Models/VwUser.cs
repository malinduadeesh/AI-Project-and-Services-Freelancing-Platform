using System;
using System.Collections.Generic;

namespace FreelancingPlatform.Models;

public partial class VwUser
{
    public string Username { get; set; } = null!;

    public string Name { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string? ContactNum { get; set; }

    public string Role { get; set; } = null!;
}
