using SporAkademi.Api.Errors;
using SporAkademi.Application.Abstractions;
using SporAkademi.Application.Abstractions.Authentication;
using SporAkademi.Application.Abstractions.Messaging;
using SporAkademi.Application.Tenancy;
using SporAkademi.Domain.SharedKernel;

namespace SporAkademi.Api.Endpoints.Tenancy;

internal sealed record CreatePlanRequest(
    string Code,
    string Name,
    string? Description,
    Domain.Tenancy.BillingPeriod BillingPeriod,
    MoneyDto BasePrice,
    IReadOnlyList<PlanTierDto> Tiers,
    PlanLimitsDto Limits,
    IReadOnlyList<string> Features,
    int? TrialDays,
    bool? IsDefault)
{
    public PlanInput ToInput() => new(Name, Description, BillingPeriod, BasePrice, Tiers, Limits, Features, TrialDays, IsDefault);
}

/// <summary>SaaS plans (S-02, DEC-712). Platform Admin only.</summary>
internal static class PlanEndpoints
{
    public static IEndpointRouteBuilder MapPlanEndpoints(this IEndpointRouteBuilder app)
    {
        var plans = app.MapGroup("/api/v1/platform/plans").WithTags("Plans").RequireRole(Role.PlatformAdmin);
        plans.MapGet("/", ListPlans).Produces<IReadOnlyList<PlanDto>>().ProducesProblems();
        plans.MapGet("/{id:guid}", GetPlan).Produces<PlanDto>().ProducesProblems(404);
        plans.MapPost("/", CreatePlan).Produces<PlanDto>(StatusCodes.Status201Created).ProducesProblems(400, 409);
        plans.MapPut("/{id:guid}", UpdatePlan).Produces<PlanDto>().ProducesProblems(400, 404, 422);
        plans.MapPost("/{id:guid}/archive", ArchivePlan).Produces<PlanDto>().ProducesProblems(404);
        plans.MapPost("/{id:guid}/restore", RestorePlan).Produces<PlanDto>().ProducesProblems(404);
        return app;
    }

    private static async Task<IResult> ListPlans(IQueryHandler<ListPlansQuery, IReadOnlyList<PlanDto>> handler, CancellationToken cancellationToken) =>
        (await handler.Handle(new ListPlansQuery(), cancellationToken)).OkOrProblem();

    private static async Task<IResult> GetPlan(Guid id, IQueryHandler<GetPlanQuery, PlanDto> handler, CancellationToken cancellationToken) =>
        (await handler.Handle(new GetPlanQuery(id), cancellationToken)).OkOrProblem();

    private static async Task<IResult> CreatePlan(
        CreatePlanRequest request,
        ICommandHandler<CreatePlanCommand, Guid> handler,
        IQueryHandler<GetPlanQuery, PlanDto> reader,
        CancellationToken cancellationToken)
    {
        var created = await handler.Handle(new CreatePlanCommand(request.Code, request.ToInput()), cancellationToken);
        if (created.IsFailure)
        {
            return ProblemResults.Problem(created.Error);
        }

        var plan = await reader.Handle(new GetPlanQuery(created.Value), cancellationToken);
        return plan.IsSuccess
            ? TypedResults.Created($"/api/v1/platform/plans/{created.Value}", plan.Value)
            : ProblemResults.Problem(plan.Error);
    }

    private static async Task<IResult> UpdatePlan(
        Guid id,
        PlanInput request,
        ICommandHandler<UpdatePlanCommand, Unit> handler,
        IQueryHandler<GetPlanQuery, PlanDto> reader,
        CancellationToken cancellationToken) =>
        await ThenRead(await handler.Handle(new UpdatePlanCommand(id, request), cancellationToken), id, reader, cancellationToken);

    private static async Task<IResult> ArchivePlan(
        Guid id,
        ICommandHandler<ArchivePlanCommand, Unit> handler,
        IQueryHandler<GetPlanQuery, PlanDto> reader,
        CancellationToken cancellationToken) =>
        await ThenRead(await handler.Handle(new ArchivePlanCommand(id), cancellationToken), id, reader, cancellationToken);

    private static async Task<IResult> RestorePlan(
        Guid id,
        ICommandHandler<RestorePlanCommand, Unit> handler,
        IQueryHandler<GetPlanQuery, PlanDto> reader,
        CancellationToken cancellationToken) =>
        await ThenRead(await handler.Handle(new RestorePlanCommand(id), cancellationToken), id, reader, cancellationToken);

    private static async Task<IResult> ThenRead(
        Result<Unit> done,
        Guid id,
        IQueryHandler<GetPlanQuery, PlanDto> reader,
        CancellationToken cancellationToken) =>
        done.IsFailure ? ProblemResults.Problem(done.Error) : (await reader.Handle(new GetPlanQuery(id), cancellationToken)).OkOrProblem();
}
