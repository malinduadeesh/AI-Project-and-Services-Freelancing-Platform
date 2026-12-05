
using Microsoft.EntityFrameworkCore;
using FreelancingPlatform.Models;

namespace FreelancingPlatform.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Proposal> Proposals { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Proposal>()
                .ToTable("Proposal", table =>
                    table.HasTrigger("trg_CreateAssignmentOnProposalAcceptance"));
        }
    }
}
