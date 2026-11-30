using SporAkademi.Domain.SharedKernel;

namespace SporAkademi.Domain.Tenancy;

public readonly record struct PlanId(Guid Value) : IEntityId<PlanId>
{
    public static PlanId From(Guid value) => new(value);
}

/// <summary>How often a school pays for its plan (DEC-712).</summary>
public enum BillingPeriod
{
    Monthly,
    Yearly,
}

public enum PlanStatus
{
    Active,

    /// <summary>Cannot be given to a school any more; schools that already have it keep it (DEC-712).</summary>
    Archived,
}

/// <summary>
/// One student volume tier of a plan (DEC-710, DEC-713): a school whose active students are at most
/// <see cref="UpToStudents"/> pays <see cref="Price"/> on top of the base price. The last tier has no upper bound.
/// </summary>
public sealed record PlanTier
{
    private PlanTier(int? upToStudents, decimal price)
    {
        UpToStudents = upToStudents;
        Price = price;
    }

    // For EF Core materialization only (records have a copy constructor EF cannot bind).
    private PlanTier()
    {
    }

    /// <summary>Inclusive upper bound of active students; <c>null</c> for the last, unbounded tier.</summary>
    public int? UpToStudents { get; private init; }

    /// <summary>A TRY amount with at most two decimals (jsonb holds a plain number, see <see cref="Money"/>).</summary>
    public decimal Price { get; private init; }

    public static Result<PlanTier> Create(int? upToStudents, Money price)
    {
        ArgumentNullException.ThrowIfNull(price);
        return upToStudents is < 1
            ? Result.Failure<PlanTier>(PlanErrors.InvalidTiers)
            : Result.Success(new PlanTier(upToStudents, price.Amount));
    }

    public Money PriceMoney => Money.Try(Price);
}

/// <summary>
/// What a school may hold under a plan (DEC-712); <c>null</c> means unlimited. Also the shape of a school's own
/// limits when the Platform Admin sets them apart from its plan (DEC-718).
/// </summary>
public sealed record PlanLimits
{
    public const int MaxValue = 1_000_000;

    public static readonly PlanLimits Unlimited = new(null, null, null, null);

    private PlanLimits(int? students, int? coaches, int? groups, int? storageMb)
    {
        Students = students;
        Coaches = coaches;
        Groups = groups;
        StorageMb = storageMb;
    }

    // For EF Core materialization only.
    private PlanLimits()
    {
    }

    public int? Students { get; private init; }

    public int? Coaches { get; private init; }

    public int? Groups { get; private init; }

    /// <summary>Total size of student documents, in megabytes.</summary>
    public int? StorageMb { get; private init; }

    public static Result<PlanLimits> Create(int? students, int? coaches, int? groups, int? storageMb) =>
        new[] { students, coaches, groups, storageMb }.Any(v => v is < 1 or > MaxValue)
            ? Result.Failure<PlanLimits>(PlanErrors.InvalidLimits)
            : Result.Success(new PlanLimits(students, coaches, groups, storageMb));
}

/// <summary>Everything the Platform Admin enters for a plan; validated by <see cref="Plan.Create"/> and <see cref="Plan.Update"/>.</summary>
public sealed record PlanDefinition(
    string Name,
    string? Description,
    BillingPeriod BillingPeriod,
    Money BasePrice,
    IReadOnlyList<PlanTier> Tiers,
    PlanLimits Limits,
    IReadOnlyCollection<string> Features,
    int TrialDays);

/// <summary>
/// A SaaS plan a school subscribes to (S-02, DEC-712): a base price plus the price of the student volume tier the school
/// falls in, its limits and the features it includes. A platform-level record: no school owns it.
/// </summary>
public sealed class Plan : AggregateRoot<PlanId>
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;
    public const int MaxTiers = 10;
    public const int MaxTrialDays = 90;
    public const int DefaultTrialDays = 14;

    /// <summary>The backing field of <see cref="Tiers"/>, mapped by EF as a jsonb collection.</summary>
    public const string TiersField = nameof(_tiers);

    private List<PlanTier> _tiers = [];

    private Plan(PlanId id, Slug code)
        : base(id)
    {
        Code = code;
        Name = null!;
        BasePrice = null!;
        Limits = null!;
        Features = [];
        Status = PlanStatus.Active;
    }

    // For EF Core materialization only.
    private Plan()
        : base(default)
    {
        Code = null!;
        Name = null!;
        BasePrice = null!;
        Limits = null!;
        Features = [];
    }

    /// <summary>Stable short name, e.g. <c>standart</c>; does not change after creation.</summary>
    public Slug Code { get; private set; }

    public string Name { get; private set; }

    public string? Description { get; private set; }

    public BillingPeriod BillingPeriod { get; private set; }

    public Money BasePrice { get; private set; }

    public IReadOnlyList<PlanTier> Tiers => _tiers;

    public PlanLimits Limits { get; private set; }

    /// <summary>Keys of <see cref="FeatureCatalog"/> the plan includes (DEC-719), in catalog order.</summary>
    public string[] Features { get; private set; }

    public int TrialDays { get; private set; }

    /// <summary>The plan a new school gets when the Platform Admin picks none (DEC-724); at most one plan.</summary>
    public bool IsDefault { get; private set; }

    public PlanStatus Status { get; private set; }

    public static Result<Plan> Create(Slug code, PlanDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(code);
        var plan = new Plan(EntityId.New<PlanId>(), code);
        var applied = plan.Apply(definition);
        return applied.IsSuccess ? Result.Success(plan) : Result.Failure<Plan>(applied.Error);
    }

    /// <summary>Changes the plan for the future only: charges already issued keep their amounts (DEC-712).</summary>
    public Result Update(PlanDefinition definition) => Apply(definition);

    /// <summary>An archived plan is no longer the default.</summary>
    public void Archive()
    {
        Status = PlanStatus.Archived;
        IsDefault = false;
    }

    public void Restore() => Status = PlanStatus.Active;

    public Result MakeDefault()
    {
        if (Status == PlanStatus.Archived)
        {
            return Result.Failure(PlanErrors.Archived);
        }

        IsDefault = true;
        return Result.Success();
    }

    public void ClearDefault() => IsDefault = false;

    /// <summary>The tier whose bound holds <paramref name="activeStudents"/>; the last tier holds everything above.</summary>
    public PlanTier TierFor(int activeStudents) =>
        _tiers.FirstOrDefault(t => t.UpToStudents is { } upTo && activeStudents <= upTo) ?? _tiers[^1];

    /// <summary>The price of one period for a school with <paramref name="activeStudents"/> (DEC-713).</summary>
    public Money PriceFor(int activeStudents) => BasePrice.Add(TierFor(activeStudents).PriceMoney);

    public bool Includes(string featureKey) => Features.Contains(featureKey, StringComparer.Ordinal);

    private Result Apply(PlanDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(definition.Name);
        ArgumentNullException.ThrowIfNull(definition.BasePrice);
        ArgumentNullException.ThrowIfNull(definition.Tiers);
        ArgumentNullException.ThrowIfNull(definition.Limits);
        ArgumentNullException.ThrowIfNull(definition.Features);

        var name = definition.Name.Trim();
        var description = string.IsNullOrWhiteSpace(definition.Description) ? null : definition.Description.Trim();
        if (name.Length == 0)
        {
            return Result.Failure(CommonErrors.FieldRequired);
        }

        if (name.Length > NameMaxLength || description?.Length > DescriptionMaxLength)
        {
            return Result.Failure(CommonErrors.FieldTooLong);
        }

        if (!Enum.IsDefined(definition.BillingPeriod) || definition.TrialDays is < 0 or > MaxTrialDays)
        {
            return Result.Failure(CommonErrors.FieldInvalid);
        }

        if (!AreValidTiers(definition.Tiers) || !CanAddAll(definition.BasePrice, definition.Tiers))
        {
            return Result.Failure(PlanErrors.InvalidTiers);
        }

        if (definition.Features.Any(k => FeatureCatalog.Find(k) is null)
            || definition.Features.Distinct(StringComparer.Ordinal).Count() != definition.Features.Count)
        {
            return Result.Failure(PlanErrors.UnknownFeature);
        }

        Name = name;
        Description = description;
        BillingPeriod = definition.BillingPeriod;
        BasePrice = definition.BasePrice;
        _tiers = [.. definition.Tiers];
        Limits = definition.Limits;
        Features = [.. FeatureCatalog.All.Where(f => definition.Features.Contains(f.Key)).Select(f => f.Key)];
        TrialDays = definition.TrialDays;
        return Result.Success();
    }

    /// <summary>One to <see cref="MaxTiers"/> tiers, strictly increasing bounds, only the last one unbounded.</summary>
    public static bool AreValidTiers(IReadOnlyList<PlanTier> tiers)
    {
        ArgumentNullException.ThrowIfNull(tiers);
        if (tiers.Count is 0 or > MaxTiers || tiers[^1].UpToStudents is not null)
        {
            return false;
        }

        var previous = 0;
        foreach (var tier in tiers.Take(tiers.Count - 1))
        {
            if (tier.UpToStudents is not { } upTo || upTo <= previous)
            {
                return false;
            }

            previous = upTo;
        }

        return true;
    }

    /// <summary>The base price plus any tier stays a valid amount.</summary>
    public static bool CanAddAll(Money basePrice, IReadOnlyList<PlanTier> tiers)
    {
        ArgumentNullException.ThrowIfNull(basePrice);
        ArgumentNullException.ThrowIfNull(tiers);
        return tiers.All(t => basePrice.Amount + t.Price <= Money.MaxAmount);
    }
}

public static class PlanErrors
{
    public static readonly Error NotFound = Error.NotFound("Plan.NotFound", "Plan not found.");
    public static readonly Error CodeTaken = Error.Conflict("Plan.CodeTaken", "The code is already used by another plan.");
    public static readonly Error InvalidTiers = Error.Validation(
        "Plan.InvalidTiers", "Tiers must have increasing student bounds and only the last tier may be unbounded.");
    public static readonly Error InvalidLimits = Error.Validation("Plan.InvalidLimits", "A limit must be empty or a positive number.");
    public static readonly Error UnknownFeature = Error.Validation("Plan.UnknownFeature", "The plan names an unknown or repeated feature.");
    public static readonly Error Archived = Error.BusinessRule("Plan.Archived", "The plan is archived.");
}
