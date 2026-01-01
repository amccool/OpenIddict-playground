using IdentityBroker.Server.Data.Entities;
using IdentityBroker.Server.Services;
using Microsoft.EntityFrameworkCore;

namespace IdentityBroker.Server.Data;

public class ApplicationDbContext : DbContext
{
    private readonly ITenantContext? _tenantContext;

    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        ITenantContext? tenantContext = null)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    // Application entities
    public DbSet<Tenant> Tenants { get; set; } = null!;
    public DbSet<User> Users { get; set; } = null!;
    public DbSet<UserTenant> UserTenants { get; set; } = null!;
    public DbSet<TenantIdpConfiguration> TenantIdpConfigurations { get; set; } = null!;
    public DbSet<ClaimMapping> ClaimMappings { get; set; } = null!;
    public DbSet<ClaimTransformationRule> ClaimTransformationRules { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure composite key for UserTenant
        modelBuilder.Entity<UserTenant>()
            .HasKey(ut => new { ut.UserId, ut.TenantId });

        // Configure relationships
        modelBuilder.Entity<UserTenant>()
            .HasOne(ut => ut.User)
            .WithMany(u => u.UserTenants)
            .HasForeignKey(ut => ut.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<UserTenant>()
            .HasOne(ut => ut.Tenant)
            .WithMany(t => t.UserTenants)
            .HasForeignKey(ut => ut.TenantId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TenantIdpConfiguration>()
            .HasOne(c => c.Tenant)
            .WithMany(t => t.IdpConfigurations)
            .HasForeignKey(c => c.TenantId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ClaimMapping>()
            .HasOne(m => m.Tenant)
            .WithMany(t => t.ClaimMappings)
            .HasForeignKey(m => m.TenantId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ClaimTransformationRule>()
            .HasOne(r => r.Tenant)
            .WithMany(t => t.TransformationRules)
            .HasForeignKey(r => r.TenantId)
            .OnDelete(DeleteBehavior.Cascade);

        // Indexes for performance
        modelBuilder.Entity<Tenant>()
            .HasIndex(t => t.Subdomain)
            .IsUnique();

        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<TenantIdpConfiguration>()
            .HasIndex(c => new { c.TenantId, c.Name });

        modelBuilder.Entity<UserTenant>()
            .HasIndex(ut => new { ut.TenantId, ut.ExternalUserId });

        // Global query filters for tenant isolation
        // Only apply filters when a tenant context is available
        // This allows migrations and seeding to work without tenant context
        if (_tenantContext != null)
        {
            modelBuilder.Entity<TenantIdpConfiguration>()
                .HasQueryFilter(e => _tenantContext.CurrentTenantId == null || e.TenantId == _tenantContext.CurrentTenantId);

            modelBuilder.Entity<ClaimMapping>()
                .HasQueryFilter(e => _tenantContext.CurrentTenantId == null || e.TenantId == _tenantContext.CurrentTenantId);

            modelBuilder.Entity<ClaimTransformationRule>()
                .HasQueryFilter(e => _tenantContext.CurrentTenantId == null || e.TenantId == _tenantContext.CurrentTenantId);
        }

        // OpenIddict configuration
        modelBuilder.UseOpenIddict();
    }
}
