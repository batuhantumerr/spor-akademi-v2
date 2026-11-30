using SporAkademi.Application.Abstractions.Caching;
using SporAkademi.Application.Tenancy.Contracts;
using SporAkademi.Domain.SharedKernel;
using SporAkademi.Domain.Tenancy;

namespace SporAkademi.Application.Tenancy;

/// <summary>
/// The cached part of a subscription (DEC-725): enough to judge the access on any day and to find the limits. A plain
/// DTO, since the cache serializes it. <see cref="CustomLimits"/> holds students, coaches, groups and storage in that
/// order when the school has its own limits.
/// </summary>
public sealed record SubscriptionSnapshot(
    Guid PlanId,
    bool Suspended,
    bool Trialing,
    DateOnly? CoveredUntil,
    DateOnly? EarliestOpenDue,
    int?[]? CustomLimits);

/// <summary>The cache entry: <see cref="Value"/> is null for a school without a subscription.</summary>
public sealed record SubscriptionSnapshotEntry(SubscriptionSnapshot? Value);

/// <inheritdoc cref="ISubscriptionGate"/>
internal sealed class SubscriptionGate(
    ITenantCache cache,
    ISubscriptionRepository subscriptions,
    IPlanRepository plans,
    ISchoolUsageReader usage,
    ITenancyModule tenancy,
    ISubscriptionSettings settings) : ISubscriptionGate
{
    private const long BytesPerMb = 1024L * 1024L;

    public async Task<SubscriptionAccessState> AccessAsync(SchoolId school, CancellationToken cancellationToken)
    {
        if (await SnapshotAsync(school, cancellationToken) is not { } snapshot)
        {
            return SubscriptionAccessState.Unrestricted;
        }

        var today = await tenancy.TodayAsync(school, cancellationToken);
        return Subscription.AccessFor(
            snapshot.Suspended, snapshot.Trialing, snapshot.CoveredUntil, snapshot.EarliestOpenDue, today, settings.GraceDays);
    }

    public async Task<Result> EnsureCanAddAsync(SchoolId school, LimitKind kind, long adding, CancellationToken cancellationToken)
    {
        if (await SnapshotAsync(school, cancellationToken) is not { } snapshot)
        {
            return Result.Success();
        }

        var limits = await LimitsOfAsync(snapshot, cancellationToken);
        if (LimitUsage.LimitOf(limits, kind) is not { } limit)
        {
            return Result.Success();
        }

        var counts = await usage.ForSchoolAsync(school, cancellationToken);
        var fits = kind switch
        {
            LimitKind.Students => LimitUsage.Fits(counts.ActiveStudents, adding, limit),
            LimitKind.Coaches => LimitUsage.Fits(counts.ActiveCoaches, adding, limit),
            LimitKind.Groups => LimitUsage.Fits(counts.ActiveGroups, adding, limit),
            _ => counts.StorageBytes + adding <= limit * BytesPerMb,
        };
        return fits ? Result.Success() : Result.Failure(SubscriptionGateErrors.LimitReachedFor(kind));
    }

    public async Task<PlanLimits?> LimitsAsync(SchoolId school, CancellationToken cancellationToken) =>
        await SnapshotAsync(school, cancellationToken) is { } snapshot ? await LimitsOfAsync(snapshot, cancellationToken) : null;

    public async Task<Plan?> PlanAsync(SchoolId school, CancellationToken cancellationToken) =>
        await SnapshotAsync(school, cancellationToken) is { } snapshot
            ? await plans.FindAsync(PlanId.From(snapshot.PlanId), cancellationToken)
            : null;

    private async Task<PlanLimits> LimitsOfAsync(SubscriptionSnapshot snapshot, CancellationToken cancellationToken) =>
        snapshot.CustomLimits is { Length: 4 } own
            ? PlanLimits.Create(own[0], own[1], own[2], own[3]).Value
            : (await plans.FindAsync(PlanId.From(snapshot.PlanId), cancellationToken))?.Limits ?? PlanLimits.Unlimited;

    private async Task<SubscriptionSnapshot?> SnapshotAsync(SchoolId school, CancellationToken cancellationToken)
    {
        var entry = await cache.GetOrCreateAsync(
            TenantCacheKey.For(school, CacheArea.Subscription, "snapshot"),
            async ct => new SubscriptionSnapshotEntry(
                (await subscriptions.ListAsync([school], ct)) is [var s, ..] ? Snapshot(s) : null),
            cancellationToken);
        return entry.Value;
    }

    private static SubscriptionSnapshot Snapshot(Subscription subscription) => new(
        subscription.PlanId.Value,
        subscription.SuspendedAt is not null,
        subscription.Phase == SubscriptionPhase.Trialing,
        subscription.CoveredUntil,
        subscription.EarliestOpenDue,
        subscription.CustomLimits is { } own ? [own.Students, own.Coaches, own.Groups, own.StorageMb] : null);
}
