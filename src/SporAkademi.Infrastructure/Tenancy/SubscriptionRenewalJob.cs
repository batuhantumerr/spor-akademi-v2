using Hangfire;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SporAkademi.Application.Abstractions.Messaging;
using SporAkademi.Application.Tenancy;

namespace SporAkademi.Infrastructure.Tenancy;

/// <summary>
/// S-03 (DEC-714, DEC-728): every night, opens the periods auto-renewing subscriptions are behind on, one charge per
/// period, each school judged by its own today. Platform work: each school runs in its own scope without a school, so
/// the subscription tables (platform writes only, DEC-731) are writable; school tables stay closed (DEC-525). Idempotent.
/// </summary>
internal sealed partial class SubscriptionRenewalJob(IServiceScopeFactory scopeFactory, ILogger<SubscriptionRenewalJob> logger)
{
    public const string JobId = "tenancy-subscription-renewal";

    /// <returns>The number of periods opened.</returns>
    [AutomaticRetry(Attempts = 0)]
    [JobDisplayName("Subscriptions: open due periods")]
    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<Domain.Tenancy.SchoolId> schools;
        await using (var scope = scopeFactory.CreateAsyncScope())
        {
            schools = await scope.ServiceProvider.GetRequiredService<ISubscriptionRepository>().ListSchoolsAsync(cancellationToken);
        }

        var opened = 0;
        var failed = 0;
        foreach (var school in schools)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await using var scope = scopeFactory.CreateAsyncScope();
            var result = await scope.ServiceProvider.GetRequiredService<ICommandHandler<RenewDueSubscriptionCommand, int>>()
                .Handle(new RenewDueSubscriptionCommand(school.Value), cancellationToken);
            if (result.IsSuccess)
            {
                opened += result.Value;
            }
            else
            {
                failed++;
                LogSchoolFailed(logger, school.Value, result.Error.Code);
            }
        }

        if (opened > 0)
        {
            LogOpened(logger, opened);
        }

        return failed == 0
            ? opened
            : throw new InvalidOperationException($"Subscription renewal failed for {failed} of {schools.Count} schools.");
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Opened {Count} subscription periods")]
    private static partial void LogOpened(ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Error, Message = "Subscription renewal failed for school {SchoolId} with {Code}")]
    private static partial void LogSchoolFailed(ILogger logger, Guid schoolId, string code);
}
