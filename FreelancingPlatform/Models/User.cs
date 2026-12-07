using System;
using System.Collections.Generic;

namespace FreelancingPlatform.Models;

public partial class User
{
    public int UserId { get; set; }

    public string Firstname { get; set; } = null!;

    public string Lastname { get; set; } = null!;

    public string Username { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string? ContactNum { get; set; }

    public string Password { get; set; } = null!;

    public string UserType { get; set; } = null!;
    public bool IsActive { get; set; } = true;

    public virtual Client? Client { get; set; }

    public virtual ICollection<Complaint> ComplaintAdmins { get; set; } = new List<Complaint>();

    public virtual ICollection<Complaint> ComplaintUsers { get; set; } = new List<Complaint>();

    public virtual Freelancer? Freelancer { get; set; }

    public virtual ICollection<Review> ReviewReceivers { get; set; } = new List<Review>();

    public virtual ICollection<Review> ReviewSenders { get; set; } = new List<Review>();
}
