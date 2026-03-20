using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Syrinxia.Api.Domain;

namespace Syrinxia.Api.Infrastructure.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<AudioFile> AudioFiles => Set<AudioFile>();
    public DbSet<Job> Jobs => Set<Job>();
    public DbSet<JobEvent> JobEvents => Set<JobEvent>();
    public DbSet<AnalyticsSnapshot> AnalyticsSnapshots => Set<AnalyticsSnapshot>();
    public DbSet<DeadLetterMessage> DeadLetterMessages => Set<DeadLetterMessage>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // Identity tables first

        // Map Identity tables to snake_case names
        builder.Entity<ApplicationUser>().ToTable("users");
        builder.Entity<IdentityRole<Guid>>(e =>
        {
            e.ToTable("roles");
            e.Property(r => r.Id).HasColumnName("id");
            e.Property(r => r.Name).HasColumnName("name");
            e.Property(r => r.NormalizedName).HasColumnName("normalized_name");
            e.Property(r => r.ConcurrencyStamp).HasColumnName("concurrency_stamp");
        });
        builder.Entity<IdentityUserRole<Guid>>(e =>
        {
            e.ToTable("user_roles");
            e.Property(r => r.UserId).HasColumnName("user_id");
            e.Property(r => r.RoleId).HasColumnName("role_id");
        });
        builder.Entity<IdentityUserClaim<Guid>>(e =>
        {
            e.ToTable("user_claims");
            e.Property(r => r.Id).HasColumnName("id");
            e.Property(r => r.UserId).HasColumnName("user_id");
            e.Property(r => r.ClaimType).HasColumnName("claim_type");
            e.Property(r => r.ClaimValue).HasColumnName("claim_value");
        });
        builder.Entity<IdentityUserLogin<Guid>>(e =>
        {
            e.ToTable("user_logins");
            e.Property(r => r.LoginProvider).HasColumnName("login_provider");
            e.Property(r => r.ProviderKey).HasColumnName("provider_key");
            e.Property(r => r.ProviderDisplayName).HasColumnName("provider_display_name");
            e.Property(r => r.UserId).HasColumnName("user_id");
        });
        builder.Entity<IdentityUserToken<Guid>>(e =>
        {
            e.ToTable("user_tokens");
            e.Property(r => r.UserId).HasColumnName("user_id");
            e.Property(r => r.LoginProvider).HasColumnName("login_provider");
            e.Property(r => r.Name).HasColumnName("name");
            e.Property(r => r.Value).HasColumnName("value");
        });
        builder.Entity<IdentityRoleClaim<Guid>>(e =>
        {
            e.ToTable("role_claims");
            e.Property(r => r.Id).HasColumnName("id");
            e.Property(r => r.RoleId).HasColumnName("role_id");
            e.Property(r => r.ClaimType).HasColumnName("claim_type");
            e.Property(r => r.ClaimValue).HasColumnName("claim_value");
        });

        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
