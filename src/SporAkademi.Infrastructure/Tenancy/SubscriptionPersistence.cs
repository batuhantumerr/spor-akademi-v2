using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.Extensions.Options;
using SporAkademi.Application.Tenancy;
using SporAkademi.Domain.Tenancy;
using SporAkademi.Infrastructure.Persistence;

namespace SporAkademi.Infrastructure.Tenancy;

/// <summary>
/// <c>tenancy.subscriptions</c> (S-03, DEC-731): one row per school. A platform table: the school reads its own row,
/// only work without a school (the Platform Admin, the nightly job) writes.
/// </summary>
internal sealed class SubscriptionConfiguration : IEntityTypeConfiguration<Subscription>
{
    public const string SchoolIndex = "ix_subscriptions_tenant_id";

    public void Configure(EntityTypeBuilder<Subscription> builder)
    {
        builder.ToTable("subscriptions", Schemas.Tenancy, t =>
            t.HasCheckConstraint("ck_subscriptions_period", "period_start IS NULL OR period_end >= period_start"));
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.HasAlternateKey(s => new { s.TenantId, s.Id }).HasName("ak_subscriptions_tenant_id_id");
        builder.HasIndex(s => s.TenantId).IsUnique().HasDatabaseName(SchoolIndex);
        builder.HasOne<School>().WithMany().HasForeignKey(s => s.TenantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Plan>().WithMany().HasForeignKey(s => s.PlanId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(s => s.Phase).HasConversion<string>().HasMaxLength(16);
        builder.Property(s => s.SuspensionReason).HasMaxLength(Subscription.ReasonMaxLength);
        builder.Property(s => s.CustomPrice).HasPrecision(12, 2);
        // Null keeps the plan's limits; a value (whose own empty fields are unlimited) replaces them (DEC-729). Columns
        // could not tell "no own limits" from "own limits, all unlimited", so the value is one jsonb column.
        builder.ComplexProperty(s => s.CustomLimits, limits => limits.ToJson("custom_limits"));

        builder.Ignore(s => s.Charges);
        builder.HasMany<SubscriptionCharge>(Subscription.ChargesField).WithOne()
            .HasForeignKey(c => new { c.TenantId, c.SubscriptionId })
            .HasPrincipalKey(s => new { s.TenantId, s.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(Subscription.ChargesField).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(s => s.Status);
        builder.Ignore(s => s.CoveredUntil);
        builder.Ignore(s => s.EarliestOpenDue);
        builder.Ignore(s => s.DomainEvents);
    }
}

/// <summary><c>tenancy.subscription_charges</c> (S-03): the charge of each period, kept for good (DEC-731).</summary>
internal sealed class SubscriptionChargeConfiguration : IEntityTypeConfiguration<SubscriptionCharge>
{
    public void Configure(EntityTypeBuilder<SubscriptionCharge> builder)
    {
        builder.ToTable("subscription_charges", Schemas.Tenancy, t =>
        {
            t.HasCheckConstraint("ck_subscription_charges_period", "period_end >= period_start");
            t.HasCheckConstraint("ck_subscription_charges_amount", "amount >= 0");
        });
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.HasAlternateKey(c => new { c.TenantId, c.Id }).HasName("ak_subscription_charges_tenant_id_id");
        builder.HasIndex(c => new { c.TenantId, c.SubscriptionId, c.PeriodStart });
        builder.HasOne<Plan>().WithMany().HasForeignKey(c => c.PlanId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(c => c.PlanName).HasMaxLength(Plan.NameMaxLength);
        builder.Property(c => c.VoidReason).HasMaxLength(Subscription.ReasonMaxLength);
        builder.ComplexProperty(c => c.Amount, MoneyMapping.Configure);

        builder.Ignore(c => c.Payments);
        builder.HasMany<SubscriptionPayment>(SubscriptionCharge.PaymentsField).WithOne()
            .HasForeignKey(p => new { p.TenantId, p.ChargeId })
            .HasPrincipalKey(c => new { c.TenantId, c.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(SubscriptionCharge.PaymentsField).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(c => c.IsVoided);
        builder.Ignore(c => c.Paid);
        builder.Ignore(c => c.Balance);
        builder.Ignore(c => c.IsOpen);
    }
}

/// <summary><c>tenancy.subscription_payments</c> (S-03, DEC-720): manual payments, voided but never deleted.</summary>
internal sealed class SubscriptionPaymentConfiguration : IEntityTypeConfiguration<SubscriptionPayment>
{
    public void Configure(EntityTypeBuilder<SubscriptionPayment> builder)
    {
        builder.ToTable("subscription_payments", Schemas.Tenancy, t => t.HasCheckConstraint("ck_subscription_payments_amount", "amount > 0"));
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.HasIndex(p => new { p.TenantId, p.ChargeId });
        builder.Property(p => p.Method).HasConversion<string>().HasMaxLength(16);
        builder.Property(p => p.Reference).HasMaxLength(SubscriptionPayment.ReferenceMaxLength);
        builder.Property(p => p.Note).HasMaxLength(SubscriptionPayment.NoteMaxLength);
        builder.Property(p => p.VoidReason).HasMaxLength(Subscription.ReasonMaxLength);
        builder.ComplexProperty(p => p.Amount, MoneyMapping.Configure);
        builder.Ignore(p => p.IsVoided);
    }
}

internal sealed class SubscriptionRepository(AppDbContext dbContext) : ISubscriptionRepository
{
    public Task<Subscription?> GetAsync(SchoolId school, CancellationToken cancellationToken) =>
        dbContext.Set<Subscription>()
            .Include(Subscription.ChargesField)
            .Include($"{Subscription.ChargesField}.{SubscriptionCharge.PaymentsField}")
            .AsSplitQuery()
            .SingleOrDefaultAsync(s => s.TenantId == school, cancellationToken);

    public Task<bool> ExistsAsync(SchoolId school, CancellationToken cancellationToken) =>
        dbContext.Set<Subscription>().AnyAsync(s => s.TenantId == school, cancellationToken);

    public void Add(Subscription subscription) => dbContext.Add(subscription);

    public async Task<IReadOnlyList<Subscription>> ListAsync(IReadOnlyCollection<SchoolId>? schools, CancellationToken cancellationToken)
    {
        var query = dbContext.Set<Subscription>().AsNoTracking()
            .Include(Subscription.ChargesField)
            .Include($"{Subscription.ChargesField}.{SubscriptionCharge.PaymentsField}")
            .AsSplitQuery();
        if (schools is not null)
        {
            var ids = schools.ToList();
            query = query.Where(s => ids.Contains(s.TenantId));
        }

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SchoolId>> ListSchoolsAsync(CancellationToken cancellationToken) =>
        await dbContext.Set<Subscription>().AsNoTracking().OrderBy(s => s.TenantId).Select(s => s.TenantId).ToListAsync(cancellationToken);
}

/// <summary>
/// Reads <c>tenancy.school_usage</c> (S-03, DEC-718): a function owned by the migrator that counts each school's rows
/// across the school tables and returns counts only, so the Platform Admin's scope (which school tables do not open,
/// DEC-525) can price and show usage. Like DEC-523, the only reads across schools are such narrow functions.
/// </summary>
internal sealed class SchoolUsageReader(AppDbContext dbContext) : ISchoolUsageReader
{
    public async Task<SchoolUsage> ForSchoolAsync(SchoolId school, CancellationToken cancellationToken)
    {
        var rows = await dbContext.Database
            .SqlQuery<UsageRow>($"SELECT * FROM tenancy.school_usage({school.Value})")
            .ToListAsync(cancellationToken);
        return rows.Count == 0 ? SchoolUsage.None : rows[0].ToUsage();
    }

    public async Task<IReadOnlyDictionary<SchoolId, SchoolUsage>> AllAsync(CancellationToken cancellationToken)
    {
        var rows = await dbContext.Database
            .SqlQuery<UsageRow>($"SELECT * FROM tenancy.school_usage(NULL)")
            .ToListAsync(cancellationToken);
        return rows.ToDictionary(r => SchoolId.From(r.SchoolId), r => r.ToUsage());
    }

    // Column names of the function's result (snake_case, as the context's naming convention expects).
    private sealed record UsageRow(Guid SchoolId, int ActiveStudents, int ActiveCoaches, int ActiveGroups, long StorageBytes)
    {
        public SchoolUsage ToUsage() => new(ActiveStudents, ActiveCoaches, ActiveGroups, StorageBytes);
    }
}

/// <summary>The <c>Subscriptions</c> configuration section (DEC-715).</summary>
internal sealed class SubscriptionOptions
{
    public const string Section = "Subscriptions";

    public int GraceDays { get; set; } = 7;
}

internal sealed class ConfiguredSubscriptionSettings(IOptions<SubscriptionOptions> options) : ISubscriptionSettings
{
    public int GraceDays => options.Value.GraceDays;
}
