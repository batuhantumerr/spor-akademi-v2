using SporAkademi.Domain.SharedKernel;

namespace SporAkademi.Domain.Tenancy;

public readonly record struct SubscriptionId(Guid Value) : IEntityId<SubscriptionId>
{
    public static SubscriptionId From(Guid value) => new(value);
}

public readonly record struct SubscriptionChargeId(Guid Value) : IEntityId<SubscriptionChargeId>
{
    public static SubscriptionChargeId From(Guid value) => new(value);
}

public readonly record struct SubscriptionPaymentId(Guid Value) : IEntityId<SubscriptionPaymentId>
{
    public static SubscriptionPaymentId From(Guid value) => new(value);
}

/// <summary>Where a subscription is in its life (DEC-714). Suspension and cancellation are kept apart, see <see cref="Subscription.Status"/>.</summary>
public enum SubscriptionPhase
{
    Trialing,
    Active,
}

/// <summary>The status the Platform Admin sees (DEC-714): suspension wins over cancellation, cancellation over the phase.</summary>
public enum SubscriptionStatus
{
    Trialing,
    Active,

    /// <summary>Ends with the current period (or trial) and is not renewed.</summary>
    Cancelled,

    /// <summary>The Platform Admin's decision: nobody of the school signs in (DEC-717).</summary>
    Suspended,
}

public enum SubscriptionPaymentMethod
{
    BankTransfer,
    CreditCard,
    Cash,
    Other,
}

/// <summary>What the school may do today (DEC-715).</summary>
public enum SubscriptionAccess
{
    /// <summary>Everything, no warning.</summary>
    Full,

    /// <summary>Everything, with a warning: a charge is overdue or the period ended, within the grace days.</summary>
    Warning,

    /// <summary>Reads only (DEC-716).</summary>
    ReadOnly,

    /// <summary>No sign-in (DEC-717).</summary>
    Suspended,
}

/// <summary>Why the access is what it is; <see cref="None"/> for full access without a note.</summary>
public enum SubscriptionAccessReason
{
    None,
    Trial,
    Overdue,
    Expired,
    Suspended,
}

/// <summary>The access of a school on one day and why (DEC-715, DEC-728).</summary>
/// <param name="Since">The day the reason began: the due day of the oldest overdue charge or the last covered day; null otherwise.</param>
/// <param name="ReadOnlyFrom">For a warning, the first day of read-only mode if nothing changes.</param>
public sealed record SubscriptionAccessState(
    SubscriptionAccess Access,
    SubscriptionAccessReason Reason,
    DateOnly? Since = null,
    DateOnly? ReadOnlyFrom = null)
{
    public static readonly SubscriptionAccessState Unrestricted = new(SubscriptionAccess.Full, SubscriptionAccessReason.None);

    public bool AllowsWrites => Access is SubscriptionAccess.Full or SubscriptionAccess.Warning;
}

/// <summary>
/// A school's SaaS subscription (S-03, DEC-714): its plan, trial, current period, the charge of every period and the
/// payments recorded against them. A platform record of one school: the Platform Admin writes it, the school reads it.
/// </summary>
public sealed class Subscription : AggregateRoot<SubscriptionId>
{
    public const int ReasonMaxLength = 200;

    /// <summary>The backing field of <see cref="Charges"/>.</summary>
    public const string ChargesField = nameof(_charges);

    private readonly List<SubscriptionCharge> _charges = [];

    private Subscription(SubscriptionId id, SchoolId tenantId, PlanId planId)
        : base(id)
    {
        TenantId = tenantId;
        PlanId = planId;
        AutoRenew = true;
    }

    // For EF Core materialization only.
    private Subscription()
        : base(default)
    {
    }

    public SchoolId TenantId { get; private set; }

    public PlanId PlanId { get; private set; }

    public SubscriptionPhase Phase { get; private set; }

    /// <summary>The last day of the trial (inclusive); kept after the trial for the record.</summary>
    public DateOnly? TrialEndsOn { get; private set; }

    /// <summary>The current paid period, both ends inclusive (DEC-728); null until the first period starts.</summary>
    public DateOnly? PeriodStart { get; private set; }

    public DateOnly? PeriodEnd { get; private set; }

    /// <summary>Whether the nightly job opens the next period when this one ends (DEC-714, DEC-731).</summary>
    public bool AutoRenew { get; private set; }

    public DateOnly? CancelledOn { get; private set; }

    public DateTimeOffset? SuspendedAt { get; private set; }

    public string? SuspensionReason { get; private set; }

    /// <summary>A price per period agreed with this school, used instead of the plan's (DEC-713).</summary>
    public decimal? CustomPrice { get; private set; }

    /// <summary>The school's own limits, replacing the plan's as a whole when set (DEC-729).</summary>
    public PlanLimits? CustomLimits { get; private set; }

    public IReadOnlyList<SubscriptionCharge> Charges => _charges;

    /// <summary>
    /// Raised by every change, those of charges and payments too, so the root row's version check (<c>xmin</c>) guards
    /// them: two concurrent payments on one charge cannot both pass the balance check (one gets Concurrency.Conflict).
    /// </summary>
    public int Revision { get; private set; }

    /// <summary>
    /// The day of the month periods start on, from the first period (DEC-732): a month without that day starts the period
    /// on its last day, and the next month goes back to the anchor, so the day never drifts.
    /// </summary>
    public int? AnchorDay { get; private set; }

    public SubscriptionStatus Status =>
        SuspendedAt is not null ? SubscriptionStatus.Suspended
        : CancelledOn is not null ? SubscriptionStatus.Cancelled
        : Phase == SubscriptionPhase.Trialing ? SubscriptionStatus.Trialing
        : SubscriptionStatus.Active;

    /// <summary>The last day the school is paid up to or tries the product until (trial end or period end).</summary>
    public DateOnly? CoveredUntil => Phase == SubscriptionPhase.Trialing ? TrialEndsOn : PeriodEnd;

    /// <summary>
    /// Starts a subscription on <paramref name="today"/> (DEC-714, DEC-724): a trial of <paramref name="trialDays"/> days
    /// when that is positive, otherwise the first period with its charge right away.
    /// </summary>
    public static Result<Subscription> Start(SchoolId school, Plan plan, DateOnly today, int trialDays, int activeStudents)
    {
        ArgumentNullException.ThrowIfNull(plan);
        if (plan.Status == PlanStatus.Archived)
        {
            return Result.Failure<Subscription>(PlanErrors.Archived);
        }

        if (trialDays is < 0 or > Plan.MaxTrialDays)
        {
            return Result.Failure<Subscription>(CommonErrors.FieldInvalid);
        }

        var subscription = new Subscription(EntityId.New<SubscriptionId>(), school, plan.Id);
        if (trialDays > 0)
        {
            subscription.Phase = SubscriptionPhase.Trialing;
            subscription.TrialEndsOn = today.AddDays(trialDays - 1);
        }
        else
        {
            subscription.OpenPeriod(today, plan, activeStudents);
        }

        return Result.Success(subscription);
    }

    /// <summary>Moves the school to another plan: limits and features at once, the price from the next charge (DEC-713).</summary>
    public Result ChangePlan(Plan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        if (plan.Status == PlanStatus.Archived && plan.Id != PlanId)
        {
            return Result.Failure(PlanErrors.Archived);
        }

        PlanId = plan.Id;
        Touch();
        return Result.Success();
    }

    /// <summary>Sets the trial's last day; only during the trial, and not before today.</summary>
    public Result SetTrialEnd(DateOnly endsOn, DateOnly today)
    {
        if (Phase != SubscriptionPhase.Trialing)
        {
            return Result.Failure(SubscriptionErrors.NotTrialing);
        }

        if (endsOn < today)
        {
            return Result.Failure(SubscriptionErrors.DateInPast);
        }

        TrialEndsOn = endsOn;
        Touch();
        return Result.Success();
    }

    /// <summary>
    /// Opens the next period now, by hand (e.g. a year paid in advance): after the current period, or today when the
    /// subscription is in its trial (which then ends) or its period ended before today.
    /// </summary>
    public Result Renew(DateOnly today, Plan plan, int activeStudents)
    {
        ArgumentNullException.ThrowIfNull(plan);
        if (SuspendedAt is not null)
        {
            return Result.Failure(SubscriptionErrors.Suspended);
        }

        // A cancelled subscription is not renewed (DEC-714): reactivate it first.
        if (CancelledOn is not null)
        {
            return Result.Failure(SubscriptionErrors.AlreadyCancelled);
        }

        if (Phase == SubscriptionPhase.Trialing)
        {
            if (TrialEndsOn >= today)
            {
                TrialEndsOn = today.AddDays(-1);
            }

            OpenPeriod(today, plan, activeStudents);
            return Result.Success();
        }

        var next = PeriodEnd!.Value.AddDays(1);
        OpenPeriod(next < today ? today : next, plan, activeStudents);
        return Result.Success();
    }

    /// <summary>
    /// The nightly job (DEC-728): while the subscription renews on its own and today is past the covered days, opens the
    /// next period, one charge per missed period. Idempotent: nothing happens once today is covered.
    /// </summary>
    /// <returns>The number of periods opened.</returns>
    public int CatchUp(DateOnly today, Plan plan, int activeStudents)
    {
        ArgumentNullException.ThrowIfNull(plan);
        if (!AutoRenew || CancelledOn is not null || SuspendedAt is not null)
        {
            return 0;
        }

        var opened = 0;
        while (CoveredUntil is { } covered && covered < today)
        {
            OpenPeriod(covered.AddDays(1), plan, activeStudents);
            opened++;
        }

        return opened;
    }

    public void SetAutoRenew(bool autoRenew)
    {
        AutoRenew = autoRenew;
        Touch();
    }

    /// <summary>The price per period agreed with this school, or null for the plan's price.</summary>
    public void SetCustomPrice(Money? price)
    {
        CustomPrice = price?.Amount;
        Touch();
    }

    public void SetCustomLimits(PlanLimits? limits)
    {
        CustomLimits = limits;
        Touch();
    }

    /// <summary>Ends with the current period or trial; a trial cancelled is never charged (DEC-731).</summary>
    public Result Cancel(DateOnly today)
    {
        if (CancelledOn is not null)
        {
            return Result.Failure(SubscriptionErrors.AlreadyCancelled);
        }

        CancelledOn = today;
        Touch();
        return Result.Success();
    }

    public Result Reactivate()
    {
        if (CancelledOn is null)
        {
            return Result.Failure(SubscriptionErrors.NotCancelled);
        }

        CancelledOn = null;
        Touch();
        return Result.Success();
    }

    public Result Suspend(DateTimeOffset now, string? reason)
    {
        if (SuspendedAt is not null)
        {
            return Result.Failure(SubscriptionErrors.Suspended);
        }

        var trimmed = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (trimmed?.Length > ReasonMaxLength)
        {
            return Result.Failure(CommonErrors.FieldTooLong);
        }

        SuspendedAt = now;
        SuspensionReason = trimmed;
        Touch();
        return Result.Success();
    }

    /// <summary>
    /// Lifts the suspension. When the covered days ended while suspended and the subscription renews on its own, the
    /// next period starts today: the suspended days are not charged.
    /// </summary>
    public Result Resume(DateOnly today, Plan plan, int activeStudents)
    {
        ArgumentNullException.ThrowIfNull(plan);
        if (SuspendedAt is null)
        {
            return Result.Failure(SubscriptionErrors.NotSuspended);
        }

        SuspendedAt = null;
        SuspensionReason = null;
        Touch();
        if (AutoRenew && CancelledOn is null && CoveredUntil is { } covered && covered < today)
        {
            if (Phase == SubscriptionPhase.Trialing)
            {
                TrialEndsOn = covered;
            }

            OpenPeriod(today, plan, activeStudents);
        }

        return Result.Success();
    }

    public Result<SubscriptionPayment> RecordPayment(
        SubscriptionChargeId chargeId,
        Money amount,
        DateOnly paidOn,
        SubscriptionPaymentMethod method,
        string? reference,
        string? note)
    {
        if (_charges.SingleOrDefault(c => c.Id == chargeId) is not { } charge)
        {
            return Result.Failure<SubscriptionPayment>(SubscriptionErrors.ChargeNotFound);
        }

        var payment = charge.RecordPayment(amount, paidOn, method, reference, note);
        if (payment.IsSuccess)
        {
            Touch();
        }

        return payment;
    }

    public Result VoidCharge(SubscriptionChargeId chargeId, string reason, DateTimeOffset now)
    {
        var voided = _charges.SingleOrDefault(c => c.Id == chargeId) is { } charge
            ? charge.Void(reason, now)
            : Result.Failure(SubscriptionErrors.ChargeNotFound);
        if (voided.IsSuccess)
        {
            Touch();
        }

        return voided;
    }

    public Result VoidPayment(SubscriptionPaymentId paymentId, string reason, DateTimeOffset now)
    {
        var voided = _charges.SelectMany(c => c.Payments).SingleOrDefault(p => p.Id == paymentId) is { } payment
            ? payment.Void(reason, now)
            : Result.Failure(SubscriptionErrors.PaymentNotFound);
        if (voided.IsSuccess)
        {
            Touch();
        }

        return voided;
    }

    /// <summary>
    /// The access on <paramref name="today"/> (DEC-715, DEC-728): suspended; else the worse of an overdue charge and
    /// covered days that ended, each a warning for <paramref name="graceDays"/> days and read-only after; else full.
    /// </summary>
    public SubscriptionAccessState AccessOn(DateOnly today, int graceDays) =>
        AccessFor(SuspendedAt is not null, Phase == SubscriptionPhase.Trialing, CoveredUntil, EarliestOpenDue, today, graceDays);

    /// <summary>The due day of the oldest charge still open, if any.</summary>
    public DateOnly? EarliestOpenDue => _charges.Where(c => c.IsOpen).Select(c => (DateOnly?)c.DueOn).Min();

    /// <summary>
    /// The rule of <see cref="AccessOn"/> on the few values it needs, so a cached summary of a subscription gives the
    /// same answer as the aggregate (DEC-725).
    /// </summary>
    public static SubscriptionAccessState AccessFor(
        bool suspended,
        bool trialing,
        DateOnly? coveredUntil,
        DateOnly? earliestOpenDue,
        DateOnly today,
        int graceDays)
    {
        if (suspended)
        {
            return new SubscriptionAccessState(SubscriptionAccess.Suspended, SubscriptionAccessReason.Suspended);
        }

        var states = new List<SubscriptionAccessState>();
        if (earliestOpenDue is { } due && due < today)
        {
            states.Add(Late(SubscriptionAccessReason.Overdue, due, today, graceDays));
        }

        if (coveredUntil is { } covered && covered < today)
        {
            states.Add(Late(SubscriptionAccessReason.Expired, covered, today, graceDays));
        }

        if (states.Count > 0)
        {
            return states.OrderByDescending(s => s.Access).ThenBy(s => s.Since).First();
        }

        return trialing
            ? new SubscriptionAccessState(SubscriptionAccess.Full, SubscriptionAccessReason.Trial)
            : SubscriptionAccessState.Unrestricted;
    }

    /// <summary>The limits that apply: the school's own when set, else the plan's (DEC-729).</summary>
    public PlanLimits EffectiveLimits(Plan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return CustomLimits ?? plan.Limits;
    }

    private static SubscriptionAccessState Late(SubscriptionAccessReason reason, DateOnly since, DateOnly today, int graceDays)
    {
        var readOnlyFrom = since.AddDays(graceDays + 1);
        return today < readOnlyFrom
            ? new SubscriptionAccessState(SubscriptionAccess.Warning, reason, since, readOnlyFrom)
            : new SubscriptionAccessState(SubscriptionAccess.ReadOnly, reason, since);
    }

    /// <summary>
    /// The first day after the period that starts on <paramref name="start"/> (DEC-732): a month or a year later, on the
    /// anchor day, or that month's last day when it is shorter.
    /// </summary>
    public static DateOnly NextStart(DateOnly start, BillingPeriod period, int anchorDay)
    {
        var next = period == BillingPeriod.Yearly ? start.AddYears(1) : start.AddMonths(1);
        var day = Math.Min(anchorDay, DateTime.DaysInMonth(next.Year, next.Month));
        return new DateOnly(next.Year, next.Month, day);
    }

    private void Touch() => Revision++;

    private void OpenPeriod(DateOnly start, Plan plan, int activeStudents)
    {
        AnchorDay ??= start.Day;
        var end = NextStart(start, plan.BillingPeriod, AnchorDay.Value).AddDays(-1);
        var tier = plan.TierFor(activeStudents);
        var amount = CustomPrice is { } custom ? Money.Try(custom) : plan.PriceFor(activeStudents);
        _charges.Add(new SubscriptionCharge(TenantId, Id, start, end, plan, activeStudents, tier.UpToStudents, amount));
        Phase = SubscriptionPhase.Active;
        PeriodStart = start;
        PeriodEnd = end;
        Touch();
    }
}

/// <summary>
/// The charge of one period (DEC-713): the amount is fixed when it is issued, with the plan, the student count and the
/// tier it was computed from. Due on the first day of the period (DEC-728).
/// </summary>
public sealed class SubscriptionCharge : Entity<SubscriptionChargeId>
{
    public const string PaymentsField = nameof(_payments);

    private readonly List<SubscriptionPayment> _payments = [];

    internal SubscriptionCharge(
        SchoolId tenantId,
        SubscriptionId subscriptionId,
        DateOnly periodStart,
        DateOnly periodEnd,
        Plan plan,
        int activeStudents,
        int? tierUpToStudents,
        Money amount)
        : base(EntityId.New<SubscriptionChargeId>())
    {
        TenantId = tenantId;
        SubscriptionId = subscriptionId;
        PeriodStart = periodStart;
        PeriodEnd = periodEnd;
        DueOn = periodStart;
        PlanId = plan.Id;
        PlanName = plan.Name;
        ActiveStudents = activeStudents;
        TierUpToStudents = tierUpToStudents;
        Amount = amount;
    }

    // For EF Core materialization only.
    private SubscriptionCharge()
        : base(default)
    {
        PlanName = null!;
        Amount = null!;
    }

    public SchoolId TenantId { get; private set; }

    public SubscriptionId SubscriptionId { get; private set; }

    public DateOnly PeriodStart { get; private set; }

    public DateOnly PeriodEnd { get; private set; }

    public DateOnly DueOn { get; private set; }

    public PlanId PlanId { get; private set; }

    /// <summary>The plan's name when the charge was issued.</summary>
    public string PlanName { get; private set; }

    public int ActiveStudents { get; private set; }

    public int? TierUpToStudents { get; private set; }

    public Money Amount { get; private set; }

    public DateTimeOffset? VoidedAt { get; private set; }

    public string? VoidReason { get; private set; }

    public IReadOnlyList<SubscriptionPayment> Payments => _payments;

    public bool IsVoided => VoidedAt is not null;

    public Money Paid => _payments.Where(p => !p.IsVoided).Aggregate(Money.Zero, (sum, p) => sum.Add(p.Amount));

    /// <summary>What is still owed; zero for a voided charge.</summary>
    public Money Balance => IsVoided || Paid >= Amount ? Money.Zero : Amount.Subtract(Paid);

    /// <summary>Not voided and not fully paid.</summary>
    public bool IsOpen => !IsVoided && Balance > Money.Zero;

    internal Result<SubscriptionPayment> RecordPayment(Money amount, DateOnly paidOn, SubscriptionPaymentMethod method, string? reference, string? note)
    {
        if (IsVoided)
        {
            return Result.Failure<SubscriptionPayment>(SubscriptionErrors.ChargeVoided);
        }

        if (amount <= Money.Zero || amount > Balance)
        {
            return Result.Failure<SubscriptionPayment>(SubscriptionErrors.PaymentExceedsBalance);
        }

        var payment = SubscriptionPayment.Create(TenantId, Id, amount, paidOn, method, reference, note);
        if (payment.IsSuccess)
        {
            _payments.Add(payment.Value);
        }

        return payment;
    }

    internal Result Void(string reason, DateTimeOffset now)
    {
        if (IsVoided)
        {
            return Result.Failure(SubscriptionErrors.ChargeVoided);
        }

        if (_payments.Any(p => !p.IsVoided))
        {
            return Result.Failure(SubscriptionErrors.ChargeHasPayments);
        }

        var checkedReason = SubscriptionPayment.CheckReason(reason);
        if (checkedReason.IsFailure)
        {
            return Result.Failure(checkedReason.Error);
        }

        VoidedAt = now;
        VoidReason = checkedReason.Value;
        return Result.Success();
    }
}

/// <summary>A payment the Platform Admin recorded by hand (DEC-720). Never deleted; voided with a reason.</summary>
public sealed class SubscriptionPayment : Entity<SubscriptionPaymentId>
{
    public const int ReferenceMaxLength = 100;
    public const int NoteMaxLength = 500;

    private SubscriptionPayment(
        SchoolId tenantId,
        SubscriptionChargeId chargeId,
        Money amount,
        DateOnly paidOn,
        SubscriptionPaymentMethod method,
        string? reference,
        string? note)
        : base(EntityId.New<SubscriptionPaymentId>())
    {
        TenantId = tenantId;
        ChargeId = chargeId;
        Amount = amount;
        PaidOn = paidOn;
        Method = method;
        Reference = reference;
        Note = note;
    }

    // For EF Core materialization only.
    private SubscriptionPayment()
        : base(default) => Amount = null!;

    public SchoolId TenantId { get; private set; }

    public SubscriptionChargeId ChargeId { get; private set; }

    public Money Amount { get; private set; }

    public DateOnly PaidOn { get; private set; }

    public SubscriptionPaymentMethod Method { get; private set; }

    public string? Reference { get; private set; }

    /// <summary>Visible to the school too (DEC-731); no personal data.</summary>
    public string? Note { get; private set; }

    public DateTimeOffset? VoidedAt { get; private set; }

    public string? VoidReason { get; private set; }

    public bool IsVoided => VoidedAt is not null;

    internal static Result<SubscriptionPayment> Create(
        SchoolId tenantId,
        SubscriptionChargeId chargeId,
        Money amount,
        DateOnly paidOn,
        SubscriptionPaymentMethod method,
        string? reference,
        string? note)
    {
        var trimmedReference = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim();
        var trimmedNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (trimmedReference?.Length > ReferenceMaxLength || trimmedNote?.Length > NoteMaxLength)
        {
            return Result.Failure<SubscriptionPayment>(CommonErrors.FieldTooLong);
        }

        return Enum.IsDefined(method)
            ? Result.Success(new SubscriptionPayment(tenantId, chargeId, amount, paidOn, method, trimmedReference, trimmedNote))
            : Result.Failure<SubscriptionPayment>(CommonErrors.FieldInvalid);
    }

    internal Result Void(string reason, DateTimeOffset now)
    {
        if (IsVoided)
        {
            return Result.Failure(SubscriptionErrors.PaymentVoided);
        }

        var checkedReason = CheckReason(reason);
        if (checkedReason.IsFailure)
        {
            return Result.Failure(checkedReason.Error);
        }

        VoidedAt = now;
        VoidReason = checkedReason.Value;
        return Result.Success();
    }

    internal static Result<string> CheckReason(string? reason)
    {
        var trimmed = reason?.Trim() ?? string.Empty;
        return trimmed.Length == 0 ? Result.Failure<string>(CommonErrors.FieldRequired)
            : trimmed.Length > Subscription.ReasonMaxLength ? Result.Failure<string>(CommonErrors.FieldTooLong)
            : Result.Success(trimmed);
    }
}

public static class SubscriptionErrors
{
    public static readonly Error NotFound = Error.NotFound("Subscription.NotFound", "The school has no subscription.");
    public static readonly Error AlreadyExists = Error.Conflict("Subscription.AlreadyExists", "The school already has a subscription.");
    public static readonly Error NotTrialing = Error.BusinessRule("Subscription.NotTrialing", "The subscription is not in its trial.");
    public static readonly Error DateInPast = Error.Validation("Subscription.DateInPast", "The date is before today.");
    public static readonly Error AlreadyCancelled = Error.BusinessRule("Subscription.AlreadyCancelled", "The subscription is already cancelled.");
    public static readonly Error NotCancelled = Error.BusinessRule("Subscription.NotCancelled", "The subscription is not cancelled.");
    public static readonly Error Suspended = Error.BusinessRule("Subscription.Suspended", "The subscription is suspended.");
    public static readonly Error NotSuspended = Error.BusinessRule("Subscription.NotSuspended", "The subscription is not suspended.");
    public static readonly Error ChargeNotFound = Error.NotFound("Subscription.ChargeNotFound", "Charge not found.");
    public static readonly Error ChargeVoided = Error.BusinessRule("Subscription.ChargeVoided", "The charge is voided.");
    public static readonly Error ChargeHasPayments = Error.BusinessRule(
        "Subscription.ChargeHasPayments", "The charge has payments; void them first.");
    public static readonly Error PaymentNotFound = Error.NotFound("Subscription.PaymentNotFound", "Payment not found.");
    public static readonly Error PaymentVoided = Error.BusinessRule("Subscription.PaymentVoided", "The payment is already voided.");
    public static readonly Error PaymentExceedsBalance = Error.BusinessRule(
        "Subscription.PaymentExceedsBalance", "The amount must be positive and at most the open balance.");
}
