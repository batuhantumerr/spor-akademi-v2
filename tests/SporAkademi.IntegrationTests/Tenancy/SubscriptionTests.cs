using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SporAkademi.Application.Abstractions.Auditing;
using SporAkademi.Application.Tenancy;
using SporAkademi.Domain.Tenancy;
using SporAkademi.Infrastructure.Audit;
using SporAkademi.Infrastructure.Tenancy;
using SporAkademi.IntegrationTests.Infrastructure;

namespace SporAkademi.IntegrationTests.Tenancy;

/// <summary>
/// S-03 (DEC-714 – DEC-731): the Platform Admin gives a school a plan, the periods are charged, payments are recorded by
/// hand, and the nightly job opens the periods auto-renewal is behind on. The test clock's today is 2027-01-14.
/// </summary>
[Trait("Story", "S-03")]
public sealed class SubscriptionTests(DatabaseFixture database) : IntegrationTest(database)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private HttpClient _platform = null!;
    private SchoolId _school;
    private Guid _plan;

    private string Url => $"/api/v1/platform/schools/{_school.Value}/subscription";

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        _platform = Api.CreateClient();
        _platform.Authorize(TestTokens.Create(Guid.CreateVersion7(), "PlatformAdmin", null, Api.Clock.GetUtcNow()));
        _school = await TestSchools.CreateAsync(Api, "okul-a");
        _plan = await CreatePlanAsync("standart");
    }

    public override async ValueTask DisposeAsync()
    {
        _platform.Dispose();
        await base.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task A_school_without_a_subscription_has_none()
    {
        var response = await _platform.GetAsync(Url, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await CodeAsync(response)).ShouldBe("Subscription.NotFound");
    }

    [Fact]
    public async Task Starting_with_the_plans_trial_charges_nothing_yet()
    {
        var subscription = await StartAsync(trialDays: null);

        subscription.GetProperty("status").GetString().ShouldBe("Trialing");
        subscription.GetProperty("trialEndsOn").GetString().ShouldBe("2027-01-27");
        subscription.GetProperty("charges").GetArrayLength().ShouldBe(0);
        subscription.GetProperty("access").GetProperty("access").GetString().ShouldBe("Full");
        subscription.GetProperty("access").GetProperty("reason").GetString().ShouldBe("Trial");
        subscription.GetProperty("limits").GetProperty("students").GetInt32().ShouldBe(200);
        subscription.GetProperty("today").GetString().ShouldBe("2027-01-14");
    }

    [Fact]
    public async Task Starting_without_a_trial_charges_the_first_period_by_the_active_students()
    {
        using var admin = Api.SchoolAdminClient(_school);
        for (var i = 0; i < 3; i++)
        {
            (await admin.PostAsJsonAsync("/api/v1/students", Student($"Öğrenci{i}"), Ct)).StatusCode.ShouldBe(HttpStatusCode.Created);
        }

        var subscription = await StartAsync(trialDays: 0);

        subscription.GetProperty("status").GetString().ShouldBe("Active");
        subscription.GetProperty("periodStart").GetString().ShouldBe("2027-01-14");
        subscription.GetProperty("periodEnd").GetString().ShouldBe("2027-02-13");
        subscription.GetProperty("activeStudents").GetInt32().ShouldBe(3);
        var charge = subscription.GetProperty("charges").EnumerateArray().ShouldHaveSingleItem();
        charge.GetProperty("activeStudents").GetInt32().ShouldBe(3);
        charge.GetProperty("tierUpToStudents").GetInt32().ShouldBe(50);
        charge.GetProperty("amount").GetProperty("amount").GetString().ShouldBe("1500.00");
        charge.GetProperty("isPaid").GetBoolean().ShouldBeFalse();
        subscription.GetProperty("openBalance").GetProperty("amount").GetString().ShouldBe("1500.00");
    }

    [Fact]
    public async Task A_school_has_one_subscription()
    {
        await StartAsync(trialDays: 0);

        var again = await _platform.PostAsJsonAsync(Url, new { planId = _plan }, Ct);

        again.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await CodeAsync(again)).ShouldBe("Subscription.AlreadyExists");
    }

    [Fact]
    public async Task Payments_are_recorded_in_parts_and_voided_with_a_reason()
    {
        var charge = (await StartAsync(trialDays: 0)).GetProperty("charges")[0].GetProperty("id").GetGuid();

        var first = await PayAsync(charge, "1000");
        first.StatusCode.ShouldBe(HttpStatusCode.Created);
        var paid = await PayAsync(charge, "500.00");
        var body = await paid.Content.ReadFromJsonAsync<JsonElement>(Ct);
        var chargeDto = body.GetProperty("charges")[0];
        chargeDto.GetProperty("isPaid").GetBoolean().ShouldBeTrue();
        chargeDto.GetProperty("payments").GetArrayLength().ShouldBe(2);
        chargeDto.GetProperty("payments")[0].GetProperty("method").GetString().ShouldBe("BankTransfer");
        chargeDto.GetProperty("payments")[0].GetProperty("reference").GetString().ShouldBe("EFT-42");

        var over = await PayAsync(charge, "1");
        over.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await CodeAsync(over)).ShouldBe("Subscription.PaymentExceedsBalance");

        var payment = chargeDto.GetProperty("payments")[1].GetProperty("id").GetGuid();
        var voided = await _platform.PostAsJsonAsync($"{Url}/payments/{payment}/void", new { reason = "Yanlış tutar" }, Ct);
        voided.StatusCode.ShouldBe(HttpStatusCode.OK);
        var after = (await voided.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("charges")[0];
        after.GetProperty("balance").GetProperty("amount").GetString().ShouldBe("500.00");
        after.GetProperty("payments")[1].GetProperty("voidReason").GetString().ShouldBe("Yanlış tutar");
    }

    [Fact]
    public async Task Two_concurrent_payments_of_the_whole_balance_cannot_both_pass()
    {
        var charge = (await StartAsync(trialDays: 0)).GetProperty("charges")[0].GetProperty("id").GetGuid();

        var responses = await Task.WhenAll(PayAsync(charge, "1500"), PayAsync(charge, "1500"));

        responses.Count(r => r.StatusCode == HttpStatusCode.Created).ShouldBe(1);
        responses.Single(r => r.StatusCode != HttpStatusCode.Created).StatusCode
            .ShouldBeOneOf(HttpStatusCode.Conflict, HttpStatusCode.UnprocessableEntity);
        var after = (await GetAsync()).GetProperty("charges")[0];
        after.GetProperty("paid").GetProperty("amount").GetString().ShouldBe("1500.00");
        after.GetProperty("payments").GetArrayLength().ShouldBe(1);
    }

    [Fact]
    public async Task An_unpaid_charge_warns_then_turns_read_only_after_the_grace_days()
    {
        await StartAsync(trialDays: 0);

        Api.Clock.Advance(TimeSpan.FromDays(3));
        var warning = (await GetAsync()).GetProperty("access");
        warning.GetProperty("access").GetString().ShouldBe("Warning");
        warning.GetProperty("reason").GetString().ShouldBe("Overdue");
        warning.GetProperty("readOnlyFrom").GetString().ShouldBe("2027-01-22");

        Api.Clock.Advance(TimeSpan.FromDays(5));
        (await GetAsync()).GetProperty("access").GetProperty("access").GetString().ShouldBe("ReadOnly");
    }

    [Fact]
    public async Task A_charge_without_payments_is_voided_with_a_reason()
    {
        var charge = (await StartAsync(trialDays: 0)).GetProperty("charges")[0].GetProperty("id").GetGuid();

        var missing = await _platform.PostAsJsonAsync($"{Url}/charges/{charge}/void", new { reason = "" }, Ct);
        missing.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var voided = await _platform.PostAsJsonAsync($"{Url}/charges/{charge}/void", new { reason = "Tanıtım ayı" }, Ct);
        var body = await voided.Content.ReadFromJsonAsync<JsonElement>(Ct);
        body.GetProperty("openBalance").GetProperty("amount").GetString().ShouldBe("0.00");
        body.GetProperty("charges")[0].GetProperty("voidReason").GetString().ShouldBe("Tanıtım ayı");
    }

    [Fact]
    public async Task Settings_plan_change_renewal_cancel_and_suspension_follow_the_rules()
    {
        await StartAsync(trialDays: 0);
        var pro = await CreatePlanAsync("pro");

        var settings = await PutAsync("settings", new
        {
            autoRenew = false,
            customPrice = new { amount = "999", currency = "TRY" },
            customLimits = new { students = 500, coaches = (int?)null, groups = (int?)null, storageMb = (int?)null },
        });
        settings.GetProperty("autoRenew").GetBoolean().ShouldBeFalse();
        settings.GetProperty("customPrice").GetProperty("amount").GetString().ShouldBe("999.00");
        settings.GetProperty("limits").GetProperty("students").GetInt32().ShouldBe(500);
        settings.GetProperty("limits").GetProperty("coaches").ValueKind.ShouldBe(JsonValueKind.Null);

        (await PutAsync("plan", new { planId = pro })).GetProperty("planCode").GetString().ShouldBe("pro");

        var renewed = await PostAsync("renew");
        var charges = renewed.GetProperty("charges").EnumerateArray().ToList();
        charges.Count.ShouldBe(2);
        charges[0].GetProperty("periodStart").GetString().ShouldBe("2027-02-14");
        charges[0].GetProperty("amount").GetProperty("amount").GetString().ShouldBe("999.00");
        charges[0].GetProperty("planName").GetString().ShouldBe("Paket pro");

        (await PostAsync("cancel")).GetProperty("status").GetString().ShouldBe("Cancelled");
        (await PostAsync("reactivate")).GetProperty("status").GetString().ShouldBe("Active");

        var suspended = await _platform.PostAsJsonAsync($"{Url}/suspend", new { reason = "Ödeme yapılmadı" }, Ct);
        var body = await suspended.Content.ReadFromJsonAsync<JsonElement>(Ct);
        body.GetProperty("status").GetString().ShouldBe("Suspended");
        body.GetProperty("access").GetProperty("access").GetString().ShouldBe("Suspended");
        body.GetProperty("suspensionReason").GetString().ShouldBe("Ödeme yapılmadı");

        var renewWhileSuspended = await _platform.PostAsync($"{Url}/renew", null, Ct);
        (await CodeAsync(renewWhileSuspended)).ShouldBe("Subscription.Suspended");
        (await PostAsync("resume")).GetProperty("status").GetString().ShouldBe("Active");
    }

    [Fact]
    public async Task The_trial_end_can_be_extended_but_not_moved_into_the_past()
    {
        await StartAsync(trialDays: null);

        (await PutAsync("trial", new { endsOn = "2027-02-28" })).GetProperty("trialEndsOn").GetString().ShouldBe("2027-02-28");
        var past = await _platform.PutAsJsonAsync($"{Url}/trial", new { endsOn = "2027-01-01" }, Ct);
        (await CodeAsync(past)).ShouldBe("Subscription.DateInPast");
    }

    [Fact]
    public async Task The_nightly_job_opens_each_missed_period_once()
    {
        await StartAsync(trialDays: 0);
        Api.Clock.Advance(TimeSpan.FromDays(70));

        // 2027-03-25: the periods from 02-14 and 03-14 are due.
        (await RunJobAsync()).ShouldBe(2);
        (await RunJobAsync()).ShouldBe(0);

        var charges = (await GetAsync()).GetProperty("charges").EnumerateArray().Select(c => c.GetProperty("periodStart").GetString()).ToList();
        charges.ShouldBe(["2027-03-14", "2027-02-14", "2027-01-14"]);
    }

    [Fact]
    public async Task A_new_school_gets_the_default_plans_trial_or_the_chosen_plan()
    {
        await _platform.PutAsJsonAsync($"/api/v1/platform/plans/{_plan}", PlanTests.NewPlan(isDefault: true), Ct);

        var created = await _platform.PostAsJsonAsync("/api/v1/platform/schools", NewSchool("yeni-okul", "mudur1@example.com", planId: null), Ct);
        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        var schoolId = (await created.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("school").GetProperty("id").GetGuid();
        var subscription = await _platform.GetFromJsonAsync<JsonElement>($"/api/v1/platform/schools/{schoolId}/subscription", Ct);
        subscription.GetProperty("planId").GetGuid().ShouldBe(_plan);
        subscription.GetProperty("status").GetString().ShouldBe("Trialing");

        var unknown = await _platform.PostAsJsonAsync("/api/v1/platform/schools", NewSchool("baska-okul", "mudur2@example.com", Guid.CreateVersion7()), Ct);
        unknown.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await CodeAsync(unknown)).ShouldBe("Plan.NotFound");
    }

    [Fact]
    public async Task Without_a_default_plan_a_new_school_has_no_subscription()
    {
        var created = await _platform.PostAsJsonAsync("/api/v1/platform/schools", NewSchool("yeni-okul", "mudur1@example.com", planId: null), Ct);
        var schoolId = (await created.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("school").GetProperty("id").GetGuid();

        (await _platform.GetAsync($"/api/v1/platform/schools/{schoolId}/subscription", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Changes_are_in_the_schools_audit_log()
    {
        var charge = (await StartAsync(trialDays: 0)).GetProperty("charges")[0].GetProperty("id").GetGuid();
        await PayAsync(charge, "100");

        var entries = await AcrossSchoolsAsync(db => db.Set<AuditEntry>().IgnoreQueryFilters().AsNoTracking()
            .Where(e => e.EntityType == AuditEntityType.Subscription || e.EntityType == AuditEntityType.SubscriptionPayment)
            .ToListAsync(Ct));

        entries.Select(e => e.EntityType).ShouldBe([AuditEntityType.Subscription, AuditEntityType.SubscriptionPayment], ignoreOrder: true);
        entries.ShouldAllBe(e => e.TenantId == _school && e.UserRole == "PlatformAdmin" && e.Action == AuditAction.Create);
    }

    [Fact]
    public async Task The_usage_function_counts_a_school_and_hides_other_schools_from_a_school_scope()
    {
        var other = await TestSchools.CreateAsync(Api, "okul-b");
        using var admin = Api.SchoolAdminClient(_school);
        (await admin.PostAsJsonAsync("/api/v1/students", Student("Ali"), Ct)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var all = await InScopeAsync(sp => sp.GetRequiredService<ISchoolUsageReader>().AllAsync(Ct));
        all[_school].ActiveStudents.ShouldBe(1);
        all[other].ShouldBe(SchoolUsage.None);

        var fromB = await InScopeAsync(async sp =>
        {
            sp.GetRequiredService<SporAkademi.Infrastructure.Persistence.BackgroundTenantContext>().Enter(other.Value);
            return await sp.GetRequiredService<ISchoolUsageReader>().ForSchoolAsync(_school, Ct);
        });
        fromB.ShouldBe(SchoolUsage.None);
    }

    [Theory]
    [InlineData("SchoolAdmin")]
    [InlineData("Coach")]
    [InlineData("Parent")]
    public async Task Only_the_platform_admin_manages_subscriptions(string role)
    {
        using var client = Api.CreateClient();
        client.Authorize(TestTokens.Create(Guid.CreateVersion7(), role, _school.Value, Api.Clock.GetUtcNow()));

        (await client.GetAsync(Url, Ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await client.PostAsJsonAsync(Url, new { planId = _plan }, Ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    internal static object Student(string firstName) => new
    {
        firstName,
        lastName = "Deneme",
        birthDate = "2015-05-01",
        gender = "Male",
        emergencyContact = new { name = "Acil Kişi", phone = "0532 799 99 99", relationship = "Teyze" },
        guardians = new object[]
        {
            new { newGuardian = new { firstName = "Veli", lastName = "Deneme", phone = "0532 111 22 33", email = "veli@example.com" }, relationship = "Mother" },
        },
    };

    private static object NewSchool(string slug, string email, Guid? planId) => new
    {
        name = "Yeni Okul",
        slug,
        timeZone = "Europe/Istanbul",
        admin = new { firstName = "Selin", lastName = "Aksoy", email },
        planId,
    };

    private async Task<Guid> CreatePlanAsync(string code)
    {
        var plan = JsonSerializer.SerializeToNode(PlanTests.NewPlan(code))!.AsObject();
        plan["name"] = $"Paket {code}";
        var response = await _platform.PostAsync(
            "/api/v1/platform/plans",
            new StringContent(plan.ToJsonString(), System.Text.Encoding.UTF8, "application/json"),
            Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("id").GetGuid();
    }

    private async Task<JsonElement> StartAsync(int? trialDays)
    {
        var response = await _platform.PostAsJsonAsync(Url, new { planId = _plan, trialDays }, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
    }

    /// <summary>Reads with a fresh token: the clock may have moved past the previous one's lifetime.</summary>
    private Task<JsonElement> GetAsync()
    {
        _platform.Authorize(TestTokens.Create(Guid.CreateVersion7(), "PlatformAdmin", null, Api.Clock.GetUtcNow()));
        return _platform.GetFromJsonAsync<JsonElement>(Url, Ct);
    }

    private async Task<JsonElement> PutAsync(string path, object body)
    {
        var response = await _platform.PutAsJsonAsync($"{Url}/{path}", body, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
    }

    private async Task<JsonElement> PostAsync(string path)
    {
        var response = await _platform.PostAsync($"{Url}/{path}", null, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
    }

    private Task<HttpResponseMessage> PayAsync(Guid charge, string amount) =>
        _platform.PostAsJsonAsync(
            $"{Url}/charges/{charge}/payments",
            new { amount = new { amount, currency = "TRY" }, paidOn = "2027-01-14", method = "BankTransfer", reference = "EFT-42", note = (string?)null },
            Ct);

    private Task<int> RunJobAsync() => InScopeAsync(sp => sp.GetRequiredService<SubscriptionRenewalJob>().RunAsync(Ct));

    private static async Task<string?> CodeAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("code").GetString();
}
