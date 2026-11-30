using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SporAkademi.Domain.Tenancy;
using SporAkademi.IntegrationTests.Infrastructure;

namespace SporAkademi.IntegrationTests.Tenancy;

/// <summary>
/// S-04 (DEC-718, DEC-722, DEC-730): usage against limits, the school list's subscription columns and the Platform
/// Admin's summary. The test clock's today is 2027-01-14.
/// </summary>
[Trait("Story", "S-04")]
public sealed class SubscriptionOverviewTests(DatabaseFixture database) : IntegrationTest(database)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private HttpClient _platform = null!;
    private SchoolId _paying;
    private SchoolId _trial;
    private SchoolId _none;
    private Guid _monthly;
    private Guid _yearly;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        _platform = Api.CreateClient();
        _platform.Authorize(TestTokens.Create(Guid.CreateVersion7(), "PlatformAdmin", null, Api.Clock.GetUtcNow()));
        _paying = await TestSchools.CreateAsync(Api, "aylik-okul");
        _trial = await TestSchools.CreateAsync(Api, "deneme-okul");
        _none = await TestSchools.CreateAsync(Api, "paketsiz-okul");
        _monthly = await CreatePlanAsync("aylik", "Monthly", students: 2);
        _yearly = await CreatePlanAsync("yillik", "Yearly", students: null);
    }

    public override async ValueTask DisposeAsync()
    {
        _platform.Dispose();
        await base.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task The_subscription_shows_usage_against_its_limits()
    {
        await StartAsync(_paying, _monthly, trialDays: 0);
        await AddStudentsAsync(_paying, 2);

        var subscription = await _platform.GetFromJsonAsync<JsonElement>($"/api/v1/platform/schools/{_paying.Value}/subscription", Ct);

        var students = subscription.GetProperty("usage").EnumerateArray().Single(u => u.GetProperty("kind").GetString() == "Students");
        students.GetProperty("used").GetInt64().ShouldBe(2);
        students.GetProperty("limit").GetInt32().ShouldBe(2);
        students.GetProperty("level").GetString().ShouldBe("Reached");
        var groups = subscription.GetProperty("usage").EnumerateArray().Single(u => u.GetProperty("kind").GetString() == "Groups");
        groups.GetProperty("limit").ValueKind.ShouldBe(JsonValueKind.Null);
        groups.GetProperty("level").GetString().ShouldBe("Ok");
    }

    [Fact]
    public async Task The_school_list_shows_plan_status_and_students()
    {
        await StartAsync(_paying, _monthly, trialDays: 0);
        await StartAsync(_trial, _yearly, trialDays: 10);
        await AddStudentsAsync(_paying, 1);

        var page = await _platform.GetFromJsonAsync<JsonElement>("/api/v1/platform/schools", Ct);

        var items = page.GetProperty("items").EnumerateArray().ToDictionary(i => i.GetProperty("slug").GetString()!);
        var paying = items["aylik-okul"];
        paying.GetProperty("activeStudents").GetInt32().ShouldBe(1);
        paying.GetProperty("subscription").GetProperty("planName").GetString().ShouldBe("Paket aylik");
        paying.GetProperty("subscription").GetProperty("status").GetString().ShouldBe("Active");
        paying.GetProperty("subscription").GetProperty("openBalance").GetProperty("amount").GetString().ShouldBe("1500.00");
        paying.GetProperty("subscription").GetProperty("coveredUntil").GetString().ShouldBe("2027-02-13");
        items["deneme-okul"].GetProperty("subscription").GetProperty("status").GetString().ShouldBe("Trialing");
        items["paketsiz-okul"].GetProperty("subscription").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task The_summary_counts_revenue_receivables_ends_and_limit_alerts()
    {
        await StartAsync(_paying, _monthly, trialDays: 0);
        await StartAsync(_trial, _yearly, trialDays: 10);
        await AddStudentsAsync(_paying, 2);
        var third = await TestSchools.CreateAsync(Api, "yillik-okul");
        await StartAsync(third, _yearly, trialDays: 0);
        Api.Clock.Advance(TimeSpan.FromDays(3));
        _platform.Authorize(TestTokens.Create(Guid.CreateVersion7(), "PlatformAdmin", null, Api.Clock.GetUtcNow()));

        var summary = await _platform.GetFromJsonAsync<JsonElement>("/api/v1/platform/summary", Ct);

        summary.GetProperty("schools").GetInt32().ShouldBe(4);
        // Monthly 1500 + yearly 1500 / 12 = 1625.
        summary.GetProperty("monthlyRecurringRevenue").GetProperty("amount").GetString().ShouldBe("1625.00");
        summary.GetProperty("openBalance").GetProperty("amount").GetString().ShouldBe("3000.00");
        summary.GetProperty("overdueBalance").GetProperty("amount").GetString().ShouldBe("3000.00");
        var overdue = summary.GetProperty("overdue").EnumerateArray().ToList();
        overdue.Count.ShouldBe(2);
        overdue.ShouldAllBe(o => o.GetProperty("daysLate").GetInt32() == 3 && o.GetProperty("access").GetString() == "Warning");

        var upcoming = summary.GetProperty("upcoming").EnumerateArray().ShouldHaveSingleItem();
        upcoming.GetProperty("schoolId").GetGuid().ShouldBe(_trial.Value);
        upcoming.GetProperty("kind").GetString().ShouldBe("TrialEnds");
        upcoming.GetProperty("on").GetString().ShouldBe("2027-01-23");

        var alert = summary.GetProperty("limitAlerts").EnumerateArray().ShouldHaveSingleItem();
        alert.GetProperty("schoolId").GetGuid().ShouldBe(_paying.Value);
        alert.GetProperty("kind").GetString().ShouldBe("Students");
        alert.GetProperty("level").GetString().ShouldBe("Reached");

        var byStatus = summary.GetProperty("byStatus").EnumerateArray()
            .ToDictionary(s => s.GetProperty("status").GetString()!, s => s.GetProperty("schools").GetInt32());
        byStatus["Active"].ShouldBe(2);
        byStatus["Trialing"].ShouldBe(1);
        byStatus["None"].ShouldBe(1);
        summary.GetProperty("byPlan").EnumerateArray().Select(p => p.GetProperty("schools").GetInt32()).ShouldBe([2, 1]);
    }

    [Fact]
    public async Task Recurring_revenue_counts_a_cancelled_running_period_but_not_a_suspended_school()
    {
        await StartAsync(_paying, _monthly, trialDays: 0);
        var yearly = await TestSchools.CreateAsync(Api, "yillik-okul");
        await StartAsync(yearly, _yearly, trialDays: 0);

        (await _platform.PostAsync($"/api/v1/platform/schools/{_paying.Value}/subscription/cancel", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await MrrAsync()).ShouldBe("1625.00");

        (await _platform.PostAsJsonAsync($"/api/v1/platform/schools/{yearly.Value}/subscription/suspend", new { reason = "x" }, Ct))
            .StatusCode.ShouldBe(HttpStatusCode.OK);
        (await MrrAsync()).ShouldBe("1500.00");
    }

    [Fact]
    public void Storage_is_judged_in_bytes_against_megabytes()
    {
        LimitUsage.StorageLevel(LimitUsage.BytesPerMb * 99, 100).ShouldBe(UsageLevel.Near);
        LimitUsage.StorageLevel((LimitUsage.BytesPerMb * 100) - 1, 100).ShouldBe(UsageLevel.Near);
        LimitUsage.StorageLevel(LimitUsage.BytesPerMb * 100, 100).ShouldBe(UsageLevel.Reached);
        LimitUsage.StorageLevel(long.MaxValue / 2, null).ShouldBe(UsageLevel.Ok);
    }

    private async Task<string?> MrrAsync() =>
        (await _platform.GetFromJsonAsync<JsonElement>("/api/v1/platform/summary", Ct))
            .GetProperty("monthlyRecurringRevenue").GetProperty("amount").GetString();

    [Theory]
    [InlineData("SchoolAdmin")]
    [InlineData("Coach")]
    public async Task Only_the_platform_admin_reads_the_summary(string role)
    {
        using var client = Api.CreateClient();
        client.Authorize(TestTokens.Create(Guid.CreateVersion7(), role, _paying.Value, Api.Clock.GetUtcNow()));

        (await client.GetAsync("/api/v1/platform/summary", Ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private async Task<Guid> CreatePlanAsync(string code, string period, int? students)
    {
        var plan = JsonSerializer.SerializeToNode(PlanTests.NewPlan(code))!.AsObject();
        plan["name"] = $"Paket {code}";
        plan["billingPeriod"] = period;
        plan["limits"] = JsonSerializer.SerializeToNode(new { students, coaches = (int?)null, groups = (int?)null, storageMb = (int?)null });
        var response = await _platform.PostAsync(
            "/api/v1/platform/plans",
            new StringContent(plan.ToJsonString(), System.Text.Encoding.UTF8, "application/json"),
            Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetGuid();
    }

    private async Task StartAsync(SchoolId school, Guid plan, int trialDays)
    {
        var response = await _platform.PostAsJsonAsync($"/api/v1/platform/schools/{school.Value}/subscription", new { planId = plan, trialDays }, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    private async Task AddStudentsAsync(SchoolId school, int count)
    {
        using var admin = Api.SchoolAdminClient(school);
        for (var i = 0; i < count; i++)
        {
            (await admin.PostAsJsonAsync("/api/v1/students", SubscriptionTests.Student($"Öğrenci{i}"), Ct)).StatusCode.ShouldBe(HttpStatusCode.Created);
        }
    }
}
