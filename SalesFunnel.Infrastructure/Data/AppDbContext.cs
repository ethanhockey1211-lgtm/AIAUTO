using Microsoft.EntityFrameworkCore;
using SalesFunnel.Core.Entities;

namespace SalesFunnel.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Lead> Leads => Set<Lead>();
    public DbSet<Campaign> Campaigns => Set<Campaign>();
    public DbSet<SequenceStep> SequenceSteps => Set<SequenceStep>();
    public DbSet<LeadActivity> LeadActivities => Set<LeadActivity>();
    public DbSet<Appointment> Appointments => Set<Appointment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Lead>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Email).IsUnique();
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.NextFollowUpAt);
            entity.HasOne(e => e.Campaign)
                  .WithMany(c => c.Leads)
                  .HasForeignKey(e => e.CampaignId)
                  .IsRequired(false);
        });

        modelBuilder.Entity<Campaign>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasMany(e => e.SequenceSteps)
                  .WithOne(s => s.Campaign)
                  .HasForeignKey(s => s.CampaignId);
        });

        modelBuilder.Entity<SequenceStep>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.CampaignId, e.StepOrder }).IsUnique();
        });

        modelBuilder.Entity<LeadActivity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.LeadId);
            entity.HasOne(e => e.Lead)
                  .WithMany(l => l.Activities)
                  .HasForeignKey(e => e.LeadId);
        });

        modelBuilder.Entity<Appointment>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.LeadId);
            entity.HasOne(e => e.Lead)
                  .WithMany(l => l.Appointments)
                  .HasForeignKey(e => e.LeadId);
        });
    }
}
