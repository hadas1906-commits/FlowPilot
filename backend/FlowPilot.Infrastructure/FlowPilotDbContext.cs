using FlowPilot.Domain;
using Microsoft.EntityFrameworkCore;

namespace FlowPilot.Infrastructure;

public sealed class FlowPilotDbContext(DbContextOptions<FlowPilotDbContext> options) : DbContext(options)
{
    public DbSet<WorkflowDefinition> Workflows => Set<WorkflowDefinition>();
    public DbSet<BusinessRequest> Requests => Set<BusinessRequest>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<WorkflowDefinition>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(120).IsRequired();
            entity.Property(x => x.TriggerType).HasMaxLength(80).IsRequired();
            entity.Property(x => x.ConditionField).HasMaxLength(80).IsRequired();
            entity.Property(x => x.ConditionOperator).HasMaxLength(80).IsRequired();
            entity.Property(x => x.ConditionValue).HasMaxLength(250).IsRequired();
            entity.Property(x => x.ActionType).HasMaxLength(80).IsRequired();
        });

        modelBuilder.Entity<BusinessRequest>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.CustomerName).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Amount).HasPrecision(14, 2);
            entity.Property(x => x.Status).HasMaxLength(50).IsRequired();
        });

        modelBuilder.Entity<TaskItem>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Title).HasMaxLength(240).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(50).IsRequired();
            entity.HasIndex(x => x.RequestId);
        });

        modelBuilder.Entity<AuditEntry>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Stage).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Message).HasMaxLength(1000).IsRequired();
            entity.HasIndex(x => x.CreatedAtUtc);
        });
    }
}
