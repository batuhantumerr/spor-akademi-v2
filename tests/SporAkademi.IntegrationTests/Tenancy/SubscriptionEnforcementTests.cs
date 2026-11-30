using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using SporAkademi.Api.Authentication;
using SporAkademi.Application.Tenancy.Contracts;
using SporAkademi.Domain.Tenancy;
using SporAkademi.IntegrationTests.Infrastructure;

namespace SporAkademi.IntegrationTests.Tenancy;

/// <summary>
/// S-05 (DEC-716 – DEC-719, DEC-723, DEC-725 – DEC-727): limits stop new records, an unpaid subscription turns read-only
/// after the grace days, a suspended one closes the school, and the plan decides the plan-controlled flags. The test
/// clock's today is 2027-01-14.
/// </summary>
[Trait("Story", "S-05")]
public sealed class SubscriptionEnforcementTests(DatabaseFixture database) : IntegrationTest(database)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private HttpClient _platform = null!;
    private SchoolId _school;

    private string Url => $"/api/v1/platform/schools/{_school.Value}/subscription";

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        _platform = Api.CreateClient();
        _school = await TestSchools.CreateAsync(Api, "okul-a");
        Reauthorize();
    }

    public override async ValueTask DisposeAsync()
    {
        _platform.Dispose();
        await base.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task A_full_student_limit_refuses_the_next_student_until_the_limit_rises()
    {
        await StartAsync(await CreatePlanAsync(students: 1, coaches: null), trialDays: 0);
        using var admin = Api.SchoolAdminClient(_school);

        (await AddStudentAsync(admin, "Ali")).StatusCode.ShouldBe(HttpStatusCode.Created);
        var refused = await AddStudentAsync(admin, "Veli");

        refused.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var problem = await refused.Content.ReadFromJsonAsync<JsonElement>(Ct);
        problem.GetProperty("code").GetString().ShouldBe("Subscription.LimitReached");
        problem.GetProperty("args").GetProperty("limit").GetString().ShouldBe("students");

        (await _platform.PutAsJsonAsync($"{Url}/settings", new
        {
            autoRenew = true,
            customLimits = new { students = 5, coaches = (int?)null, groups = (int?)null, storageMb = (int?)null },
        }, Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await AddStudentAsync(admin, "Veli")).StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task A_student_who_left_counts_again_when_reactivated()
    {
        await StartAsync(await CreatePlanAsync(students: 1, coaches: null), trialDays: 0);
        using var admin = Api.SchoolAdminClient(_school);
        var ali = (await (await AddStudentAsync(admin, "Ali")).Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetGuid();
        (await admin.PostAsJsonAsync($"/api/v1/students/{ali}/leave", new { date = "2027-01-14" }, Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await AddStudentAsync(admin, "Veli")).StatusCode.ShouldBe(HttpStatusCode.Created);

        var refused = await admin.PostAsync($"/api/v1/students/{ali}/reactivate", null, Ct);

        refused.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await CodeAsync(refused)).ShouldBe("Subscription.LimitReached");
    }

    [Fact]
    public async Task A_full_coach_limit_refuses_the_next_coach()
    {
        await StartAsync(await CreatePlanAsync(students: null, coaches: 1), trialDays: 0);
        using var admin = Api.SchoolAdminClient(_school);

        (await AddCoachAsync(admin, "a@example.com")).StatusCode.ShouldBe(HttpStatusCode.Created);
        var refused = await AddCoachAsync(admin, "b@example.com");

        refused.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await refused.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("args").GetProperty("limit").GetString().ShouldBe("coaches");
    }

    [Fact]
    public async Task A_school_without_a_subscription_has_no_limit_or_restriction()
    {
        using var admin = Api.SchoolAdminClient(_school);

        (await AddStudentAsync(admin, "Ali")).StatusCode.ShouldBe(HttpStatusCode.Created);
        var status = await admin.GetFromJsonAsync<JsonElement>("/api/v1/subscription/status", Ct);
        status.GetProperty("hasSubscription").GetBoolean().ShouldBeFalse();
        status.GetProperty("access").GetProperty("access").GetString().ShouldBe("Full");
        (await admin.GetAsync("/api/v1/subscription", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task An_unpaid_school_turns_read_only_after_the_grace_days_and_paying_reopens_it()
    {
        var charge = (await StartAsync(await CreatePlanAsync(students: null, coaches: null), trialDays: 0))
            .GetProperty("charges")[0].GetProperty("id").GetGuid();

        Api.Clock.Advance(TimeSpan.FromDays(3));
        using (var admin = Api.SchoolAdminClient(_school))
        {
            (await admin.PostAsJsonAsync("/api/v1/sports", new { name = "Yüzme" }, Ct)).StatusCode.ShouldBe(HttpStatusCode.Created);
            var warning = await admin.GetFromJsonAsync<JsonElement>("/api/v1/subscription/status", Ct);
            warning.GetProperty("access").GetProperty("access").GetString().ShouldBe("Warning");
            warning.GetProperty("access").GetProperty("readOnlyFrom").GetString().ShouldBe("2027-01-22");
        }

        Api.Clock.Advance(TimeSpan.FromDays(5));
        using (var admin = Api.SchoolAdminClient(_school))
        {
            var refused = await admin.PostAsJsonAsync("/api/v1/sports", new { name = "Tenis" }, Ct);
            refused.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            (await CodeAsync(refused)).ShouldBe("Subscription.ReadOnly");
            (await admin.GetAsync("/api/v1/sports", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
            (await admin.GetAsync("/api/v1/subscription", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        using (var coach = Api.CoachClient(_school))
        {
            var status = await coach.GetFromJsonAsync<JsonElement>("/api/v1/subscription/status", Ct);
            status.GetProperty("access").GetProperty("access").GetString().ShouldBe("ReadOnly");
            status.GetProperty("access").GetProperty("reason").GetString().ShouldBe("Overdue");
        }

        Reauthorize();
        (await _platform.PostAsJsonAsync(
            $"{Url}/charges/{charge}/payments",
            new { amount = new { amount = "1500", currency = "TRY" }, paidOn = "2027-01-22", method = "BankTransfer" },
            Ct)).StatusCode.ShouldBe(HttpStatusCode.Created);

        using (var admin = Api.SchoolAdminClient(_school))
        {
            (await admin.PostAsJsonAsync("/api/v1/sports", new { name = "Tenis" }, Ct)).StatusCode.ShouldBe(HttpStatusCode.Created);
        }
    }

    [Fact]
    public async Task A_suspended_school_cannot_sign_in_or_call_the_api_until_resumed()
    {
        await StartAsync(await CreatePlanAsync(students: null, coaches: null), trialDays: 14);
        (await _platform.PostAsJsonAsync($"{Url}/suspend", new { reason = "Sözleşme feshi" }, Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

        using (var admin = Api.SchoolAdminClient(_school))
        {
            var refused = await admin.GetAsync("/api/v1/sports", Ct);
            refused.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            (await CodeAsync(refused)).ShouldBe("Subscription.SchoolSuspended");
        }

        (await IsActiveAsync()).ShouldBeFalse();

        (await _platform.PostAsync($"{Url}/resume", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await IsActiveAsync()).ShouldBeTrue();
        using (var admin = Api.SchoolAdminClient(_school))
        {
            (await admin.GetAsync("/api/v1/sports", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        }
    }

    [Fact]
    public async Task The_plan_decides_plan_controlled_flags_below_the_schools_own_value()
    {
        await StartAsync(await CreatePlanAsync(students: null, coaches: null, features: []), trialDays: 14);
        using var admin = Api.SchoolAdminClient(_school);

        (await EnabledAsync(admin)).ShouldBeEmpty();
        (await admin.GetAsync("/api/v1/reports/revenue", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var platformView = await _platform.GetFromJsonAsync<JsonElement>($"/api/v1/platform/schools/{_school.Value}/features", Ct);
        platformView.EnumerateArray().ShouldAllBe(f => !f.GetProperty("enabled").GetBoolean() && !f.GetProperty("defaultEnabled").GetBoolean());

        (await _platform.PutAsJsonAsync($"/api/v1/platform/schools/{_school.Value}/features/reports", new { enabled = true }, Ct))
            .StatusCode.ShouldBe(HttpStatusCode.OK);

        (await EnabledAsync(admin)).ShouldBe(["reports"]);
    }

    [Fact]
    public async Task The_school_admin_reads_the_own_subscription_and_parents_do_not()
    {
        await StartAsync(await CreatePlanAsync(students: 1, coaches: null), trialDays: 0);
        using var admin = Api.SchoolAdminClient(_school);
        await AddStudentAsync(admin, "Ali");

        var subscription = await admin.GetFromJsonAsync<JsonElement>("/api/v1/subscription", Ct);
        subscription.GetProperty("schoolId").GetGuid().ShouldBe(_school.Value);
        subscription.GetProperty("charges").GetArrayLength().ShouldBe(1);
        var alert = (await admin.GetFromJsonAsync<JsonElement>("/api/v1/subscription/status", Ct)).GetProperty("limitAlerts").EnumerateArray().ShouldHaveSingleItem();
        alert.GetProperty("kind").GetString().ShouldBe("Students");
        alert.GetProperty("level").GetString().ShouldBe("Reached");

        using var parent = Api.CreateClient();
        parent.Authorize(TestTokens.Create(Guid.CreateVersion7(), "Parent", _school.Value, Api.Clock.GetUtcNow()));
        (await parent.GetAsync("/api/v1/subscription", Ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await parent.GetAsync("/api/v1/subscription/status", Ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        using var coach = Api.CoachClient(_school);
        (await coach.GetAsync("/api/v1/subscription", Ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public void Read_only_mode_exempts_only_parent_payments_erasure_and_the_hub()
    {
        var exempt = Api.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(e => e.Metadata.GetMetadata<AllowedWhenReadOnly>() is not null)
            .Select(e => e.RoutePattern.RawText!)
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToList();

        exempt.ShouldBe(
            [
                "/api/v1/parent/online-payments",
                "/api/v1/students/{id:guid}/erasure",
                "/hubs/notifications",
                "/hubs/notifications/negotiate",
            ],
            ignoreOrder: true);
    }

    private void Reauthorize() =>
        _platform.Authorize(TestTokens.Create(Guid.CreateVersion7(), "PlatformAdmin", null, Api.Clock.GetUtcNow()));

    private Task<bool> IsActiveAsync() =>
        InScopeAsync(sp => sp.GetRequiredService<ITenancyModule>().IsSchoolActiveAsync(_school, Ct));

    private async Task<Guid> CreatePlanAsync(int? students, int? coaches, string[]? features = null)
    {
        var plan = JsonSerializer.SerializeToNode(PlanTests.NewPlan("sinirli"))!.AsObject();
        plan["limits"] = JsonSerializer.SerializeToNode(new { students, coaches, groups = (int?)null, storageMb = (int?)null });
        plan["features"] = JsonSerializer.SerializeToNode(features ?? ["reports", "parent-online-payments"]);
        var response = await _platform.PostAsync(
            "/api/v1/platform/plans",
            new StringContent(plan.ToJsonString(), System.Text.Encoding.UTF8, "application/json"),
            Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetGuid();
    }

    private async Task<JsonElement> StartAsync(Guid plan, int trialDays)
    {
        var response = await _platform.PostAsJsonAsync(Url, new { planId = plan, trialDays }, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
    }

    private static Task<HttpResponseMessage> AddStudentAsync(HttpClient admin, string firstName) =>
        admin.PostAsJsonAsync("/api/v1/students", SubscriptionTests.Student(firstName), Ct);

    private static Task<HttpResponseMessage> AddCoachAsync(HttpClient admin, string email) =>
        admin.PostAsJsonAsync("/api/v1/coaches", new { firstName = "Can", lastName = "Demir", email, phone = "0532 123 45 67" }, Ct);

    private static async Task<List<string>> EnabledAsync(HttpClient client) =>
        [.. (await client.GetFromJsonAsync<JsonElement>("/api/v1/features", Ct)).GetProperty("enabled").EnumerateArray().Select(e => e.GetString()!)];

    private static async Task<string?> CodeAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("code").GetString();
}
