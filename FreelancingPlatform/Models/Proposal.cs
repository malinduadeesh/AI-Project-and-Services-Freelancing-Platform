
using System;
using System.Collections.Generic;

namespace FreelancingPlatform.Models;

public partial class Proposal
{
    public int ProposalId { get; set; }

    public int ProjectId { get; set; }

    public int FreelancerId { get; set; }

    public DateOnly ProposalDate { get; set; }

    public string? ProposalDescription { get; set; }

    public byte[]? ProposalFile { get; set; }

    public string ProposalStatus { get; set; } = null!;

    public virtual Project Project { get; set; } = null!;

    public virtual Freelancer Freelancer { get; set; } = null!;
}
