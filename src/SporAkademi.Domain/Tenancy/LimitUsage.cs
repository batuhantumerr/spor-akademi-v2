namespace SporAkademi.Domain.Tenancy;

/// <summary>What a plan limits (DEC-718).</summary>
public enum LimitKind
{
    Students,
    Coaches,
    Groups,
    Storage,
}

/// <summary>How close a school is to one limit (DEC-710: a warning from 80 %).</summary>
public enum UsageLevel
{
    Ok,
    Near,
    Reached,
}

public static class LimitUsage
{
    public const int NearPercent = 80;

    public static IReadOnlyList<LimitKind> Kinds { get; } = [LimitKind.Students, LimitKind.Coaches, LimitKind.Groups, LimitKind.Storage];

    /// <summary>The limit of <paramref name="kind"/>; null is unlimited. Storage is in megabytes.</summary>
    public static int? LimitOf(PlanLimits limits, LimitKind kind)
    {
        ArgumentNullException.ThrowIfNull(limits);
        return kind switch
        {
            LimitKind.Students => limits.Students,
            LimitKind.Coaches => limits.Coaches,
            LimitKind.Groups => limits.Groups,
            LimitKind.Storage => limits.StorageMb,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };
    }

    /// <summary>Unlimited is always <see cref="UsageLevel.Ok"/>; at or over the limit is reached; from 80 % near.</summary>
    public static UsageLevel Level(long used, long? limit) =>
        limit is not { } max ? UsageLevel.Ok
        : used >= max ? UsageLevel.Reached
        : used * 100 >= max * NearPercent ? UsageLevel.Near
        : UsageLevel.Ok;

    public const long BytesPerMb = 1024L * 1024L;

    /// <summary>Storage is judged in bytes against the limit in megabytes, so the level and the upload check agree.</summary>
    public static UsageLevel StorageLevel(long usedBytes, int? limitMb) => Level(usedBytes, limitMb * BytesPerMb);

    /// <summary>Whether <paramref name="adding"/> more fit under the limit (DEC-718); unlimited always fits.</summary>
    public static bool Fits(long used, long adding, int? limit) => limit is not { } max || used + adding <= max;
}
