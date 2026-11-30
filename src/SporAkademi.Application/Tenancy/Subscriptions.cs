using FluentValidation;
using SporAkademi.Application.Abstractions;
using SporAkademi.Application.Abstractions.Auditing;
using SporAkademi.Application.Abstractions.Messaging;
using SporAkademi.Domain.SharedKernel;
using SporAkademi.Domain.Tenancy;

namespace SporAkademi.Application.Tenancy;

/// <summary>What a school holds, counted across its rows (S-03, S-04, DEC-718).</summary>
public sealed record SchoolUsage(int ActiveStudents, int ActiveCoaches, int ActiveGroups, long StorageBytes)
{
    public static readonly SchoolUsage None = new(0, 0, 0, 0);

    /// <summary>Megabytes, rounded up: one byte over a limit is over it.</summary>
    public int StorageMb => (int)Math.Ceiling(StorageBytes / (1024d * 1024d));
}

/// <summary>
/// Counts of a school's rows for subscriptions (DEC-718): active students, active coaches, active groups and the size of
/// its documents. Works in any scope, the Platform Admin's too, through a narrow read across schools that returns counts
/// only (like DEC-523).
/// </summary>
public interface ISchoolUsageReader
{
    Task<SchoolUsage> ForSchoolAsync(SchoolId school, CancellationToken cancellationToken);

    /// <summary>Every school that has any row counted; others hold nothing.</summary>
    Task<IReadOnlyDictionary<SchoolId, SchoolUsage>> AllAsync(CancellationToken cancellationToken);
}

/// <summary>Subscription settings (DEC-715): the grace days after a due day or the last covered day.</summary>
public interface ISubscriptionSettings
{
    int GraceDays { get; }
}

/// <summary>Subscriptions are platform records of one school each (DEC-731): only the Platform Admin and platform jobs write them.</summary>
public interface ISubscriptionRepository
{
    /// <summary>The aggregate with its charges and payments, tracked.</summary>
    Task<Subscription?> GetAsync(SchoolId school, CancellationToken cancellationToken);

    Task<bool> ExistsAsync(SchoolId school, CancellationToken cancellationToken);

    void Add(Subscription subscription);

    /// <summary>Subscriptions with charges and payments, untracked: of <paramref name="schools"/>, or all when null.</summary>
    Task<IReadOnlyList<Subscription>> ListAsync(IReadOnlyCollection<SchoolId>? schools, CancellationToken cancellationToken);

    /// <summary>The schools with a subscription, for the nightly job (platform scope).</summary>
    Task<IReadOnlyList<SchoolId>> ListSchoolsAsync(CancellationToken cancellationToken);
}

public sealed record SubscriptionAccessDto(SubscriptionAccess Access, SubscriptionAccessReason Reason, DateOnly? Since, DateOnly? ReadOnlyFrom)
{
    public static SubscriptionAccessDto From(SubscriptionAccessState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return new SubscriptionAccessDto(state.Access, state.Reason, state.Since, state.ReadOnlyFrom);
    }
}

/// <summary>One limit against what the school holds (S-04, DEC-718); storage in megabytes, an empty limit is unlimited.</summary>
public sealed record LimitUsageDto(LimitKind Kind, long Used, int? Limit, UsageLevel Level)
{
    public static IReadOnlyList<LimitUsageDto> For(SchoolUsage usage, PlanLimits limits)
    {
        ArgumentNullException.ThrowIfNull(usage);
        return [.. LimitUsage.Kinds.Select(kind =>
        {
            long used = kind switch
            {
                LimitKind.Students => usage.ActiveStudents,
                LimitKind.Coaches => usage.ActiveCoaches,
                LimitKind.Groups => usage.ActiveGroups,
                _ => usage.StorageMb,
            };
            var limit = LimitUsage.LimitOf(limits, kind);
            var level = kind == LimitKind.Storage ? LimitUsage.StorageLevel(usage.StorageBytes, limit) : LimitUsage.Level(used, limit);
            return new LimitUsageDto(kind, used, limit, level);
        })];
    }
}

public sealed record SubscriptionPaymentDto(
    Guid Id,
    MoneyDto Amount,
    DateOnly PaidOn,
    SubscriptionPaymentMethod Method,
    string? Reference,
    string? Note,
    DateTimeOffset? VoidedAt,
    string? VoidReason);

public sealed record SubscriptionChargeDto(
    Guid Id,
    DateOnly PeriodStart,
    DateOnly PeriodEnd,
    DateOnly DueOn,
    string PlanName,
    int ActiveStudents,
    int? TierUpToStudents,
    MoneyDto Amount,
    MoneyDto Paid,
    MoneyDto Balance,
    bool IsPaid,
    bool IsOverdue,
    DateTimeOffset? VoidedAt,
    string? VoidReason,
    IReadOnlyList<SubscriptionPaymentDto> Payments);

/// <summary>A school's subscription as the Platform Admin (and, read-only, the School Admin) sees it.</summary>
public sealed record SubscriptionDto(
    Guid Id,
    Guid SchoolId,
    Guid PlanId,
    string PlanCode,
    string PlanName,
    BillingPeriod BillingPeriod,
    SubscriptionStatus Status,
    SubscriptionPhase Phase,
    DateOnly? TrialEndsOn,
    DateOnly? PeriodStart,
    DateOnly? PeriodEnd,
    bool AutoRenew,
    DateOnly? CancelledOn,
    DateTimeOffset? SuspendedAt,
    string? SuspensionReason,
    MoneyDto? CustomPrice,
    PlanLimitsDto? CustomLimits,
    PlanLimitsDto Limits,
    SubscriptionAccessDto Access,
    MoneyDto OpenBalance,
    MoneyDto NextPeriodPrice,
    int ActiveStudents,
    IReadOnlyList<LimitUsageDto> Usage,
    DateOnly Today,
    IReadOnlyList<SubscriptionChargeDto> Charges);

public sealed record GetSchoolSubscriptionQuery(Guid SchoolId) : IQuery<SubscriptionDto>;

public sealed record StartSubscriptionCommand(Guid SchoolId, Guid PlanId, int? TrialDays, bool AutoRenew) : ICommand<Unit>;

public sealed record ChangeSubscriptionPlanCommand(Guid SchoolId, Guid PlanId) : ICommand<Unit>;

public sealed record UpdateSubscriptionSettingsCommand(Guid SchoolId, bool AutoRenew, MoneyDto? CustomPrice, PlanLimitsDto? CustomLimits) : ICommand<Unit>;

public sealed record SetTrialEndCommand(Guid SchoolId, DateOnly EndsOn) : ICommand<Unit>;

public sealed record RenewSubscriptionCommand(Guid SchoolId) : ICommand<Unit>;

public sealed record CancelSubscriptionCommand(Guid SchoolId) : ICommand<Unit>;

public sealed record ReactivateSubscriptionCommand(Guid SchoolId) : ICommand<Unit>;

public sealed record SuspendSubscriptionCommand(Guid SchoolId, string? Reason) : ICommand<Unit>;

public sealed record ResumeSubscriptionCommand(Guid SchoolId) : ICommand<Unit>;

public sealed record RecordSubscriptionPaymentCommand(
    Guid SchoolId,
    Guid ChargeId,
    MoneyDto Amount,
    DateOnly PaidOn,
    SubscriptionPaymentMethod Method,
    string? Reference,
    string? Note) : ICommand<Guid>;

public sealed record VoidSubscriptionChargeCommand(Guid SchoolId, Guid ChargeId, string Reason) : ICommand<Unit>;

public sealed record VoidSubscriptionPaymentCommand(Guid SchoolId, Guid PaymentId, string Reason) : ICommand<Unit>;

/// <summary>The nightly job's work for one school (DEC-728).</summary>
public sealed record RenewDueSubscriptionCommand(Guid SchoolId) : ICommand<int>;

internal sealed class StartSubscriptionValidator : AbstractValidator<StartSubscriptionCommand>
{
    public StartSubscriptionValidator() =>
        RuleFor(c => c.TrialDays).InclusiveBetween(0, Plan.MaxTrialDays).WithErrorCode(CommonErrors.FieldInvalid.Code);
}

internal sealed class UpdateSubscriptionSettingsValidator : AbstractValidator<UpdateSubscriptionSettingsCommand>
{
    public UpdateSubscriptionSettingsValidator()
    {
        RuleFor(c => c.CustomPrice).Must(m => m is null || m.ToMoney().IsSuccess).WithErrorCode(Money.Invalid.Code);
        RuleFor(c => c.CustomLimits).Must(l => l is null || l.ToLimits().IsSuccess).WithErrorCode(PlanErrors.InvalidLimits.Code);
    }
}

internal sealed class SuspendSubscriptionValidator : AbstractValidator<SuspendSubscriptionCommand>
{
    public SuspendSubscriptionValidator() =>
        RuleFor(c => c.Reason).MaximumLength(Subscription.ReasonMaxLength).WithErrorCode(CommonErrors.FieldTooLong.Code);
}

internal sealed class RecordSubscriptionPaymentValidator : AbstractValidator<RecordSubscriptionPaymentCommand>
{
    public RecordSubscriptionPaymentValidator()
    {
        RuleFor(c => c.Amount).Cascade(CascadeMode.Stop)
            .NotNull().WithErrorCode(CommonErrors.FieldRequired.Code)
            .Must(m => m.ToMoney().IsSuccess).WithErrorCode(Money.Invalid.Code);
        RuleFor(c => c.Method).IsInEnum().WithErrorCode(CommonErrors.FieldInvalid.Code);
        RuleFor(c => c.Reference).MaximumLength(SubscriptionPayment.ReferenceMaxLength).WithErrorCode(CommonErrors.FieldTooLong.Code);
        RuleFor(c => c.Note).MaximumLength(SubscriptionPayment.NoteMaxLength).WithErrorCode(CommonErrors.FieldTooLong.Code);
    }
}

internal sealed class VoidSubscriptionChargeValidator : AbstractValidator<VoidSubscriptionChargeCommand>
{
    public VoidSubscriptionChargeValidator() =>
        RuleFor(c => c.Reason).NotEmpty().WithErrorCode(CommonErrors.FieldRequired.Code)
            .MaximumLength(Subscription.ReasonMaxLength).WithErrorCode(CommonErrors.FieldTooLong.Code);
}

internal sealed class VoidSubscriptionPaymentValidator : AbstractValidator<VoidSubscriptionPaymentCommand>
{
    public VoidSubscriptionPaymentValidator() =>
        RuleFor(c => c.Reason).NotEmpty().WithErrorCode(CommonErrors.FieldRequired.Code)
            .MaximumLength(Subscription.ReasonMaxLength).WithErrorCode(CommonErrors.FieldTooLong.Code);
}

/// <summary>Builds the read model of one subscription; shared by the Platform Admin's and the School Admin's queries.</summary>
internal sealed class SubscriptionReader(
    ISubscriptionRepository subscriptions,
    IPlanRepository plans,
    ISchoolUsageReader usage,
    Contracts.ITenancyModule tenancy,
    ISubscriptionSettings settings)
{
    public async Task<SubscriptionDto?> ReadAsync(SchoolId school, CancellationToken cancellationToken)
    {
        if (await subscriptions.GetAsync(school, cancellationToken) is not { } subscription)
        {
            return null;
        }

        var plan = await plans.GetAsync(subscription.PlanId, cancellationToken)
            ?? throw new InvalidOperationException("A subscription's plan must exist.");
        var today = await tenancy.TodayAsync(school, cancellationToken);
        var counts = await usage.ForSchoolAsync(school, cancellationToken);
        var students = counts.ActiveStudents;
        var access = subscription.AccessOn(today, settings.GraceDays);
        var nextPrice = subscription.CustomPrice is { } custom ? Money.Try(custom) : plan.PriceFor(students);
        var openBalance = subscription.Charges.Aggregate(Money.Zero, (sum, c) => sum.Add(c.Balance));

        return new SubscriptionDto(
            subscription.Id.Value,
            school.Value,
            plan.Id.Value,
            plan.Code.Value,
            plan.Name,
            plan.BillingPeriod,
            subscription.Status,
            subscription.Phase,
            subscription.TrialEndsOn,
            subscription.PeriodStart,
            subscription.PeriodEnd,
            subscription.AutoRenew,
            subscription.CancelledOn,
            subscription.SuspendedAt,
            subscription.SuspensionReason,
            subscription.CustomPrice is { } price ? MoneyDto.From(Money.Try(price)) : null,
            subscription.CustomLimits is { } limits ? PlanLimitsDto.From(limits) : null,
            PlanLimitsDto.From(subscription.EffectiveLimits(plan)),
            SubscriptionAccessDto.From(access),
            MoneyDto.From(openBalance),
            MoneyDto.From(nextPrice),
            students,
            LimitUsageDto.For(counts, subscription.EffectiveLimits(plan)),
            today,
            [.. subscription.Charges.OrderByDescending(c => c.PeriodStart).ThenByDescending(c => c.Id.Value).Select(c => ToDto(c, today))]);
    }

    private static SubscriptionChargeDto ToDto(SubscriptionCharge charge, DateOnly today) => new(
        charge.Id.Value,
        charge.PeriodStart,
        charge.PeriodEnd,
        charge.DueOn,
        charge.PlanName,
        charge.ActiveStudents,
        charge.TierUpToStudents,
        MoneyDto.From(charge.Amount),
        MoneyDto.From(charge.Paid),
        MoneyDto.From(charge.Balance),
        !charge.IsVoided && !charge.IsOpen,
        charge.IsOpen && charge.DueOn < today,
        charge.VoidedAt,
        charge.VoidReason,
        [.. charge.Payments.OrderBy(p => p.PaidOn).ThenBy(p => p.Id.Value).Select(p => new SubscriptionPaymentDto(
            p.Id.Value,
            MoneyDto.From(p.Amount),
            p.PaidOn,
            p.Method,
            p.Reference,
            p.Note,
            p.VoidedAt,
            p.VoidReason))]);
}

internal sealed class GetSchoolSubscriptionHandler(SubscriptionReader reader, ISchoolRepository schools)
    : IQueryHandler<GetSchoolSubscriptionQuery, SubscriptionDto>
{
    public async Task<Result<SubscriptionDto>> Handle(GetSchoolSubscriptionQuery query, CancellationToken cancellationToken)
    {
        var school = SchoolId.From(query.SchoolId);
        if (await schools.FindDtoAsync(school, cancellationToken) is null)
        {
            return Result.Failure<SubscriptionDto>(SchoolErrors.NotFound);
        }

        return await reader.ReadAsync(school, cancellationToken) is { } dto
            ? Result.Success(dto)
            : Result.Failure<SubscriptionDto>(SubscriptionErrors.NotFound);
    }
}

/// <summary>Loads what every Platform Admin command on a subscription needs: the school's today, the plan and the student count.</summary>
internal sealed class SubscriptionCommandContext(
    ISchoolRepository schools,
    ISubscriptionRepository subscriptions,
    IPlanRepository plans,
    ISchoolUsageReader usage,
    Contracts.ITenancyModule tenancy,
    IAuditTrail audit)
{
    public ISubscriptionRepository Subscriptions => subscriptions;

    public IPlanRepository Plans => plans;

    public async Task<Result<Subscription>> LoadAsync(Guid schoolId, CancellationToken cancellationToken)
    {
        var school = SchoolId.From(schoolId);
        if (await schools.FindDtoAsync(school, cancellationToken) is null)
        {
            return Result.Failure<Subscription>(SchoolErrors.NotFound);
        }

        return await subscriptions.GetAsync(school, cancellationToken) is { } subscription
            ? Result.Success(subscription)
            : Result.Failure<Subscription>(SubscriptionErrors.NotFound);
    }

    public Task<DateOnly> TodayAsync(SchoolId school, CancellationToken cancellationToken) => tenancy.TodayAsync(school, cancellationToken);

    public async Task<int> ActiveStudentsAsync(SchoolId school, CancellationToken cancellationToken) =>
        (await usage.ForSchoolAsync(school, cancellationToken)).ActiveStudents;

    public async Task<Plan> PlanOfAsync(Subscription subscription, CancellationToken cancellationToken) =>
        await plans.GetAsync(subscription.PlanId, cancellationToken)
            ?? throw new InvalidOperationException("A subscription's plan must exist.");

    /// <summary>The entry belongs to the school (DEC-721): its School Admin sees what changed on the subscription.</summary>
    public void Audit(SchoolId school, AuditAction action, AuditEntityType type, Guid id, params string[] fields) =>
        audit.Add(new AuditRecord(action, type, id, fields, School: school));
}

internal sealed class StartSubscriptionHandler(SubscriptionCommandContext context, ISchoolRepository schools)
    : ICommandHandler<StartSubscriptionCommand, Unit>
{
    public async Task<Result<Unit>> Handle(StartSubscriptionCommand command, CancellationToken cancellationToken)
    {
        var school = SchoolId.From(command.SchoolId);
        if (await schools.FindDtoAsync(school, cancellationToken) is null)
        {
            return Result.Failure<Unit>(SchoolErrors.NotFound);
        }

        if (await context.Subscriptions.ExistsAsync(school, cancellationToken))
        {
            return Result.Failure<Unit>(SubscriptionErrors.AlreadyExists);
        }

        if (await context.Plans.GetAsync(PlanId.From(command.PlanId), cancellationToken) is not { } plan)
        {
            return Result.Failure<Unit>(PlanErrors.NotFound);
        }

        var today = await context.TodayAsync(school, cancellationToken);
        var students = await context.ActiveStudentsAsync(school, cancellationToken);
        var started = Subscription.Start(school, plan, today, command.TrialDays ?? plan.TrialDays, students);
        if (started.IsFailure)
        {
            return Result.Failure<Unit>(started.Error);
        }

        started.Value.SetAutoRenew(command.AutoRenew);
        context.Subscriptions.Add(started.Value);
        context.Audit(school, AuditAction.Create, AuditEntityType.Subscription, started.Value.Id.Value);
        return Result.Success(Unit.Value);
    }
}

internal sealed class ChangeSubscriptionPlanHandler(SubscriptionCommandContext context) : ICommandHandler<ChangeSubscriptionPlanCommand, Unit>
{
    public async Task<Result<Unit>> Handle(ChangeSubscriptionPlanCommand command, CancellationToken cancellationToken)
    {
        var loaded = await context.LoadAsync(command.SchoolId, cancellationToken);
        if (loaded.IsFailure)
        {
            return Result.Failure<Unit>(loaded.Error);
        }

        if (await context.Plans.GetAsync(PlanId.From(command.PlanId), cancellationToken) is not { } plan)
        {
            return Result.Failure<Unit>(PlanErrors.NotFound);
        }

        var changed = loaded.Value.ChangePlan(plan);
        if (changed.IsFailure)
        {
            return Result.Failure<Unit>(changed.Error);
        }

        context.Audit(loaded.Value.TenantId, AuditAction.Update, AuditEntityType.Subscription, loaded.Value.Id.Value, nameof(Subscription.PlanId));
        return Result.Success(Unit.Value);
    }
}

internal sealed class UpdateSubscriptionSettingsHandler(SubscriptionCommandContext context)
    : ICommandHandler<UpdateSubscriptionSettingsCommand, Unit>
{
    public async Task<Result<Unit>> Handle(UpdateSubscriptionSettingsCommand command, CancellationToken cancellationToken)
    {
        var loaded = await context.LoadAsync(command.SchoolId, cancellationToken);
        if (loaded.IsFailure)
        {
            return Result.Failure<Unit>(loaded.Error);
        }

        var subscription = loaded.Value;
        var price = command.CustomPrice?.ToMoney().Value;
        var limits = command.CustomLimits?.ToLimits().Value;
        var changed = new List<string>();
        if (subscription.AutoRenew != command.AutoRenew)
        {
            subscription.SetAutoRenew(command.AutoRenew);
            changed.Add(nameof(Subscription.AutoRenew));
        }

        if (subscription.CustomPrice != price?.Amount)
        {
            subscription.SetCustomPrice(price);
            changed.Add(nameof(Subscription.CustomPrice));
        }

        if (!Equals(subscription.CustomLimits, limits))
        {
            subscription.SetCustomLimits(limits);
            changed.Add(nameof(Subscription.CustomLimits));
        }

        // Only the fields that changed are named (DEC-533); an unchanged save records nothing.
        if (changed.Count > 0)
        {
            context.Audit(subscription.TenantId, AuditAction.Update, AuditEntityType.Subscription, subscription.Id.Value, [.. changed]);
        }

        return Result.Success(Unit.Value);
    }
}

internal sealed class SetTrialEndHandler(SubscriptionCommandContext context) : ICommandHandler<SetTrialEndCommand, Unit>
{
    public async Task<Result<Unit>> Handle(SetTrialEndCommand command, CancellationToken cancellationToken)
    {
        var loaded = await context.LoadAsync(command.SchoolId, cancellationToken);
        if (loaded.IsFailure)
        {
            return Result.Failure<Unit>(loaded.Error);
        }

        var today = await context.TodayAsync(loaded.Value.TenantId, cancellationToken);
        var set = loaded.Value.SetTrialEnd(command.EndsOn, today);
        if (set.IsFailure)
        {
            return Result.Failure<Unit>(set.Error);
        }

        context.Audit(loaded.Value.TenantId, AuditAction.Update, AuditEntityType.Subscription, loaded.Value.Id.Value, nameof(Subscription.TrialEndsOn));
        return Result.Success(Unit.Value);
    }
}

internal sealed class RenewSubscriptionHandler(SubscriptionCommandContext context) : ICommandHandler<RenewSubscriptionCommand, Unit>
{
    public async Task<Result<Unit>> Handle(RenewSubscriptionCommand command, CancellationToken cancellationToken)
    {
        var loaded = await context.LoadAsync(command.SchoolId, cancellationToken);
        if (loaded.IsFailure)
        {
            return Result.Failure<Unit>(loaded.Error);
        }

        var subscription = loaded.Value;
        var renewed = subscription.Renew(
            await context.TodayAsync(subscription.TenantId, cancellationToken),
            await context.PlanOfAsync(subscription, cancellationToken),
            await context.ActiveStudentsAsync(subscription.TenantId, cancellationToken));
        if (renewed.IsFailure)
        {
            return Result.Failure<Unit>(renewed.Error);
        }

        context.Audit(subscription.TenantId, AuditAction.Create, AuditEntityType.SubscriptionCharge, subscription.Charges[^1].Id.Value);
        context.Audit(
            subscription.TenantId,
            AuditAction.Update,
            AuditEntityType.Subscription,
            subscription.Id.Value,
            nameof(Subscription.PeriodStart),
            nameof(Subscription.PeriodEnd));
        return Result.Success(Unit.Value);
    }
}

internal sealed class CancelSubscriptionHandler(SubscriptionCommandContext context) : ICommandHandler<CancelSubscriptionCommand, Unit>
{
    public async Task<Result<Unit>> Handle(CancelSubscriptionCommand command, CancellationToken cancellationToken)
    {
        var loaded = await context.LoadAsync(command.SchoolId, cancellationToken);
        if (loaded.IsFailure)
        {
            return Result.Failure<Unit>(loaded.Error);
        }

        var cancelled = loaded.Value.Cancel(await context.TodayAsync(loaded.Value.TenantId, cancellationToken));
        if (cancelled.IsFailure)
        {
            return Result.Failure<Unit>(cancelled.Error);
        }

        context.Audit(loaded.Value.TenantId, AuditAction.Update, AuditEntityType.Subscription, loaded.Value.Id.Value, nameof(Subscription.CancelledOn));
        return Result.Success(Unit.Value);
    }
}

internal sealed class ReactivateSubscriptionHandler(SubscriptionCommandContext context) : ICommandHandler<ReactivateSubscriptionCommand, Unit>
{
    public async Task<Result<Unit>> Handle(ReactivateSubscriptionCommand command, CancellationToken cancellationToken)
    {
        var loaded = await context.LoadAsync(command.SchoolId, cancellationToken);
        if (loaded.IsFailure)
        {
            return Result.Failure<Unit>(loaded.Error);
        }

        var reactivated = loaded.Value.Reactivate();
        if (reactivated.IsFailure)
        {
            return Result.Failure<Unit>(reactivated.Error);
        }

        context.Audit(loaded.Value.TenantId, AuditAction.Update, AuditEntityType.Subscription, loaded.Value.Id.Value, nameof(Subscription.CancelledOn));
        return Result.Success(Unit.Value);
    }
}

internal sealed class SuspendSubscriptionHandler(SubscriptionCommandContext context, TimeProvider timeProvider)
    : ICommandHandler<SuspendSubscriptionCommand, Unit>
{
    public async Task<Result<Unit>> Handle(SuspendSubscriptionCommand command, CancellationToken cancellationToken)
    {
        var loaded = await context.LoadAsync(command.SchoolId, cancellationToken);
        if (loaded.IsFailure)
        {
            return Result.Failure<Unit>(loaded.Error);
        }

        var suspended = loaded.Value.Suspend(timeProvider.GetUtcNow(), command.Reason);
        if (suspended.IsFailure)
        {
            return Result.Failure<Unit>(suspended.Error);
        }

        context.Audit(loaded.Value.TenantId, AuditAction.Update, AuditEntityType.Subscription, loaded.Value.Id.Value, nameof(Subscription.SuspendedAt));
        return Result.Success(Unit.Value);
    }
}

internal sealed class ResumeSubscriptionHandler(SubscriptionCommandContext context) : ICommandHandler<ResumeSubscriptionCommand, Unit>
{
    public async Task<Result<Unit>> Handle(ResumeSubscriptionCommand command, CancellationToken cancellationToken)
    {
        var loaded = await context.LoadAsync(command.SchoolId, cancellationToken);
        if (loaded.IsFailure)
        {
            return Result.Failure<Unit>(loaded.Error);
        }

        var subscription = loaded.Value;
        var before = subscription.Charges.Count;
        var resumed = subscription.Resume(
            await context.TodayAsync(subscription.TenantId, cancellationToken),
            await context.PlanOfAsync(subscription, cancellationToken),
            await context.ActiveStudentsAsync(subscription.TenantId, cancellationToken));
        if (resumed.IsFailure)
        {
            return Result.Failure<Unit>(resumed.Error);
        }

        context.Audit(subscription.TenantId, AuditAction.Update, AuditEntityType.Subscription, subscription.Id.Value, nameof(Subscription.SuspendedAt));
        foreach (var charge in subscription.Charges.Skip(before))
        {
            // A period opened on resuming is charged like the nightly job's (DEC-721).
            context.Audit(subscription.TenantId, AuditAction.Create, AuditEntityType.SubscriptionCharge, charge.Id.Value);
        }

        return Result.Success(Unit.Value);
    }
}

internal sealed class RecordSubscriptionPaymentHandler(SubscriptionCommandContext context)
    : ICommandHandler<RecordSubscriptionPaymentCommand, Guid>
{
    public async Task<Result<Guid>> Handle(RecordSubscriptionPaymentCommand command, CancellationToken cancellationToken)
    {
        var loaded = await context.LoadAsync(command.SchoolId, cancellationToken);
        if (loaded.IsFailure)
        {
            return Result.Failure<Guid>(loaded.Error);
        }

        var subscription = loaded.Value;
        var payment = subscription.RecordPayment(
            SubscriptionChargeId.From(command.ChargeId),
            command.Amount.ToMoney().Value,
            command.PaidOn,
            command.Method,
            command.Reference,
            command.Note);
        if (payment.IsFailure)
        {
            return Result.Failure<Guid>(payment.Error);
        }

        context.Audit(subscription.TenantId, AuditAction.Create, AuditEntityType.SubscriptionPayment, payment.Value.Id.Value);
        return Result.Success(payment.Value.Id.Value);
    }
}

internal sealed class VoidSubscriptionChargeHandler(SubscriptionCommandContext context, TimeProvider timeProvider)
    : ICommandHandler<VoidSubscriptionChargeCommand, Unit>
{
    public async Task<Result<Unit>> Handle(VoidSubscriptionChargeCommand command, CancellationToken cancellationToken)
    {
        var loaded = await context.LoadAsync(command.SchoolId, cancellationToken);
        if (loaded.IsFailure)
        {
            return Result.Failure<Unit>(loaded.Error);
        }

        var voided = loaded.Value.VoidCharge(SubscriptionChargeId.From(command.ChargeId), command.Reason, timeProvider.GetUtcNow());
        if (voided.IsFailure)
        {
            return Result.Failure<Unit>(voided.Error);
        }

        context.Audit(loaded.Value.TenantId, AuditAction.Update, AuditEntityType.SubscriptionCharge, command.ChargeId, nameof(SubscriptionCharge.VoidedAt));
        return Result.Success(Unit.Value);
    }
}

internal sealed class VoidSubscriptionPaymentHandler(SubscriptionCommandContext context, TimeProvider timeProvider)
    : ICommandHandler<VoidSubscriptionPaymentCommand, Unit>
{
    public async Task<Result<Unit>> Handle(VoidSubscriptionPaymentCommand command, CancellationToken cancellationToken)
    {
        var loaded = await context.LoadAsync(command.SchoolId, cancellationToken);
        if (loaded.IsFailure)
        {
            return Result.Failure<Unit>(loaded.Error);
        }

        var voided = loaded.Value.VoidPayment(SubscriptionPaymentId.From(command.PaymentId), command.Reason, timeProvider.GetUtcNow());
        if (voided.IsFailure)
        {
            return Result.Failure<Unit>(voided.Error);
        }

        context.Audit(loaded.Value.TenantId, AuditAction.Update, AuditEntityType.SubscriptionPayment, command.PaymentId, nameof(SubscriptionPayment.VoidedAt));
        return Result.Success(Unit.Value);
    }
}

/// <summary>The nightly job for one school (DEC-728): opens every period the school's auto-renewal is behind on.</summary>
internal sealed class RenewDueSubscriptionHandler(SubscriptionCommandContext context) : ICommandHandler<RenewDueSubscriptionCommand, int>
{
    public async Task<Result<int>> Handle(RenewDueSubscriptionCommand command, CancellationToken cancellationToken)
    {
        var school = SchoolId.From(command.SchoolId);
        if (await context.Subscriptions.GetAsync(school, cancellationToken) is not { } subscription)
        {
            return Result.Success(0);
        }

        var today = await context.TodayAsync(school, cancellationToken);
        if (subscription.CoveredUntil is not { } covered || covered >= today)
        {
            return Result.Success(0);
        }

        var before = subscription.Charges.Count;
        var opened = subscription.CatchUp(
            today,
            await context.PlanOfAsync(subscription, cancellationToken),
            await context.ActiveStudentsAsync(school, cancellationToken));
        foreach (var charge in subscription.Charges.Skip(before))
        {
            context.Audit(school, AuditAction.Create, AuditEntityType.SubscriptionCharge, charge.Id.Value);
        }

        return Result.Success(opened);
    }
}

/// <summary>S-05 (DEC-723): the School Admin reads the own school's subscription; it cannot change it.</summary>
public sealed record GetMySubscriptionQuery : IQuery<SubscriptionDto>;

/// <summary>The shell's banner (DEC-723, DEC-731): the access today and the limits near or reached; for the School Admin and coaches.</summary>
public sealed record SubscriptionStatusDto(bool HasSubscription, string? PlanName, SubscriptionAccessDto Access, IReadOnlyList<LimitUsageDto> LimitAlerts);

public sealed record GetSubscriptionStatusQuery : IQuery<SubscriptionStatusDto>;

internal sealed class GetMySubscriptionHandler(SubscriptionReader reader, Abstractions.Authentication.ICurrentUser currentUser)
    : IQueryHandler<GetMySubscriptionQuery, SubscriptionDto>
{
    public async Task<Result<SubscriptionDto>> Handle(GetMySubscriptionQuery query, CancellationToken cancellationToken) =>
        await reader.ReadAsync(currentUser.RequireTenant(), cancellationToken) is { } dto
            ? Result.Success(dto)
            : Result.Failure<SubscriptionDto>(SubscriptionErrors.NotFound);
}

internal sealed class GetSubscriptionStatusHandler(
    Contracts.ISubscriptionGate gate,
    ISubscriptionRepository subscriptions,
    ISchoolUsageReader usage,
    Abstractions.Authentication.ICurrentUser currentUser) : IQueryHandler<GetSubscriptionStatusQuery, SubscriptionStatusDto>
{
    public async Task<Result<SubscriptionStatusDto>> Handle(GetSubscriptionStatusQuery query, CancellationToken cancellationToken)
    {
        var school = currentUser.RequireTenant();
        var access = SubscriptionAccessDto.From(await gate.AccessAsync(school, cancellationToken));
        if (await gate.PlanAsync(school, cancellationToken) is not { } plan)
        {
            return Result.Success(new SubscriptionStatusDto(false, null, access, []));
        }

        var own = (await subscriptions.ListAsync([school], cancellationToken)) is [var subscription, ..] ? subscription.EffectiveLimits(plan) : plan.Limits;
        var alerts = LimitUsageDto.For(await usage.ForSchoolAsync(school, cancellationToken), own).Where(u => u.Level != UsageLevel.Ok).ToList();
        return Result.Success(new SubscriptionStatusDto(true, plan.Name, access, alerts));
    }
}
