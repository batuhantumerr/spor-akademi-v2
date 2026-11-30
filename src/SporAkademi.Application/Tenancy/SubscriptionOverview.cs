using SporAkademi.Application.Abstractions;
using SporAkademi.Application.Abstractions.Messaging;
using SporAkademi.Domain.SharedKernel;
using SporAkademi.Domain.Tenancy;

namespace SporAkademi.Application.Tenancy;

/// <summary>A school's subscription in one line, for the school list (S-04, DEC-722).</summary>
public sealed record SchoolSubscriptionSummary(
    Guid PlanId,
    string PlanName,
    SubscriptionStatus Status,
    SubscriptionAccess Access,
    SubscriptionAccessReason AccessReason,
    DateOnly? CoveredUntil,
    bool AutoRenew,
    MoneyDto OpenBalance,
    UsageLevel WorstUsage);

public sealed record OverdueChargeDto(
    Guid SchoolId,
    string SchoolName,
    Guid ChargeId,
    DateOnly PeriodStart,
    DateOnly DueOn,
    int DaysLate,
    MoneyDto Balance,
    SubscriptionAccess Access);

public enum UpcomingKind
{
    TrialEnds,
    PeriodEnds,
}

public sealed record UpcomingEndDto(Guid SchoolId, string SchoolName, UpcomingKind Kind, DateOnly On, bool AutoRenew, string PlanName);

public sealed record LimitAlertDto(Guid SchoolId, string SchoolName, LimitKind Kind, long Used, int Limit, UsageLevel Level);

public sealed record PlanCountDto(Guid PlanId, string PlanName, int Schools);

public sealed record StatusCountDto(string Status, int Schools);

/// <summary>The Platform Admin's dashboard (S-04, DEC-722, DEC-730).</summary>
public sealed record PlatformSummaryDto(
    int Schools,
    MoneyDto MonthlyRecurringRevenue,
    MoneyDto OpenBalance,
    MoneyDto OverdueBalance,
    IReadOnlyList<StatusCountDto> ByStatus,
    IReadOnlyList<PlanCountDto> ByPlan,
    IReadOnlyList<OverdueChargeDto> Overdue,
    IReadOnlyList<UpcomingEndDto> Upcoming,
    IReadOnlyList<LimitAlertDto> LimitAlerts);

public sealed record GetPlatformSummaryQuery : IQuery<PlatformSummaryDto>;

/// <summary>Every subscription with its plan, the school's today and usage, read once for the list and the summary.</summary>
internal sealed record SubscriptionView(Subscription Subscription, Plan Plan, DateOnly Today, SchoolUsage Usage, SubscriptionAccessState Access);

internal sealed class SubscriptionViews(
    ISubscriptionRepository subscriptions,
    IPlanRepository plans,
    ISchoolUsageReader usage,
    Contracts.ITenancyModule tenancy,
    ISubscriptionSettings settings)
{
    /// <param name="counts">The usage already read by the caller, so one request counts once.</param>
    public async Task<Dictionary<SchoolId, SubscriptionView>> LoadAsync(
        IReadOnlyCollection<SchoolId>? schools,
        CancellationToken cancellationToken,
        IReadOnlyDictionary<SchoolId, SchoolUsage>? counts = null)
    {
        var list = await subscriptions.ListAsync(schools, cancellationToken);
        if (list.Count == 0)
        {
            return [];
        }

        var planById = (await plans.ListAsync(cancellationToken)).ToDictionary(p => p.Id);
        counts ??= await usage.AllAsync(cancellationToken);
        var views = new Dictionary<SchoolId, SubscriptionView>();
        foreach (var subscription in list)
        {
            var today = await tenancy.TodayAsync(subscription.TenantId, cancellationToken);
            views[subscription.TenantId] = new SubscriptionView(
                subscription,
                planById[subscription.PlanId],
                today,
                counts.GetValueOrDefault(subscription.TenantId) ?? SchoolUsage.None,
                subscription.AccessOn(today, settings.GraceDays));
        }

        return views;
    }

    public static SchoolSubscriptionSummary Summarize(SubscriptionView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        var subscription = view.Subscription;
        var usage = LimitUsageDto.For(view.Usage, subscription.EffectiveLimits(view.Plan));
        return new SchoolSubscriptionSummary(
            view.Plan.Id.Value,
            view.Plan.Name,
            subscription.Status,
            view.Access.Access,
            view.Access.Reason,
            subscription.CoveredUntil,
            subscription.AutoRenew,
            MoneyDto.From(subscription.Charges.Aggregate(Money.Zero, (sum, c) => sum.Add(c.Balance))),
            usage.Max(u => u.Level));
    }
}

/// <summary>S-04 (DEC-722, DEC-730): recurring revenue, receivables, ends in the next 30 days and schools near a limit.</summary>
internal sealed class GetPlatformSummaryHandler(SubscriptionViews views, ISchoolRepository schools)
    : IQueryHandler<GetPlatformSummaryQuery, PlatformSummaryDto>
{
    public const int UpcomingDays = 30;
    public const string NoSubscription = "None";

    public async Task<Result<PlatformSummaryDto>> Handle(GetPlatformSummaryQuery query, CancellationToken cancellationToken)
    {
        var names = await schools.NamesAsync(cancellationToken);
        var all = await views.LoadAsync(null, cancellationToken);
        string NameOf(SchoolId id) => names.GetValueOrDefault(id) ?? string.Empty;

        var mrr = 0m;
        var open = Money.Zero;
        var overdueBalance = Money.Zero;
        var overdue = new List<OverdueChargeDto>();
        var upcoming = new List<UpcomingEndDto>();
        var alerts = new List<LimitAlertDto>();
        foreach (var (school, view) in all)
        {
            var subscription = view.Subscription;
            mrr += MonthlyAmount(view);
            foreach (var charge in subscription.Charges.Where(c => c.IsOpen))
            {
                open = open.Add(charge.Balance);
                if (charge.DueOn < view.Today)
                {
                    overdueBalance = overdueBalance.Add(charge.Balance);
                    overdue.Add(new OverdueChargeDto(
                        school.Value,
                        NameOf(school),
                        charge.Id.Value,
                        charge.PeriodStart,
                        charge.DueOn,
                        view.Today.DayNumber - charge.DueOn.DayNumber,
                        MoneyDto.From(charge.Balance),
                        view.Access.Access));
                }
            }

            if (subscription.Status != SubscriptionStatus.Suspended
                && subscription.CoveredUntil is { } end
                && end >= view.Today
                && end <= view.Today.AddDays(UpcomingDays)
                && (subscription.Phase == SubscriptionPhase.Trialing || !subscription.AutoRenew || subscription.CancelledOn is not null))
            {
                upcoming.Add(new UpcomingEndDto(
                    school.Value,
                    NameOf(school),
                    subscription.Phase == SubscriptionPhase.Trialing ? UpcomingKind.TrialEnds : UpcomingKind.PeriodEnds,
                    end,
                    subscription.AutoRenew && subscription.CancelledOn is null,
                    view.Plan.Name));
            }

            alerts.AddRange(LimitUsageDto.For(view.Usage, subscription.EffectiveLimits(view.Plan))
                .Where(u => u.Level != UsageLevel.Ok && u.Limit is not null)
                .Select(u => new LimitAlertDto(school.Value, NameOf(school), u.Kind, u.Used, u.Limit!.Value, u.Level)));
        }

        var byStatus = Enum.GetValues<SubscriptionStatus>()
            .Select(status => new StatusCountDto(status.ToString(), all.Values.Count(v => v.Subscription.Status == status)))
            .Append(new StatusCountDto(NoSubscription, names.Count - all.Count))
            .ToList();
        var byPlan = all.Values
            .GroupBy(v => v.Plan.Id)
            .Select(g => new PlanCountDto(g.Key.Value, g.First().Plan.Name, g.Count()))
            .OrderByDescending(p => p.Schools)
            .ThenBy(p => p.PlanName, StringComparer.CurrentCulture)
            .ToList();

        return Result.Success(new PlatformSummaryDto(
            names.Count,
            MoneyDto.From(Money.Try(decimal.Round(mrr, 2))),
            MoneyDto.From(open),
            MoneyDto.From(overdueBalance),
            byStatus,
            byPlan,
            [.. overdue.OrderByDescending(o => o.DaysLate).ThenBy(o => o.SchoolName, StringComparer.CurrentCulture)],
            [.. upcoming.OrderBy(u => u.On).ThenBy(u => u.SchoolName, StringComparer.CurrentCulture)],
            [.. alerts.OrderByDescending(a => a.Level).ThenBy(a => a.SchoolName, StringComparer.CurrentCulture)]));
    }

    /// <summary>
    /// DEC-730: a paying subscription (not suspended, not in its trial, its period running) counts its latest charge
    /// that is not voided and above zero, a yearly one divided by twelve.
    /// </summary>
    private static decimal MonthlyAmount(SubscriptionView view)
    {
        var subscription = view.Subscription;
        if (subscription.SuspendedAt is not null
            || subscription.Phase != SubscriptionPhase.Active
            || subscription.PeriodEnd is not { } end
            || end < view.Today)
        {
            return 0m;
        }

        var charge = subscription.Charges
            .Where(c => !c.IsVoided && c.Amount > Money.Zero)
            .OrderByDescending(c => c.PeriodStart)
            .FirstOrDefault();
        if (charge is null)
        {
            return 0m;
        }

        var yearly = charge.PeriodEnd.DayNumber - charge.PeriodStart.DayNumber > 31;
        return yearly ? charge.Amount.Amount / 12m : charge.Amount.Amount;
    }
}
