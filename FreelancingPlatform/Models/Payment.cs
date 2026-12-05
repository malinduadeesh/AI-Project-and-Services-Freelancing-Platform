using System;
using System.Collections.Generic;

namespace FreelancingPlatform.Models;

public partial class Payment
{
    public int PaymentId { get; set; }

    public int FreelancerId { get; set; }

    public int ProjectId { get; set; }

    public decimal Amount { get; set; }

    public DateOnly PaymentDate { get; set; }

    public string? PaymentStatus { get; set; }

    public virtual Freelancer Freelancer { get; set; } = null!;

    public virtual Project Project { get; set; } = null!;
}
