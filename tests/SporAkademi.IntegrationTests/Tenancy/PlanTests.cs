using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SporAkademi.Application.Abstractions.Auditing;
using SporAkademi.Domain.Tenancy;
using SporAkademi.Infrastructure.Audit;
using SporAkademi.IntegrationTests.Infrastructure;

namespace SporAkademi.IntegrationTests.Tenancy;

/// <summary>S-02 (DEC-712, DEC-713, DEC-721): the SaaS plan catalog the Platform Admin manages.</summary>
[Trait("Story", "S-02")]
public sealed class PlanTests(DatabaseFixture database) : IntegrationTest(database)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private HttpClient _platform = null!;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        _platform = Api.CreateClient();
        _platform.Authorize(TestTokens.Create(Guid.CreateVersion7(), "PlatformAdmin", null, Api.Clock.GetUtcNow()));
    }

    public override async ValueTask DisposeAsync()
    {
        _platform.Dispose();
        await base.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    internal static object NewPlan(string code = "standart", bool isDefault = false, object? tiers = null) => new
    {
        code,
        name = "Standart",
        description = "Orta boy okullar",
        billingPeriod = "Monthly",
        basePrice = new { amount = "500.00", currency = "TRY" },
        tiers = tiers ?? new object[]
        {
            new { upToStudents = 50, price = new { amount = "1000", currency = "TRY" } },
            new { upToStudents = (int?)null, price = new { amount = "2000.50", currency = "TRY" } },
        },
        limits = new { students = 200, coaches = 10, groups = (int?)null, storageMb = 1024 },
        features = new[] { "reports" },
        trialDays = 14,
        isDefault,
    };

    [Fact]
    public async Task Platform_admin_creates_a_plan_with_tiers_limits_and_features()
    {
        var response = await _platform.PostAsJsonAsync("/api/v1/platform/plans", NewPlan(), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var plan = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        var id = plan.GetProperty("id").GetGuid();
        response.Headers.Location!.ToString().ShouldBe($"/api/v1/platform/plans/{id}");
        plan.GetProperty("code").GetString().ShouldBe("standart");
        plan.GetProperty("billingPeriod").GetString().ShouldBe("Monthly");
        plan.GetProperty("basePrice").GetProperty("amount").GetString().ShouldBe("500.00");
        var tiers = plan.GetProperty("tiers").EnumerateArray().ToList();
        tiers.Count.ShouldBe(2);
        tiers[0].GetProperty("upToStudents").GetInt32().ShouldBe(50);
        tiers[1].GetProperty("upToStudents").ValueKind.ShouldBe(JsonValueKind.Null);
        tiers[1].GetProperty("price").GetProperty("amount").GetString().ShouldBe("2000.50");
        plan.GetProperty("limits").GetProperty("students").GetInt32().ShouldBe(200);
        plan.GetProperty("limits").GetProperty("groups").ValueKind.ShouldBe(JsonValueKind.Null);
        plan.GetProperty("features").EnumerateArray().Select(f => f.GetString()).ShouldBe(["reports"]);
        plan.GetProperty("status").GetString().ShouldBe("Active");

        var read = await GetAsync(id);
        read.GetProperty("name").GetString().ShouldBe("Standart");
        var list = await _platform.GetFromJsonAsync<JsonElement>("/api/v1/platform/plans", Ct);
        list.GetArrayLength().ShouldBe(1);
    }

    [Fact]
    public async Task Codes_are_unique()
    {
        await CreateAsync(NewPlan());

        var again = await _platform.PostAsJsonAsync("/api/v1/platform/plans", NewPlan(), Ct);

        again.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await CodeAsync(again)).ShouldBe("Plan.CodeTaken");
    }

    [Fact]
    public async Task Invalid_tiers_are_a_field_error()
    {
        var response = await _platform.PostAsJsonAsync(
            "/api/v1/platform/plans",
            NewPlan(tiers: new object[] { new { upToStudents = 50, price = new { amount = "10", currency = "TRY" } } }),
            Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("errors");
        errors.EnumerateObject().SelectMany(e => e.Value.EnumerateArray().Select(v => v.GetString())).ShouldContain("Plan.InvalidTiers");
    }

    [Fact]
    public async Task Only_one_plan_is_the_default()
    {
        var first = await CreateAsync(NewPlan("baslangic", isDefault: true));
        var second = await CreateAsync(NewPlan("standart", isDefault: true));

        (await GetAsync(first)).GetProperty("isDefault").GetBoolean().ShouldBeFalse();
        (await GetAsync(second)).GetProperty("isDefault").GetBoolean().ShouldBeTrue();
    }

    [Fact]
    public async Task Updating_keeps_the_code_and_archiving_drops_the_default()
    {
        var id = await CreateAsync(NewPlan(isDefault: true));
        var update = NewPlan(code: "ignored", isDefault: true);

        var updated = await _platform.PutAsJsonAsync($"/api/v1/platform/plans/{id}", update, Ct);
        updated.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await updated.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("code").GetString().ShouldBe("standart");

        var archived = await _platform.PostAsync($"/api/v1/platform/plans/{id}/archive", null, Ct);
        var body = await archived.Content.ReadFromJsonAsync<JsonElement>(Ct);
        body.GetProperty("status").GetString().ShouldBe("Archived");
        body.GetProperty("isDefault").GetBoolean().ShouldBeFalse();

        // An archived plan cannot be made the default until it is restored.
        var refused = await _platform.PutAsJsonAsync($"/api/v1/platform/plans/{id}", update, Ct);
        refused.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await CodeAsync(refused)).ShouldBe("Plan.Archived");
        (await _platform.PostAsync($"/api/v1/platform/plans/{id}/restore", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await GetAsync(id)).GetProperty("status").GetString().ShouldBe("Active");
    }

    [Fact]
    public async Task Changes_are_in_the_audit_log_without_a_school()
    {
        var id = await CreateAsync(NewPlan());
        await _platform.PostAsync($"/api/v1/platform/plans/{id}/archive", null, Ct);

        var entries = await AcrossSchoolsAsync(db => db.Set<AuditEntry>().IgnoreQueryFilters().AsNoTracking()
            .Where(e => e.EntityType == AuditEntityType.Plan)
            .ToListAsync(Ct));

        // The test clock stands still, so both entries carry the same time: compare without order.
        entries.Select(e => e.Action).ShouldBe([AuditAction.Create, AuditAction.Update], ignoreOrder: true);
        entries.ShouldAllBe(e => e.TenantId == null && e.EntityId == id && e.UserRole == "PlatformAdmin");
        entries.Single(e => e.Action == AuditAction.Update).Fields.ShouldBe([nameof(Plan.Status)]);
    }

    [Fact]
    public async Task An_update_without_the_default_mark_keeps_it_and_names_the_changed_fields()
    {
        var id = await CreateAsync(NewPlan(isDefault: true));
        var body = new
        {
            name = "Standart Plus",
            billingPeriod = "Yearly",
            basePrice = new { amount = "500", currency = "TRY" },
            tiers = new object[] { new { upToStudents = (int?)null, price = new { amount = "100", currency = "TRY" } } },
            limits = new { students = 200, coaches = 10, groups = (int?)null, storageMb = 1024 },
            features = new[] { "reports" },
        };

        var updated = await _platform.PutAsJsonAsync($"/api/v1/platform/plans/{id}", body, Ct);

        updated.StatusCode.ShouldBe(HttpStatusCode.OK);
        var plan = await updated.Content.ReadFromJsonAsync<JsonElement>(Ct);
        plan.GetProperty("isDefault").GetBoolean().ShouldBeTrue();
        plan.GetProperty("trialDays").GetInt32().ShouldBe(Plan.DefaultTrialDays);
        var entry = await AcrossSchoolsAsync(db => db.Set<AuditEntry>().IgnoreQueryFilters().AsNoTracking()
            .SingleAsync(e => e.EntityType == AuditEntityType.Plan && e.Action == AuditAction.Update, Ct));
        entry.Fields.ShouldBe(
            [nameof(Plan.BillingPeriod), nameof(Plan.Description), nameof(Plan.Name), nameof(Plan.Tiers)],
            ignoreOrder: true);
    }

    [Fact]
    public async Task An_update_with_the_default_mark_off_removes_it()
    {
        var id = await CreateAsync(NewPlan(isDefault: true));

        var updated = await _platform.PutAsJsonAsync($"/api/v1/platform/plans/{id}", NewPlan(isDefault: false), Ct);

        (await updated.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("isDefault").GetBoolean().ShouldBeFalse();
    }

    public static TheoryData<string, string> InvalidBodies() => new()
    {
        { """{"limits":{"students":0}}""", "Plan.InvalidLimits" },
        { """{"features":["no-such"]}""", "Plan.UnknownFeature" },
        { """{"features":["reports","reports"]}""", "Plan.UnknownFeature" },
        { """{"features":[null]}""", "Plan.UnknownFeature" },
        { """{"basePrice":null}""", "Field.Required" },
        { """{"limits":null}""", "Field.Required" },
        { """{"tiers":[{"upToStudents":null,"price":null}]}""", "Money.Invalid" },
        { """{"basePrice":{"amount":"9999999999.99","currency":"TRY"}}""", "Money.Invalid" },
        { """{"trialDays":91}""", "Field.Invalid" },
    };

    [Theory]
    [MemberData(nameof(InvalidBodies))]
    public async Task Invalid_parts_are_field_errors(string patch, string code)
    {
        var body = JsonSerializer.SerializeToNode(NewPlan())!.AsObject();
        foreach (var (key, value) in System.Text.Json.Nodes.JsonNode.Parse(patch)!.AsObject().ToList())
        {
            body[key] = value?.DeepClone();
        }

        var response = await _platform.PostAsync(
            "/api/v1/platform/plans",
            new StringContent(body.ToJsonString(), System.Text.Encoding.UTF8, "application/json"),
            Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("errors");
        errors.EnumerateObject().SelectMany(e => e.Value.EnumerateArray().Select(v => v.GetString())).ShouldContain(code);
    }

    [Fact]
    public async Task Unknown_plans_are_not_found()
    {
        var response = await _platform.GetAsync($"/api/v1/platform/plans/{Guid.CreateVersion7()}", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await CodeAsync(response)).ShouldBe("Plan.NotFound");
    }

    [Theory]
    [InlineData("SchoolAdmin")]
    [InlineData("Coach")]
    [InlineData("Parent")]
    public async Task Only_the_platform_admin_manages_plans(string role)
    {
        var school = await TestSchools.CreateAsync(Api, "okul-a");
        using var client = Api.CreateClient();
        client.Authorize(TestTokens.Create(Guid.CreateVersion7(), role, school.Value, Api.Clock.GetUtcNow()));

        (await client.GetAsync("/api/v1/platform/plans", Ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await client.PostAsJsonAsync("/api/v1/platform/plans", NewPlan(), Ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private async Task<Guid> CreateAsync(object plan)
    {
        var response = await _platform.PostAsJsonAsync("/api/v1/platform/plans", plan, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetGuid();
    }

    private Task<JsonElement> GetAsync(Guid id) => _platform.GetFromJsonAsync<JsonElement>($"/api/v1/platform/plans/{id}", Ct);

    private static async Task<string?> CodeAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("code").GetString();
}
