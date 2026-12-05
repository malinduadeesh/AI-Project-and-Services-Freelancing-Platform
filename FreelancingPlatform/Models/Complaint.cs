using System;
using System.Collections.Generic;

namespace FreelancingPlatform.Models;

public partial class Complaint
{
    public int ComplaintId { get; set; }

    public int UserId { get; set; }

    public int? AdminId { get; set; }

    public string Complaint1 { get; set; } = null!;

    public string ComplaintStatus { get; set; } = null!;

    public DateTime ComplaintDate { get; set; }

    public virtual User? Admin { get; set; }

    public virtual User User { get; set; } = null!;
}
