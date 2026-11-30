using SporAkademi.Domain.SharedKernel;
using SporAkademi.Domain.Tenancy;

namespace SporAkademi.Domain.UnitTests.Tenancy;

[Trait("Story", "S-02")]
public sealed class PlanTests
{
    private static PlanTier Tier(int? upTo, decimal price) => PlanTier.Create(upTo, Money.Try(price)).Value;

    private static PlanDefinition Definition(IReadOnlyList<PlanTier>? tiers = null, IReadOnlyCollection<string>? features = null) => new(
        "Standart",
        "Orta boy okullar",
        BillingPeriod.Monthly,
        Money.Try(500m),
        tiers ?? [Tier(50, 1000m), Tier(150, 2000m), Tier(null, 3500m)],
        PlanLimits.Create(200, 20, 30, 1024).Value,
        features ?? ["parent-online-payments", "reports"],
        14);

    private static Plan NewPlan(PlanDefinition? definition = null) =>
        Plan.Create(Slug.Create("standart").Value, definition ?? Definition()).Value;

    [Theory]
    [InlineData(0, 1500)]
    [InlineData(50, 1500)]
    [InlineData(51, 2500)]
    [InlineData(150, 2500)]
    [InlineData(151, 4000)]
    [InlineData(10_000, 4000)]
    public void The_price_is_the_base_plus_the_tier_the_active_students_fall_in(int students, decimal expected)
    {
        NewPlan().PriceFor(students).ShouldBe(Money.Try(expected));
    }

    [Fact]
    public void Features_are_kept_in_catalog_order()
    {
        NewPlan().Features.ShouldBe(["reports", "parent-online-payments"]);
    }

    /// <summary>Bounds separated by commas, <c>-</c> for an unbounded tier.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("50")]
    [InlineData("-,-")]
    [InlineData("50,50,-")]
    [InlineData("100,50,-")]
    [InlineData("-,50")]
    public void Tiers_need_increasing_bounds_and_an_unbounded_last_tier(string bounds)
    {
        var tiers = bounds.Length == 0
            ? []
            : bounds.Split(',').Select(b => Tier(b == "-" ? null : int.Parse(b, System.Globalization.CultureInfo.InvariantCulture), 10m)).ToList();

        var result = Plan.Create(Slug.Create("deneme").Value, Definition(tiers: tiers));

        result.Error.ShouldBe(PlanErrors.InvalidTiers);
    }

    [Fact]
    public void A_tier_bound_is_at_least_one_student()
    {
        PlanTier.Create(0, Money.Try(1m)).Error.ShouldBe(PlanErrors.InvalidTiers);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(PlanLimits.MaxValue + 1)]
    public void Limits_are_empty_or_positive(int value)
    {
        PlanLimits.Create(value, null, null, null).Error.ShouldBe(PlanErrors.InvalidLimits);
        PlanLimits.Create(null, null, null, null).Value.ShouldBe(PlanLimits.Unlimited);
    }

    [Fact]
    public void Unknown_or_repeated_features_are_refused()
    {
        Plan.Create(Slug.Create("deneme").Value, Definition(features: ["no-such"])).Error.ShouldBe(PlanErrors.UnknownFeature);
        Plan.Create(Slug.Create("deneme").Value, Definition(features: ["reports", "reports"])).Error.ShouldBe(PlanErrors.UnknownFeature);
    }

    [Fact]
    public void An_archived_plan_loses_the_default_and_cannot_become_it()
    {
        var plan = NewPlan();
        plan.MakeDefault().IsSuccess.ShouldBeTrue();

        plan.Archive();

        plan.IsDefault.ShouldBeFalse();
        plan.MakeDefault().Error.ShouldBe(PlanErrors.Archived);
        plan.Restore();
        plan.MakeDefault().IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public void An_update_replaces_the_definition_but_keeps_the_code()
    {
        var plan = NewPlan();

        plan.Update(Definition(tiers: [Tier(null, 100m)]) with { Name = "  Pro  ", BillingPeriod = BillingPeriod.Yearly })
            .IsSuccess.ShouldBeTrue();

        plan.Name.ShouldBe("Pro");
        plan.Code.Value.ShouldBe("standart");
        plan.BillingPeriod.ShouldBe(BillingPeriod.Yearly);
        plan.PriceFor(1000).ShouldBe(Money.Try(600m));
    }
}
