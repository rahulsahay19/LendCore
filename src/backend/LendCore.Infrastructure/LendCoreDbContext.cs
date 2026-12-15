using Microsoft.EntityFrameworkCore;

namespace LendCore.Infrastructure;

public sealed class LendCoreDbContext(DbContextOptions<LendCoreDbContext> options) : DbContext(options)
{
    public DbSet<FacilityEntity> Facilities => Set<FacilityEntity>();
    public DbSet<DrawdownEntity> Drawdowns => Set<DrawdownEntity>();
    public DbSet<ApprovalEntity> Approvals => Set<ApprovalEntity>();
    public DbSet<AuditEntity> AuditEvents => Set<AuditEntity>();
    public DbSet<OutboxEntity> Outbox => Set<OutboxEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<FacilityEntity>(entity =>
        {
            entity.ToTable("facilities");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.TenantCode, x.Id }).IsUnique();
            entity.Property(x => x.Limit).HasPrecision(18, 2);
            entity.Property(x => x.Available).HasPrecision(18, 2);
            entity.Property(x => x.ConcurrencyStamp).IsConcurrencyToken();
        });

        modelBuilder.Entity<DrawdownEntity>(entity =>
        {
            entity.ToTable("drawdowns");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.TenantCode, x.Id }).IsUnique();
            entity.HasIndex(x => new { x.TenantCode, x.IdempotencyKey }).IsUnique();
            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.Property(x => x.BaseFee).HasPrecision(18, 2);
            entity.Property(x => x.PricingAdjustment).HasPrecision(18, 2);
            entity.Property(x => x.FinalFee).HasPrecision(18, 2);
            entity.Property(x => x.ConcurrencyStamp).IsConcurrencyToken();
        });

        modelBuilder.Entity<ApprovalEntity>(entity =>
        {
            entity.ToTable("approvals");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.TenantCode, x.DrawdownId, x.ApproverId }).IsUnique();
        });

        modelBuilder.Entity<AuditEntity>(entity =>
        {
            entity.ToTable("audit_events");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.TenantCode, x.CreatedAt });
        });

        modelBuilder.Entity<OutboxEntity>(entity =>
        {
            entity.ToTable("outbox");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.TenantCode, x.DrawdownId }).IsUnique();
        });
    }
}

public sealed class FacilityEntity
{
    public Guid Id { get; set; }
    public required string TenantCode { get; set; }
    public required string Name { get; set; }
    public required string Currency { get; set; }
    public decimal Limit { get; set; }
    public decimal Available { get; set; }
    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();
}

public sealed class DrawdownEntity
{
    public Guid Id { get; set; }
    public required string TenantCode { get; set; }
    public Guid FacilityId { get; set; }
    public decimal Amount { get; set; }
    public required string Currency { get; set; }
    public required string CustomFieldsJson { get; set; }
    public decimal BaseFee { get; set; }
    public decimal PricingAdjustment { get; set; }
    public decimal FinalFee { get; set; }
    public int RequiredApprovals { get; set; }
    public required string ApprovalPolicy { get; set; }
    public required string IntegrationRoute { get; set; }
    public required string ConfigurationVersion { get; set; }
    public required string Status { get; set; }
    public required string IdempotencyKey { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? PostedAt { get; set; }
    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();
}

public sealed class ApprovalEntity
{
    public Guid Id { get; set; }
    public required string TenantCode { get; set; }
    public Guid DrawdownId { get; set; }
    public required string ApproverId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class AuditEntity
{
    public Guid Id { get; set; }
    public required string TenantCode { get; set; }
    public required string EventType { get; set; }
    public Guid? DrawdownId { get; set; }
    public required string ActorId { get; set; }
    public required string Details { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class OutboxEntity
{
    public Guid Id { get; set; }
    public required string TenantCode { get; set; }
    public Guid DrawdownId { get; set; }
    public required string Route { get; set; }
    public required string PayloadJson { get; set; }
    public required string Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? DispatchedAt { get; set; }
}

