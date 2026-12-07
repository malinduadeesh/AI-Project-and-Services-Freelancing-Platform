using System;
using System.Collections.Generic;

namespace FreelancingPlatform.Models;

public partial class Review
{
    public int ReviewId { get; set; }

    public int SenderId { get; set; }

    public int ReceiverId { get; set; }

    public string? Review1 { get; set; }

    public decimal ReviewRating { get; set; }

    public virtual User Receiver { get; set; } = null!;

    public virtual User Sender { get; set; } = null!;
}
