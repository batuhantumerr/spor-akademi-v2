using SporAkademi.Domain.SharedKernel;
using SporAkademi.Domain.Tenancy;

namespace SporAkademi.Application.Tenancy.Contracts;

/// <summary>
/// What a school may do under its SaaS subscription (S-05, DEC-715 – DEC-718): other modules ask it before they add
/// something a plan limits, and the API asks it before a school user's write. A school without a subscription may do
/// everything (DEC-715).
/// </summary>
public interface ISubscriptionGate
{
    /// <summary>Today's access of <paramref name="school"/>, from a cached summary (DEC-725).</summary>
    Task<SubscriptionAccessState> AccessAsync(SchoolId school, CancellationToken cancellationToken);

    /// <summary>
    /// Success when <paramref name="adding"/> more of <paramref name="kind"/> fit under the school's limit; otherwise
    /// <c>Subscription.LimitReached</c> naming the limit (DEC-718). Storage is counted in bytes.
    /// </summary>
    Task<Result> EnsureCanAddAsync(SchoolId school, LimitKind kind, long adding, CancellationToken cancellationToken);

    /// <summary>The limits that apply to the school (its own or its plan's, DEC-729), or null without a subscription.</summary>
    Task<PlanLimits?> LimitsAsync(SchoolId school, CancellationToken cancellationToken);

    /// <summary>The plan of the school's subscription, or null without one (for the plan-controlled flags, DEC-727). Untracked and not cached.</summary>
    Task<Plan?> PlanAsync(SchoolId school, CancellationToken cancellationToken);
}

public static class SubscriptionGateErrors
{
    public const string LimitArgument = "limit";

    public static readonly Error LimitReached = Error.BusinessRule(
        "Subscription.LimitReached", "The school's plan limit is reached.");

    public static readonly Error ReadOnly = Error.Forbidden(
        "Subscription.ReadOnly", "The school's subscription allows reading only.");

    public static readonly Error SchoolSuspended = Error.Forbidden(
        "Subscription.SchoolSuspended", "The school's subscription is suspended.");

    public static Error LimitReachedFor(LimitKind kind) =>
        LimitReached.WithArgument(LimitArgument, kind.ToString().ToLowerInvariant());
}
