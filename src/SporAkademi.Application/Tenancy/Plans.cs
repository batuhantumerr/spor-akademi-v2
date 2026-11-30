using FluentValidation;
using SporAkademi.Application.Abstractions;
using SporAkademi.Application.Abstractions.Auditing;
using SporAkademi.Application.Abstractions.Behaviors;
using SporAkademi.Application.Abstractions.Messaging;
using SporAkademi.Domain.SharedKernel;
using SporAkademi.Domain.Tenancy;

namespace SporAkademi.Application.Tenancy;

/// <summary>A student volume tier as the API carries it (DEC-713); <c>UpToStudents</c> is empty on the last tier.</summary>
public sealed record PlanTierDto(int? UpToStudents, MoneyDto Price);

/// <summary>Limits as the API carries them (DEC-712); an empty value is unlimited.</summary>
public sealed record PlanLimitsDto(int? Students, int? Coaches, int? Groups, int? StorageMb)
{
    public static PlanLimitsDto From(PlanLimits limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        return new PlanLimitsDto(limits.Students, limits.Coaches, limits.Groups, limits.StorageMb);
    }

    public Result<PlanLimits> ToLimits() => PlanLimits.Create(Students, Coaches, Groups, StorageMb);
}

/// <summary>
/// Everything the Platform Admin enters for a plan (S-02); the code is set once, at creation. An empty
/// <c>TrialDays</c> is the default of 14 days (DEC-712); an empty <c>IsDefault</c> keeps the plan's mark as it is
/// (false for a new plan), so a client that leaves it out cannot drop the default by accident.
/// </summary>
public sealed record PlanInput(
    string Name,
    string? Description,
    BillingPeriod BillingPeriod,
    MoneyDto BasePrice,
    IReadOnlyList<PlanTierDto> Tiers,
    PlanLimitsDto Limits,
    IReadOnlyList<string> Features,
    int? TrialDays,
    bool? IsDefault);

public sealed record PlanDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    BillingPeriod BillingPeriod,
    MoneyDto BasePrice,
    IReadOnlyList<PlanTierDto> Tiers,
    PlanLimitsDto Limits,
    IReadOnlyList<string> Features,
    int TrialDays,
    bool IsDefault,
    PlanStatus Status)
{
    public static PlanDto From(Plan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return new PlanDto(
            plan.Id.Value,
            plan.Code.Value,
            plan.Name,
            plan.Description,
            plan.BillingPeriod,
            MoneyDto.From(plan.BasePrice),
            [.. plan.Tiers.Select(t => new PlanTierDto(t.UpToStudents, MoneyDto.From(t.PriceMoney)))],
            PlanLimitsDto.From(plan.Limits),
            plan.Features,
            plan.TrialDays,
            plan.IsDefault,
            plan.Status);
    }
}

public sealed record ListPlansQuery : IQuery<IReadOnlyList<PlanDto>>;

public sealed record GetPlanQuery(Guid Id) : IQuery<PlanDto>;

public sealed record CreatePlanCommand(string Code, PlanInput Plan) : ICommand<Guid>;

public sealed record UpdatePlanCommand(Guid Id, PlanInput Plan) : ICommand<Unit>;

public sealed record ArchivePlanCommand(Guid Id) : ICommand<Unit>;

public sealed record RestorePlanCommand(Guid Id) : ICommand<Unit>;

/// <summary>Plans are platform-level (S-02): no school owns them; only the Platform Admin changes them.</summary>
public interface IPlanRepository
{
    Task<bool> CodeExistsAsync(Slug code, CancellationToken cancellationToken);

    void Add(Plan plan);

    /// <summary>The aggregate, tracked.</summary>
    Task<Plan?> GetAsync(PlanId id, CancellationToken cancellationToken);

    /// <summary>The aggregate, untracked: for reads in a school's requests (limits and flags, DEC-727).</summary>
    Task<Plan?> FindAsync(PlanId id, CancellationToken cancellationToken);

    /// <summary>The current default plans other than <paramref name="except"/>, tracked (at most one exists).</summary>
    Task<IReadOnlyList<Plan>> GetDefaultsAsync(PlanId? except, CancellationToken cancellationToken);

    /// <summary>Active plans first, then by name.</summary>
    Task<IReadOnlyList<Plan>> ListAsync(CancellationToken cancellationToken);
}

internal sealed class PlanInputValidator : AbstractValidator<PlanInput>
{
    public PlanInputValidator()
    {
        RuleFor(p => p.Name).NotEmpty().WithErrorCode(CommonErrors.FieldRequired.Code)
            .MaximumLength(Domain.Tenancy.Plan.NameMaxLength).WithErrorCode(CommonErrors.FieldTooLong.Code);
        RuleFor(p => p.Description).MaximumLength(Domain.Tenancy.Plan.DescriptionMaxLength).WithErrorCode(CommonErrors.FieldTooLong.Code);
        RuleFor(p => p.BillingPeriod).IsInEnum().WithErrorCode(CommonErrors.FieldInvalid.Code);
        RuleFor(p => p.BasePrice).Cascade(CascadeMode.Stop)
            .NotNull().WithErrorCode(CommonErrors.FieldRequired.Code)
            .Must(m => m.ToMoney().IsSuccess).WithErrorCode(Money.Invalid.Code);
        RuleFor(p => p.Tiers).Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode(CommonErrors.FieldRequired.Code)
            .Must(t => t.All(x => x?.Price is not null && x.Price.ToMoney().IsSuccess)).WithErrorCode(Money.Invalid.Code)
            .Must(t => ToTiers(t).IsSuccess).WithErrorCode(PlanErrors.InvalidTiers.Code);
        RuleFor(p => p).Must(p => Domain.Tenancy.Plan.CanAddAll(p.BasePrice.ToMoney().Value, ToTiers(p.Tiers).Value))
            .When(p => p.BasePrice?.ToMoney().IsSuccess == true && p.Tiers is not null && ToTiers(p.Tiers).IsSuccess)
            .OverridePropertyName("tiers")
            .WithErrorCode(Money.Invalid.Code);
        RuleFor(p => p.Limits).Cascade(CascadeMode.Stop)
            .NotNull().WithErrorCode(CommonErrors.FieldRequired.Code)
            .Must(l => l.ToLimits().IsSuccess).WithErrorCode(PlanErrors.InvalidLimits.Code);
        RuleFor(p => p.Features).Cascade(CascadeMode.Stop)
            .NotNull().WithErrorCode(CommonErrors.FieldRequired.Code)
            .Must(f => f.All(k => k is not null && FeatureCatalog.Find(k) is not null) && f.Distinct(StringComparer.Ordinal).Count() == f.Count)
            .WithErrorCode(PlanErrors.UnknownFeature.Code);
        RuleFor(p => p.TrialDays).InclusiveBetween(0, Domain.Tenancy.Plan.MaxTrialDays).WithErrorCode(CommonErrors.FieldInvalid.Code);
    }

    /// <summary>The tiers as the domain checks them: increasing bounds, only the last unbounded, at most ten.</summary>
    public static Result<IReadOnlyList<PlanTier>> ToTiers(IReadOnlyList<PlanTierDto> tiers)
    {
        var list = new List<PlanTier>();
        foreach (var dto in tiers)
        {
            if (dto?.Price is null)
            {
                return Result.Failure<IReadOnlyList<PlanTier>>(PlanErrors.InvalidTiers);
            }

            var price = dto.Price.ToMoney();
            var tier = price.IsSuccess ? PlanTier.Create(dto.UpToStudents, price.Value) : Result.Failure<PlanTier>(price.Error);
            if (tier.IsFailure)
            {
                return Result.Failure<IReadOnlyList<PlanTier>>(PlanErrors.InvalidTiers);
            }

            list.Add(tier.Value);
        }

        return Domain.Tenancy.Plan.AreValidTiers(list)
            ? Result.Success<IReadOnlyList<PlanTier>>(list)
            : Result.Failure<IReadOnlyList<PlanTier>>(PlanErrors.InvalidTiers);
    }

    /// <summary>The definition the domain takes; the validator has checked every part.</summary>
    public static PlanDefinition ToDefinition(PlanInput input) => new(
        input.Name,
        input.Description,
        input.BillingPeriod,
        input.BasePrice.ToMoney().Value,
        ToTiers(input.Tiers).Value,
        input.Limits.ToLimits().Value,
        input.Features,
        input.TrialDays ?? Domain.Tenancy.Plan.DefaultTrialDays);
}

internal sealed class CreatePlanValidator : AbstractValidator<CreatePlanCommand>
{
    public CreatePlanValidator()
    {
        RuleFor(c => c.Code).Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode(CommonErrors.FieldRequired.Code)
            .Must(s => Slug.Create(s).IsSuccess).WithErrorCode(Slug.Invalid.Code);
        RuleFor(c => c.Plan).NotNull().WithErrorCode(CommonErrors.FieldRequired.Code).SetValidator(new PlanInputValidator());
    }
}

internal sealed class UpdatePlanValidator : AbstractValidator<UpdatePlanCommand>
{
    public UpdatePlanValidator() =>
        RuleFor(c => c.Plan).NotNull().WithErrorCode(CommonErrors.FieldRequired.Code).SetValidator(new PlanInputValidator());
}

internal sealed class ListPlansHandler(IPlanRepository plans) : IQueryHandler<ListPlansQuery, IReadOnlyList<PlanDto>>
{
    public async Task<Result<IReadOnlyList<PlanDto>>> Handle(ListPlansQuery query, CancellationToken cancellationToken) =>
        Result.Success<IReadOnlyList<PlanDto>>([.. (await plans.ListAsync(cancellationToken)).Select(PlanDto.From)]);
}

internal sealed class GetPlanHandler(IPlanRepository plans) : IQueryHandler<GetPlanQuery, PlanDto>
{
    public async Task<Result<PlanDto>> Handle(GetPlanQuery query, CancellationToken cancellationToken) =>
        await plans.GetAsync(PlanId.From(query.Id), cancellationToken) is { } plan
            ? Result.Success(PlanDto.From(plan))
            : Result.Failure<PlanDto>(PlanErrors.NotFound);
}

/// <summary>S-02: a new plan; marking it the default takes the mark from the previous default (DEC-724).</summary>
internal sealed class CreatePlanHandler(IPlanRepository plans, IAuditTrail audit) : ICommandHandler<CreatePlanCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreatePlanCommand command, CancellationToken cancellationToken)
    {
        var code = Slug.Create(command.Code).Value;
        if (await plans.CodeExistsAsync(code, cancellationToken))
        {
            return Result.Failure<Guid>(PlanErrors.CodeTaken);
        }

        var created = Plan.Create(code, PlanInputValidator.ToDefinition(command.Plan));
        if (created.IsFailure)
        {
            return Result.Failure<Guid>(created.Error);
        }

        var plan = created.Value;
        if (command.Plan.IsDefault == true)
        {
            await PlanDefaults.MoveToAsync(plans, plan, cancellationToken);
        }

        plans.Add(plan);
        audit.Add(PlanAudit.Record(AuditAction.Create, plan.Id));
        return Result.Success(plan.Id.Value);
    }
}

/// <summary>S-02: changes apply to the future; issued charges keep their amounts (DEC-712).</summary>
internal sealed class UpdatePlanHandler(IPlanRepository plans, IAuditTrail audit) : ICommandHandler<UpdatePlanCommand, Unit>
{
    public async Task<Result<Unit>> Handle(UpdatePlanCommand command, CancellationToken cancellationToken)
    {
        if (await plans.GetAsync(PlanId.From(command.Id), cancellationToken) is not { } plan)
        {
            return Result.Failure<Unit>(PlanErrors.NotFound);
        }

        var before = PlanAudit.Snapshot(plan);
        var updated = plan.Update(PlanInputValidator.ToDefinition(command.Plan));
        if (updated.IsFailure)
        {
            return Result.Failure<Unit>(updated.Error);
        }

        if (command.Plan.IsDefault == true && !plan.IsDefault)
        {
            var made = plan.MakeDefault();
            if (made.IsFailure)
            {
                return Result.Failure<Unit>(made.Error);
            }

            await PlanDefaults.MoveToAsync(plans, plan, cancellationToken);
        }
        else if (command.Plan.IsDefault == false)
        {
            plan.ClearDefault();
        }

        audit.Add(PlanAudit.Record(AuditAction.Update, plan.Id, [.. PlanAudit.ChangedFields(before, PlanAudit.Snapshot(plan))]));
        return Result.Success(Unit.Value);
    }
}

internal sealed class ArchivePlanHandler(IPlanRepository plans, IAuditTrail audit) : ICommandHandler<ArchivePlanCommand, Unit>
{
    public async Task<Result<Unit>> Handle(ArchivePlanCommand command, CancellationToken cancellationToken)
    {
        if (await plans.GetAsync(PlanId.From(command.Id), cancellationToken) is not { } plan)
        {
            return Result.Failure<Unit>(PlanErrors.NotFound);
        }

        plan.Archive();
        audit.Add(PlanAudit.Record(AuditAction.Update, plan.Id, nameof(Plan.Status)));
        return Result.Success(Unit.Value);
    }
}

internal sealed class RestorePlanHandler(IPlanRepository plans, IAuditTrail audit) : ICommandHandler<RestorePlanCommand, Unit>
{
    public async Task<Result<Unit>> Handle(RestorePlanCommand command, CancellationToken cancellationToken)
    {
        if (await plans.GetAsync(PlanId.From(command.Id), cancellationToken) is not { } plan)
        {
            return Result.Failure<Unit>(PlanErrors.NotFound);
        }

        plan.Restore();
        audit.Add(PlanAudit.Record(AuditAction.Update, plan.Id, nameof(Plan.Status)));
        return Result.Success(Unit.Value);
    }
}

internal static class PlanDefaults
{
    /// <summary>Makes <paramref name="plan"/> the only default (DEC-724); the unique partial index on the mark is the backstop for concurrent saves.</summary>
    public static async Task MoveToAsync(IPlanRepository plans, Plan plan, CancellationToken cancellationToken)
    {
        foreach (var other in await plans.GetDefaultsAsync(plan.Id, cancellationToken))
        {
            other.ClearDefault();
        }

        plan.MakeDefault();
    }
}

/// <summary>Plan changes in the audit log (DEC-721): a plan belongs to no school, so the entry is platform-level (DEC-689).</summary>
internal static class PlanAudit
{
    public static AuditRecord Record(AuditAction action, PlanId plan, params string[] fields) =>
        new(action, AuditEntityType.Plan, plan.Value, fields, PlatformLevel: true);

    /// <summary>The plan's values by field name, compared as text, to name the changed fields (never their values).</summary>
    public static Dictionary<string, string> Snapshot(Plan plan) => new(StringComparer.Ordinal)
    {
        [nameof(Plan.Name)] = plan.Name,
        [nameof(Plan.Description)] = plan.Description ?? string.Empty,
        [nameof(Plan.BillingPeriod)] = plan.BillingPeriod.ToString(),
        [nameof(Plan.BasePrice)] = plan.BasePrice.ToString(),
        [nameof(Plan.Tiers)] = string.Join(';', plan.Tiers.Select(t => $"{t.UpToStudents}:{t.Price}")),
        [nameof(Plan.Limits)] = plan.Limits.ToString(),
        [nameof(Plan.Features)] = string.Join(';', plan.Features),
        [nameof(Plan.TrialDays)] = plan.TrialDays.ToString(System.Globalization.CultureInfo.InvariantCulture),
        [nameof(Plan.IsDefault)] = plan.IsDefault.ToString(),
    };

    public static IEnumerable<string> ChangedFields(Dictionary<string, string> before, Dictionary<string, string> after) =>
        before.Where(b => !string.Equals(b.Value, after[b.Key], StringComparison.Ordinal)).Select(b => b.Key);
}
