using Microsoft.AspNetCore.Authorization;
using SporAkademi.Api.Errors;
using SporAkademi.Application.Abstractions.Authentication;
using SporAkademi.Application.Tenancy.Contracts;
using SporAkademi.Domain.Tenancy;

namespace SporAkademi.Api.Authentication;

/// <summary>Endpoint metadata: a write a school user may still make while the subscription allows reading only (DEC-726).</summary>
internal sealed class AllowedWhenReadOnly
{
    public static readonly AllowedWhenReadOnly Instance = new();
}

internal static class SubscriptionAccessExtensions
{
    /// <summary>Exempts the endpoint from read-only mode (DEC-726): parents' online payments, data subject requests, the hub.</summary>
    public static TBuilder AllowWhenReadOnly<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder =>
        builder.WithMetadata(AllowedWhenReadOnly.Instance);
}

/// <summary>
/// S-05 (DEC-716, DEC-717, DEC-725, DEC-726): a school user's request under a restricted subscription. Suspended: every
/// authenticated request except the account's own sign-in endpoints answers <c>403 Subscription.SchoolSuspended</c>.
/// Read-only: every write except those marked <see cref="AllowedWhenReadOnly"/> and the account's own endpoints answers
/// <c>403 Subscription.ReadOnly</c>. Deny by default, so new endpoints are covered without opting in. The Platform
/// Admin and anonymous calls (login, refresh, provider callbacks) are never affected.
/// </summary>
internal sealed class SubscriptionAccessMiddleware(RequestDelegate next)
{
    /// <summary>Sign-in, refresh, logout, passwords and MFA: the account's own, never closed by the school's subscription.</summary>
    private static readonly string[] AccountPaths = ["/api/v1/auth/", "/api/v1/me/mfa"];

    public async Task InvokeAsync(HttpContext context, ICurrentUser currentUser, ISubscriptionGate subscriptions)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(currentUser);
        ArgumentNullException.ThrowIfNull(subscriptions);

        var endpoint = context.GetEndpoint();
        if (endpoint is null
            || currentUser.TenantId is not { } tenant
            || context.User.Identity?.IsAuthenticated != true
            || endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null
            || IsAccountPath(context.Request.Path))
        {
            await next(context);
            return;
        }

        var access = await subscriptions.AccessAsync(SchoolId.From(tenant), context.RequestAborted);
        if (access.Access == SubscriptionAccess.Suspended)
        {
            await ProblemResults.Problem(SubscriptionGateErrors.SchoolSuspended).ExecuteAsync(context);
            return;
        }

        if (access.Access == SubscriptionAccess.ReadOnly
            && !IsRead(context.Request.Method)
            && endpoint.Metadata.GetMetadata<AllowedWhenReadOnly>() is null
            && endpoint.Metadata.GetMetadata<AllowedDuringPasswordChange>() is null)
        {
            await ProblemResults.Problem(SubscriptionGateErrors.ReadOnly).ExecuteAsync(context);
            return;
        }

        await next(context);
    }

    private static bool IsRead(string method) => HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method);

    private static bool IsAccountPath(PathString path) =>
        AccountPaths.Any(prefix => path.StartsWithSegments(prefix.TrimEnd('/'), StringComparison.OrdinalIgnoreCase));
}
