using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SporAkademi.Application.Tenancy;
using SporAkademi.Domain.SharedKernel;
using SporAkademi.Domain.Tenancy;
using SporAkademi.Infrastructure.Persistence;

namespace SporAkademi.Infrastructure.Tenancy;

/// <summary>
/// <c>tenancy.plans</c> (S-02): the SaaS plan catalog. No school owns a plan; every scope reads the catalog and only
/// work without a school (the Platform Admin) writes it (DEC-731).
/// </summary>
internal sealed class PlanConfiguration : IEntityTypeConfiguration<Plan>
{
    public const string Table = "plans";
    public const string CodeIndex = "ix_plans_code";

    /// <summary>At most one default plan (DEC-724); a concurrent second default fails the save as a conflict.</summary>
    public const string DefaultIndex = "ix_plans_is_default";

    public void Configure(EntityTypeBuilder<Plan> builder)
    {
        builder.ToTable(Table, Schemas.Tenancy, t =>
        {
            t.HasCheckConstraint("ck_plans_trial_days", $"trial_days BETWEEN 0 AND {Plan.MaxTrialDays}");
            t.HasCheckConstraint("ck_plans_base_price", "base_price_amount >= 0");
        });
        builder.HasKey(p => p.Id);
        builder.HasIndex(p => p.Code).IsUnique().HasDatabaseName(CodeIndex);
        builder.HasIndex(p => p.IsDefault).IsUnique().HasFilter("is_default").HasDatabaseName(DefaultIndex);
        builder.Property(p => p.Name).HasMaxLength(Plan.NameMaxLength);
        builder.Property(p => p.Description).HasMaxLength(Plan.DescriptionMaxLength);
        builder.Property(p => p.BillingPeriod).HasConversion<string>().HasMaxLength(16);
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(16);

        builder.ComplexProperty(p => p.BasePrice, money =>
        {
            money.Property(m => m.Amount).HasColumnName("base_price_amount").HasPrecision(12, 2);
            money.Property(m => m.Currency).HasColumnName("base_price_currency").HasMaxLength(3);
        });
        builder.ComplexProperty(p => p.Limits, limits =>
        {
            limits.Property(l => l.Students).HasColumnName("limit_students");
            limits.Property(l => l.Coaches).HasColumnName("limit_coaches");
            limits.Property(l => l.Groups).HasColumnName("limit_groups");
            limits.Property(l => l.StorageMb).HasColumnName("limit_storage_mb");
        });

        // The tiers are part of the plan, always loaded and replaced as a whole: one jsonb column (like DEC-140).
        builder.Ignore(p => p.Tiers);
        builder.ComplexCollection<List<PlanTier>, PlanTier>(Plan.TiersField, tiers => tiers.ToJson("tiers"));

        builder.Property(p => p.Features).HasMaxLength(FeatureCatalog.KeyMaxLength);
        builder.Ignore(p => p.DomainEvents);
    }
}

internal sealed class PlanRepository(AppDbContext dbContext) : IPlanRepository
{
    public Task<bool> CodeExistsAsync(Slug code, CancellationToken cancellationToken) =>
        dbContext.Set<Plan>().AnyAsync(p => p.Code == code, cancellationToken);

    public void Add(Plan plan) => dbContext.Add(plan);

    public Task<Plan?> GetAsync(PlanId id, CancellationToken cancellationToken) =>
        dbContext.Set<Plan>().SingleOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<Plan?> FindAsync(PlanId id, CancellationToken cancellationToken) =>
        dbContext.Set<Plan>().AsNoTracking().SingleOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Plan>> GetDefaultsAsync(PlanId? except, CancellationToken cancellationToken) =>
        await dbContext.Set<Plan>().Where(p => p.IsDefault && (except == null || p.Id != except)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Plan>> ListAsync(CancellationToken cancellationToken) =>
        await dbContext.Set<Plan>().AsNoTracking()
            .OrderBy(p => p.Status == PlanStatus.Archived)
            .ThenBy(p => p.Name)
            .ToListAsync(cancellationToken);
}
