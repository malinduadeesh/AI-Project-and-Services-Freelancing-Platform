using System;
using System.Collections.Generic;
using FreelancingPlatform.Models;
using Microsoft.EntityFrameworkCore;

namespace FreelancingPlatform.Data;

public partial class FreelancingDbContext : DbContext
{
    public FreelancingDbContext(DbContextOptions<FreelancingDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AiService> AiServices { get; set; }

    public virtual DbSet<AiSkill> AiSkills { get; set; }

    public virtual DbSet<Client> Clients { get; set; }

    public virtual DbSet<Complaint> Complaints { get; set; }

    public virtual DbSet<Freelancer> Freelancers { get; set; }

    public virtual DbSet<Payment> Payments { get; set; }

    public virtual DbSet<Project> Projects { get; set; }

    public virtual DbSet<ProjectAssignment> ProjectAssignments { get; set; }

    public virtual DbSet<Proposal> Proposals { get; set; }

    public virtual DbSet<Review> Reviews { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<ProjectRequiredSkill> ProjectRequiredSkills { get; set; }

    public virtual DbSet<ProjectService> ProjectServices { get; set; }

    public virtual DbSet<VwProjectAssignment> VwProjectAssignments { get; set; }

    public virtual DbSet<VwUser> VwUsers { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AiService>(entity =>
        {
            entity.HasKey(e => e.ServiceId).HasName("PK__AI_Servi__BD1A239CB60B02C3");

            entity.ToTable("AI_Service");

            entity.HasIndex(e => e.Service, "UQ__AI_Servi__DB37EE06AB101D46").IsUnique();

            entity.Property(e => e.ServiceId).HasColumnName("Service_ID");
            entity.Property(e => e.Service).HasMaxLength(100);
        });

        modelBuilder.Entity<AiSkill>(entity =>
        {
            entity.HasKey(e => e.SkillId).HasName("PK__AI_Skill__B4A9E2B020EC338E");

            entity.ToTable("AI_Skill");

            entity.HasIndex(e => e.Skill, "UQ__AI_Skill__90F8F5C71E17F17A").IsUnique();

            entity.Property(e => e.SkillId).HasColumnName("Skill_ID");
            entity.Property(e => e.Skill).HasMaxLength(100);
        });

        modelBuilder.Entity<Client>(entity =>
        {
            entity.HasKey(e => e.ClientId).HasName("PK__Client__75A5D718293E5A59");

            entity.ToTable("Client");

            entity.Property(e => e.ClientId)
                .ValueGeneratedNever()
                .HasColumnName("Client_ID");
            entity.Property(e => e.ClientDescription).HasColumnName("Client_Description");

            entity.HasOne(d => d.ClientNavigation).WithOne(p => p.Client)
                .HasForeignKey<Client>(d => d.ClientId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Client_User");
        });

        modelBuilder.Entity<Complaint>(entity =>
        {
            entity.HasKey(e => e.ComplaintId).HasName("PK__Complain__0C536DA63889AFC1");

            entity.ToTable("Complaint");

            entity.Property(e => e.ComplaintId).HasColumnName("Complaint_ID");
            entity.Property(e => e.AdminId).HasColumnName("Admin_ID");
            entity.Property(e => e.Complaint1).HasColumnName("Complaint");
            entity.Property(e => e.ComplaintDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Complaint_Date");
            entity.Property(e => e.ComplaintStatus)
                .HasMaxLength(20)
                .HasDefaultValue("Pending")
                .HasColumnName("Complaint_Status");
            entity.Property(e => e.UserId).HasColumnName("User_ID");

            entity.HasOne(d => d.Admin).WithMany(p => p.ComplaintAdmins)
                .HasForeignKey(d => d.AdminId)
                .HasConstraintName("FK_Complaint_Admin");

            entity.HasOne(d => d.User).WithMany(p => p.ComplaintUsers)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Complaint_User");
        });

        modelBuilder.Entity<Freelancer>(entity =>
        {
            entity.HasKey(e => e.FreelancerId).HasName("PK__Freelanc__92E57CE0B5088346");

            entity.ToTable("Freelancer");

            entity.Property(e => e.FreelancerId)
                .ValueGeneratedNever()
                .HasColumnName("Freelancer_ID");
            entity.Property(e => e.Earnings).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.FreelancerDescription).HasColumnName("Freelancer_Description");
            entity.Property(e => e.Git).HasMaxLength(255);

            entity.HasOne(d => d.FreelancerNavigation).WithOne(p => p.Freelancer)
                .HasForeignKey<Freelancer>(d => d.FreelancerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Freelancer_User");

            entity.HasMany(d => d.Services).WithMany(p => p.Freelancers)
                .UsingEntity<Dictionary<string, object>>(
                    "FreelancerService",
                    r => r.HasOne<AiService>().WithMany()
                        .HasForeignKey("ServiceId")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK_Freelancer_Service_Service"),
                    l => l.HasOne<Freelancer>().WithMany()
                        .HasForeignKey("FreelancerId")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK_Freelancer_Service_Freelancer"),
                    j =>
                    {
                        j.HasKey("FreelancerId", "ServiceId");
                        j.ToTable("Freelancer_Service");
                        j.IndexerProperty<int>("FreelancerId").HasColumnName("Freelancer_ID");
                        j.IndexerProperty<int>("ServiceId").HasColumnName("Service_ID");
                    });

            entity.HasMany(d => d.Skills).WithMany(p => p.Freelancers)
                .UsingEntity<Dictionary<string, object>>(
                    "FreelancerSkill",
                    r => r.HasOne<AiSkill>().WithMany()
                        .HasForeignKey("SkillId")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK_Freelancer_Skill_Skill"),
                    l => l.HasOne<Freelancer>().WithMany()
                        .HasForeignKey("FreelancerId")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK_Freelancer_Skill_Freelancer"),
                    j =>
                    {
                        j.HasKey("FreelancerId", "SkillId");
                        j.ToTable("Freelancer_Skill");
                        j.IndexerProperty<int>("FreelancerId").HasColumnName("Freelancer_ID");
                        j.IndexerProperty<int>("SkillId").HasColumnName("Skill_ID");
                    });
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.ToTable("Payment", tb => tb.HasTrigger("trg_payment_after_insert"));

            entity.Property(e => e.PaymentId).HasColumnName("Payment_ID");
            entity.Property(e => e.Amount).HasColumnType("decimal(8, 2)");
            entity.Property(e => e.FreelancerId).HasColumnName("Freelancer_ID");
            entity.Property(e => e.PaymentDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnName("Payment_Date");
            entity.Property(e => e.PaymentStatus)
                .HasMaxLength(50)
                .HasColumnName("Payment_Status");
            entity.Property(e => e.ProjectId).HasColumnName("Project_ID");

            entity.HasOne(d => d.Freelancer).WithMany(p => p.Payments)
                .HasForeignKey(d => d.FreelancerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Payment_Freelancer");

            entity.HasOne(d => d.Project).WithMany(p => p.Payments)
                .HasForeignKey(d => d.ProjectId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Payment_Project");
        });

        modelBuilder.Entity<Project>(entity =>
        {
            entity.HasKey(e => e.ProjectId).HasName("PK__Project__1CB92FE36A2015A4");

            entity.ToTable("Project");

            entity.Property(e => e.ProjectId).HasColumnName("Project_ID");
            entity.Property(e => e.ClientId).HasColumnName("Client_ID");
            entity.Property(e => e.ProjectDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("Project_Date");
            entity.Property(e => e.ProjectDescription).HasColumnName("Project_Description");
            entity.Property(e => e.ProjectFile).HasColumnName("Project_File");
            entity.Property(e => e.ProjectStatus)
                .HasMaxLength(20)
                .HasDefaultValue("Pending")
                .HasColumnName("Project_Status");
            entity.Property(e => e.ProjectTitle)
                .HasMaxLength(200)
                .HasColumnName("Project_Title");

            entity.HasOne(d => d.Client).WithMany(p => p.Projects)
                .HasForeignKey(d => d.ClientId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Project_Client");

            entity.HasMany(d => d.Services).WithMany(p => p.Projects)
                .UsingEntity<Dictionary<string, object>>(
                    "ProjectService",
                    r => r.HasOne<AiService>().WithMany()
                        .HasForeignKey("ServiceId")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK_Service_Project"),
                    l => l.HasOne<Project>().WithMany()
                        .HasForeignKey("ProjectId")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK_Project_Service"),
                    j =>
                    {
                        j.HasKey("ProjectId", "ServiceId");
                        j.ToTable("Project_Service");
                        j.IndexerProperty<int>("ProjectId").HasColumnName("Project_ID");
                        j.IndexerProperty<int>("ServiceId").HasColumnName("Service_ID");
                    });

            entity.HasMany(d => d.Skills).WithMany(p => p.Projects)
                .UsingEntity<Dictionary<string, object>>(
                    "ProjectRequiredSkill",
                    r => r.HasOne<AiSkill>().WithMany()
                        .HasForeignKey("SkillId")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK_Skill_Project"),
                    l => l.HasOne<Project>().WithMany()
                        .HasForeignKey("ProjectId")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK_Project_Skill"),
                    j =>
                    {
                        j.HasKey("ProjectId", "SkillId").HasName("PK_Project_Skill");
                        j.ToTable("Project_Required_Skill");
                        j.IndexerProperty<int>("ProjectId").HasColumnName("Project_ID");
                        j.IndexerProperty<int>("SkillId").HasColumnName("Skill_ID");
                    });
        });

        modelBuilder.Entity<ProjectAssignment>(entity =>
        {
            entity.HasKey(e => new { e.ProjectId, e.FreelancerId }).HasName("PK__Project___0597782D98A68C1E");

            entity.ToTable("Project_Assignment", tb => tb.HasTrigger("trg_assignment_after_delete"));

            entity.Property(e => e.ProjectId).HasColumnName("Project_ID");
            entity.Property(e => e.FreelancerId).HasColumnName("Freelancer_ID");
            entity.Property(e => e.AssignedDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnName("Assigned_Date");
            entity.Property(e => e.AssignmentStatus)
                .HasMaxLength(50)
                .HasColumnName("Assignment_Status");
            entity.Property(e => e.Price).HasColumnType("decimal(10, 2)");

            entity.HasOne(d => d.Freelancer).WithMany(p => p.ProjectAssignments)
                .HasForeignKey(d => d.FreelancerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Assignment_Freelancer");

            entity.HasOne(d => d.Project).WithMany(p => p.ProjectAssignments)
                .HasForeignKey(d => d.ProjectId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Assignment_Project");
        });

        modelBuilder.Entity<Proposal>(entity =>
        {
            entity.HasKey(e => e.ProposalId).HasName("PK__Proposal__C9D0461FC020942D");

            entity.ToTable("Proposal", tb => tb.HasTrigger("trg_CreateAssignmentOnProposalAcceptance"));

            entity.Property(e => e.ProposalId).HasColumnName("Proposal_ID");
            entity.Property(e => e.FreelancerId).HasColumnName("Freelancer_ID");
            entity.Property(e => e.ProjectId).HasColumnName("Project_ID");
            entity.Property(e => e.ProposalDate).HasColumnName("Proposal_Date");
            entity.Property(e => e.ProposalDescription)
                .IsUnicode(false)
                .HasColumnName("Proposal_Description");
            entity.Property(e => e.ProposalFile).HasColumnName("Proposal_File");
            entity.Property(e => e.ProposalStatus)
                .HasMaxLength(20)
                .HasDefaultValue("Pending", "DF_Proposal_Status")
                .HasColumnName("Proposal_Status");

            entity.HasOne(d => d.Freelancer).WithMany(p => p.Proposals)
                .HasForeignKey(d => d.FreelancerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Proposal_Freelancer");

            entity.HasOne(d => d.Project)
                .WithMany()
                .HasForeignKey(d => d.ProjectId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<Review>(entity =>
        {
            entity.HasKey(e => e.ReviewId).HasName("PK__Review__F85DA7EB9CB42E4C");

            entity.ToTable("Review");

            entity.Property(e => e.ReviewId).HasColumnName("Review_ID");
            entity.Property(e => e.ReceiverId).HasColumnName("Receiver_ID");
            entity.Property(e => e.Review1).HasColumnName("Review");
            entity.Property(e => e.ReviewRating)
                .HasColumnType("decimal(2, 1)")
                .HasColumnName("Review_Rating");
            entity.Property(e => e.SenderId).HasColumnName("Sender_ID");

            entity.HasOne(d => d.Receiver).WithMany(p => p.ReviewReceivers)
                .HasForeignKey(d => d.ReceiverId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Review_Receiver");

            entity.HasOne(d => d.Sender).WithMany(p => p.ReviewSenders)
                .HasForeignKey(d => d.SenderId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Review_Sender");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.UserId).HasName("PK__User__206D9190D3F6C7B9");

            entity.ToTable("User");

            entity.HasIndex(e => e.Username, "UQ__User__536C85E4275F1D59").IsUnique();

            entity.HasIndex(e => e.Email, "UQ__User__A9D10534E97B13A9").IsUnique();

            entity.Property(e => e.UserId).HasColumnName("User_ID");
            entity.Property(e => e.ContactNum)
                .HasMaxLength(20)
                .HasColumnName("Contact_Num");
            entity.Property(e => e.Email).HasMaxLength(100);
            entity.Property(e => e.Firstname).HasMaxLength(50);
            entity.Property(e => e.Lastname).HasMaxLength(50);
            entity.Property(e => e.Password).HasMaxLength(255);
            entity.Property(e => e.UserType)
                .HasMaxLength(20)
                .HasColumnName("User_Type");
            entity.Property(e => e.Username).HasMaxLength(50);
            entity.Property(e => e.IsActive)
    .HasColumnName("IsActive")
    .HasDefaultValue(true)
    .IsRequired();
        });

        modelBuilder.Entity<ProjectRequiredSkill>(entity =>
        {
            entity.HasKey(e => new { e.ProjectId, e.SkillId })
                .HasName("PK_Project_Skill");

            entity.HasOne(e => e.Project)
                .WithMany()
                .HasForeignKey(e => e.ProjectId)
                .HasConstraintName("FK_Project_Skill");

            entity.HasOne(e => e.Skill)
                .WithMany()
                .HasForeignKey(e => e.SkillId)
                .HasConstraintName("FK_Skill_Project");
        });

        modelBuilder.Entity<ProjectService>(entity =>
        {
            entity.HasKey(e => new { e.ProjectId, e.ServiceId })
                .HasName("PK_Project_Service");

            entity.HasOne(e => e.Project)
                .WithMany()
                .HasForeignKey(e => e.ProjectId)
                .HasConstraintName("FK_Project_Service");

            entity.HasOne(e => e.Service)
                .WithMany()
                .HasForeignKey(e => e.ServiceId)
                .HasConstraintName("FK_Service_Project");
        });

        modelBuilder.Entity<VwProjectAssignment>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_ProjectAssignment");

            entity.Property(e => e.AssignedDate).HasColumnName("Assigned_Date");
            entity.Property(e => e.ClientName)
                .HasMaxLength(101)
                .HasColumnName("Client_Name");
            entity.Property(e => e.FreelancerName)
                .HasMaxLength(101)
                .HasColumnName("Freelancer_Name");
            entity.Property(e => e.Price).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.ProjectTitle)
                .HasMaxLength(200)
                .HasColumnName("Project_Title");
        });

        modelBuilder.Entity<VwUser>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_User");

            entity.Property(e => e.ContactNum)
                .HasMaxLength(20)
                .HasColumnName("Contact_Num");
            entity.Property(e => e.Email).HasMaxLength(100);
            entity.Property(e => e.Name).HasMaxLength(101);
            entity.Property(e => e.Role).HasMaxLength(20);
            entity.Property(e => e.Username).HasMaxLength(50);

        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
