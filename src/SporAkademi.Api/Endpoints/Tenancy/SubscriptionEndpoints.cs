using SporAkademi.Api.Errors;
using SporAkademi.Application.Abstractions;
using SporAkademi.Application.Abstractions.Authentication;
using SporAkademi.Application.Abstractions.Messaging;
using SporAkademi.Application.Tenancy;
using SporAkademi.Domain.SharedKernel;
using SporAkademi.Domain.Tenancy;

namespace SporAkademi.Api.Endpoints.Tenancy;

/// <summary>An empty <c>TrialDays</c> uses the plan's trial; zero starts the first paid period at once.</summary>
internal sealed record StartSubscriptionRequest(Guid PlanId, int? TrialDays, bool? AutoRenew);

internal sealed record ChangeSubscriptionPlanRequest(Guid PlanId);

internal sealed record UpdateSubscriptionSettingsRequest(bool AutoRenew, MoneyDto? CustomPrice, PlanLimitsDto? CustomLimits);

internal sealed record SetTrialEndRequest(DateOnly EndsOn);

internal sealed record SuspendSubscriptionRequest(string? Reason);

internal sealed record RecordSubscriptionPaymentRequest(
    MoneyDto Amount,
    DateOnly PaidOn,
    SubscriptionPaymentMethod Method,
    string? Reference,
    string? Note);

internal sealed record VoidRequest(string Reason);

/// <summary>A school's SaaS subscription, its charges and manual payments (S-03, DEC-714 – DEC-731). Platform Admin only.</summary>
internal static class SubscriptionEndpoints
{
    public static IEndpointRouteBuilder MapSubscriptionEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGroup("/api/v1/platform/summary").WithTags("Subscriptions").RequireRole(Role.PlatformAdmin)
            .MapGet("/", async (IQueryHandler<GetPlatformSummaryQuery, PlatformSummaryDto> handler, CancellationToken ct) =>
                (await handler.Handle(new GetPlatformSummaryQuery(), ct)).OkOrProblem())
            .Produces<PlatformSummaryDto>().ProducesProblems();

        // DEC-723: the school's own view, read-only.
        app.MapGroup("/api/v1/subscription").WithTags("Subscription").RequireRole(Role.SchoolAdmin)
            .MapGet("/", async (IQueryHandler<GetMySubscriptionQuery, SubscriptionDto> handler, CancellationToken ct) =>
                (await handler.Handle(new GetMySubscriptionQuery(), ct)).OkOrProblem())
            .Produces<SubscriptionDto>().ProducesProblems(404);
        app.MapGroup("/api/v1/subscription/status").WithTags("Subscription").RequireRole(Role.SchoolAdmin, Role.Coach)
            .MapGet("/", async (IQueryHandler<GetSubscriptionStatusQuery, SubscriptionStatusDto> handler, CancellationToken ct) =>
                (await handler.Handle(new GetSubscriptionStatusQuery(), ct)).OkOrProblem())
            .Produces<SubscriptionStatusDto>().ProducesProblems();

        var group = app.MapGroup("/api/v1/platform/schools/{id:guid}/subscription").WithTags("Subscriptions").RequireRole(Role.PlatformAdmin);
        group.MapGet("/", Get).Produces<SubscriptionDto>().ProducesProblems(404);
        group.MapPost("/", Start).Produces<SubscriptionDto>(StatusCodes.Status201Created).ProducesProblems(400, 404, 409, 422);
        group.MapPut("/plan", (Guid id, ChangeSubscriptionPlanRequest request, ICommandHandler<ChangeSubscriptionPlanCommand, Unit> handler,
                IQueryHandler<GetSchoolSubscriptionQuery, SubscriptionDto> reader, CancellationToken ct) =>
                Then(handler.Handle(new ChangeSubscriptionPlanCommand(id, request.PlanId), ct), id, reader, ct))
            .Produces<SubscriptionDto>().ProducesProblems(400, 404, 409, 422);
        group.MapPut("/settings", (Guid id, UpdateSubscriptionSettingsRequest request, ICommandHandler<UpdateSubscriptionSettingsCommand, Unit> handler,
                IQueryHandler<GetSchoolSubscriptionQuery, SubscriptionDto> reader, CancellationToken ct) =>
                Then(handler.Handle(new UpdateSubscriptionSettingsCommand(id, request.AutoRenew, request.CustomPrice, request.CustomLimits), ct), id, reader, ct))
            .Produces<SubscriptionDto>().ProducesProblems(400, 404, 409);
        group.MapPut("/trial", (Guid id, SetTrialEndRequest request, ICommandHandler<SetTrialEndCommand, Unit> handler,
                IQueryHandler<GetSchoolSubscriptionQuery, SubscriptionDto> reader, CancellationToken ct) =>
                Then(handler.Handle(new SetTrialEndCommand(id, request.EndsOn), ct), id, reader, ct))
            .Produces<SubscriptionDto>().ProducesProblems(400, 404, 409, 422);
        group.MapPost("/renew", (Guid id, ICommandHandler<RenewSubscriptionCommand, Unit> handler,
                IQueryHandler<GetSchoolSubscriptionQuery, SubscriptionDto> reader, CancellationToken ct) =>
                Then(handler.Handle(new RenewSubscriptionCommand(id), ct), id, reader, ct))
            .Produces<SubscriptionDto>().ProducesProblems(404, 409, 422);
        group.MapPost("/cancel", (Guid id, ICommandHandler<CancelSubscriptionCommand, Unit> handler,
                IQueryHandler<GetSchoolSubscriptionQuery, SubscriptionDto> reader, CancellationToken ct) =>
                Then(handler.Handle(new CancelSubscriptionCommand(id), ct), id, reader, ct))
            .Produces<SubscriptionDto>().ProducesProblems(404, 409, 422);
        group.MapPost("/reactivate", (Guid id, ICommandHandler<ReactivateSubscriptionCommand, Unit> handler,
                IQueryHandler<GetSchoolSubscriptionQuery, SubscriptionDto> reader, CancellationToken ct) =>
                Then(handler.Handle(new ReactivateSubscriptionCommand(id), ct), id, reader, ct))
            .Produces<SubscriptionDto>().ProducesProblems(404, 409, 422);
        group.MapPost("/suspend", (Guid id, SuspendSubscriptionRequest request, ICommandHandler<SuspendSubscriptionCommand, Unit> handler,
                IQueryHandler<GetSchoolSubscriptionQuery, SubscriptionDto> reader, CancellationToken ct) =>
                Then(handler.Handle(new SuspendSubscriptionCommand(id, request.Reason), ct), id, reader, ct))
            .Produces<SubscriptionDto>().ProducesProblems(400, 404, 409, 422);
        group.MapPost("/resume", (Guid id, ICommandHandler<ResumeSubscriptionCommand, Unit> handler,
                IQueryHandler<GetSchoolSubscriptionQuery, SubscriptionDto> reader, CancellationToken ct) =>
                Then(handler.Handle(new ResumeSubscriptionCommand(id), ct), id, reader, ct))
            .Produces<SubscriptionDto>().ProducesProblems(404, 409, 422);
        group.MapPost("/charges/{chargeId:guid}/payments", RecordPayment)
            .Produces<SubscriptionDto>(StatusCodes.Status201Created).ProducesProblems(400, 404, 409, 422);
        group.MapPost("/charges/{chargeId:guid}/void", (Guid id, Guid chargeId, VoidRequest request,
                ICommandHandler<VoidSubscriptionChargeCommand, Unit> handler, IQueryHandler<GetSchoolSubscriptionQuery, SubscriptionDto> reader,
                CancellationToken ct) =>
                Then(handler.Handle(new VoidSubscriptionChargeCommand(id, chargeId, request.Reason), ct), id, reader, ct))
            .Produces<SubscriptionDto>().ProducesProblems(400, 404, 409, 422);
        group.MapPost("/payments/{paymentId:guid}/void", (Guid id, Guid paymentId, VoidRequest request,
                ICommandHandler<VoidSubscriptionPaymentCommand, Unit> handler, IQueryHandler<GetSchoolSubscriptionQuery, SubscriptionDto> reader,
                CancellationToken ct) =>
                Then(handler.Handle(new VoidSubscriptionPaymentCommand(id, paymentId, request.Reason), ct), id, reader, ct))
            .Produces<SubscriptionDto>().ProducesProblems(400, 404, 409, 422);
        return app;
    }

    private static async Task<IResult> Get(Guid id, IQueryHandler<GetSchoolSubscriptionQuery, SubscriptionDto> reader, CancellationToken cancellationToken) =>
        (await reader.Handle(new GetSchoolSubscriptionQuery(id), cancellationToken)).OkOrProblem();

    private static async Task<IResult> Start(
        Guid id,
        StartSubscriptionRequest request,
        ICommandHandler<StartSubscriptionCommand, Unit> handler,
        IQueryHandler<GetSchoolSubscriptionQuery, SubscriptionDto> reader,
        CancellationToken cancellationToken)
    {
        var started = await handler.Handle(new StartSubscriptionCommand(id, request.PlanId, request.TrialDays, request.AutoRenew ?? true), cancellationToken);
        if (started.IsFailure)
        {
            return ProblemResults.Problem(started.Error);
        }

        var subscription = await reader.Handle(new GetSchoolSubscriptionQuery(id), cancellationToken);
        return subscription.IsSuccess
            ? TypedResults.Created($"/api/v1/platform/schools/{id}/subscription", subscription.Value)
            : ProblemResults.Problem(subscription.Error);
    }

    private static async Task<IResult> RecordPayment(
        Guid id,
        Guid chargeId,
        RecordSubscriptionPaymentRequest request,
        ICommandHandler<RecordSubscriptionPaymentCommand, Guid> handler,
        IQueryHandler<GetSchoolSubscriptionQuery, SubscriptionDto> reader,
        CancellationToken cancellationToken)
    {
        var recorded = await handler.Handle(
            new RecordSubscriptionPaymentCommand(id, chargeId, request.Amount, request.PaidOn, request.Method, request.Reference, request.Note),
            cancellationToken);
        if (recorded.IsFailure)
        {
            return ProblemResults.Problem(recorded.Error);
        }

        var subscription = await reader.Handle(new GetSchoolSubscriptionQuery(id), cancellationToken);
        return subscription.IsSuccess
            ? TypedResults.Created($"/api/v1/platform/schools/{id}/subscription", subscription.Value)
            : ProblemResults.Problem(subscription.Error);
    }

    private static async Task<IResult> Then(
        Task<Result<Unit>> command,
        Guid id,
        IQueryHandler<GetSchoolSubscriptionQuery, SubscriptionDto> reader,
        CancellationToken cancellationToken)
    {
        var done = await command;
        return done.IsFailure
            ? ProblemResults.Problem(done.Error)
            : (await reader.Handle(new GetSchoolSubscriptionQuery(id), cancellationToken)).OkOrProblem();
    }
}
