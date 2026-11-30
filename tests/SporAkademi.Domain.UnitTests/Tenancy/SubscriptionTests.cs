using SporAkademi.Domain.SharedKernel;
using SporAkademi.Domain.Tenancy;

namespace SporAkademi.Domain.UnitTests.Tenancy;

[Trait("Story", "S-03")]
public sealed class SubscriptionTests
{
    private const int Grace = 7;
    private static readonly SchoolId School = SchoolId.From(Guid.CreateVersion7());
    private static readonly DateOnly Day1 = new(2026, 12, 1);
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private static Plan NewPlan(BillingPeriod period = BillingPeriod.Monthly, int trialDays = 14) => Plan.Create(
        Slug.Create("standart").Value,
        new PlanDefinition(
            "Standart",
            null,
            period,
            Money.Try(500m),
            [PlanTier.Create(50, Money.Try(1000m)).Value, PlanTier.Create(null, Money.Try(2000m)).Value],
            PlanLimits.Create(200, 10, 20, 1024).Value,
            ["reports"],
            trialDays)).Value;

    private static Subscription Paid(Plan? plan = null, int students = 10) =>
        Subscription.Start(School, plan ?? NewPlan(), Day1, trialDays: 0, students).Value;

    [Fact]
    public void A_trial_covers_its_days_and_charges_nothing()
    {
        var subscription = Subscription.Start(School, NewPlan(), Day1, 14, 0).Value;

        subscription.Status.ShouldBe(SubscriptionStatus.Trialing);
        subscription.TrialEndsOn.ShouldBe(new DateOnly(2026, 12, 14));
        subscription.Charges.ShouldBeEmpty();
        subscription.AccessOn(new DateOnly(2026, 12, 14), Grace).ShouldBe(new SubscriptionAccessState(SubscriptionAccess.Full, SubscriptionAccessReason.Trial));
    }

    [Fact]
    public void Without_a_trial_the_first_period_and_its_charge_start_at_once()
    {
        var subscription = Paid(students: 60);

        subscription.Status.ShouldBe(SubscriptionStatus.Active);
        subscription.PeriodStart.ShouldBe(Day1);
        subscription.PeriodEnd.ShouldBe(new DateOnly(2026, 12, 31));
        var charge = subscription.Charges.ShouldHaveSingleItem();
        charge.Amount.ShouldBe(Money.Try(2500m));
        charge.DueOn.ShouldBe(Day1);
        charge.ActiveStudents.ShouldBe(60);
        charge.TierUpToStudents.ShouldBeNull();
    }

    [Fact]
    public void A_yearly_period_lasts_a_year_and_a_custom_price_replaces_the_plans()
    {
        var subscription = Subscription.Start(School, NewPlan(BillingPeriod.Yearly, 0), Day1, 0, 10).Value;
        subscription.SetCustomPrice(Money.Try(9000m));

        subscription.Renew(Day1, NewPlan(BillingPeriod.Yearly, 0), 10).IsSuccess.ShouldBeTrue();

        subscription.PeriodStart.ShouldBe(new DateOnly(2027, 12, 1));
        subscription.PeriodEnd.ShouldBe(new DateOnly(2028, 11, 30));
        subscription.Charges[^1].Amount.ShouldBe(Money.Try(9000m));
    }

    [Theory]
    [InlineData(1, SubscriptionAccess.Full)]
    [InlineData(2, SubscriptionAccess.Warning)]
    [InlineData(8, SubscriptionAccess.Warning)]
    [InlineData(9, SubscriptionAccess.ReadOnly)]
    public void An_unpaid_charge_warns_for_the_grace_days_then_turns_read_only(int day, SubscriptionAccess expected)
    {
        var subscription = Paid();

        var state = subscription.AccessOn(new DateOnly(2026, 12, day), Grace);

        state.Access.ShouldBe(expected);
        if (expected != SubscriptionAccess.Full)
        {
            state.Reason.ShouldBe(SubscriptionAccessReason.Overdue);
            state.Since.ShouldBe(Day1);
        }

        if (expected == SubscriptionAccess.Warning)
        {
            state.ReadOnlyFrom.ShouldBe(new DateOnly(2026, 12, 9));
        }
    }

    [Fact]
    public void Paying_the_balance_in_parts_lifts_the_restriction()
    {
        var subscription = Paid();
        var charge = subscription.Charges[0].Id;

        subscription.RecordPayment(charge, Money.Try(1000m), Day1, SubscriptionPaymentMethod.BankTransfer, "EFT-1", null).IsSuccess.ShouldBeTrue();
        subscription.AccessOn(new DateOnly(2026, 12, 20), Grace).Access.ShouldBe(SubscriptionAccess.ReadOnly);
        subscription.RecordPayment(charge, Money.Try(500m), Day1, SubscriptionPaymentMethod.Cash, null, null).IsSuccess.ShouldBeTrue();

        subscription.AccessOn(new DateOnly(2026, 12, 20), Grace).ShouldBe(SubscriptionAccessState.Unrestricted);
        subscription.Charges[0].IsOpen.ShouldBeFalse();
    }

    [Theory]
    [InlineData("0")]
    [InlineData("1500.01")]
    public void A_payment_is_positive_and_at_most_the_balance(string amount)
    {
        var subscription = Paid();

        var result = subscription.RecordPayment(
            subscription.Charges[0].Id, Money.Try(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture)), Day1, SubscriptionPaymentMethod.Other, null, null);

        result.Error.ShouldBe(SubscriptionErrors.PaymentExceedsBalance);
    }

    [Fact]
    public void A_voided_payment_reopens_the_balance_and_a_charge_with_payments_cannot_be_voided()
    {
        var subscription = Paid();
        var charge = subscription.Charges[0].Id;
        var payment = subscription.RecordPayment(charge, Money.Try(1500m), Day1, SubscriptionPaymentMethod.CreditCard, null, null).Value;

        subscription.VoidCharge(charge, "ücretsiz ay", Now).Error.ShouldBe(SubscriptionErrors.ChargeHasPayments);
        subscription.VoidPayment(payment.Id, "yanlış kayıt", Now).IsSuccess.ShouldBeTrue();
        subscription.Charges[0].Balance.ShouldBe(Money.Try(1500m));
        subscription.VoidCharge(charge, "ücretsiz ay", Now).IsSuccess.ShouldBeTrue();

        subscription.Charges[0].IsOpen.ShouldBeFalse();
        subscription.AccessOn(new DateOnly(2026, 12, 20), Grace).ShouldBe(SubscriptionAccessState.Unrestricted);
    }

    [Fact]
    public void Catching_up_opens_one_period_per_missed_period_and_is_idempotent()
    {
        var subscription = Paid();

        subscription.CatchUp(new DateOnly(2027, 2, 15), NewPlan(), 70).ShouldBe(2);
        subscription.CatchUp(new DateOnly(2027, 2, 15), NewPlan(), 70).ShouldBe(0);

        subscription.Charges.Select(c => c.PeriodStart).ShouldBe([Day1, new DateOnly(2027, 1, 1), new DateOnly(2027, 2, 1)]);
        subscription.Charges[^1].Amount.ShouldBe(Money.Try(2500m));
        subscription.PeriodEnd.ShouldBe(new DateOnly(2027, 2, 28));
    }

    [Fact]
    public void A_trial_that_ended_rolls_into_the_first_period_the_next_day()
    {
        var subscription = Subscription.Start(School, NewPlan(), Day1, 14, 0).Value;

        subscription.CatchUp(new DateOnly(2026, 12, 15), NewPlan(), 5).ShouldBe(1);

        subscription.Phase.ShouldBe(SubscriptionPhase.Active);
        subscription.PeriodStart.ShouldBe(new DateOnly(2026, 12, 15));
    }

    [Fact]
    public void Without_auto_renewal_the_ended_period_warns_then_turns_read_only()
    {
        var subscription = Paid();
        subscription.RecordPayment(subscription.Charges[0].Id, Money.Try(1500m), Day1, SubscriptionPaymentMethod.Cash, null, null);
        subscription.SetAutoRenew(false);

        subscription.CatchUp(new DateOnly(2027, 1, 5), NewPlan(), 10).ShouldBe(0);
        subscription.AccessOn(new DateOnly(2027, 1, 7), Grace).ShouldBe(
            new SubscriptionAccessState(SubscriptionAccess.Warning, SubscriptionAccessReason.Expired, new DateOnly(2026, 12, 31), new DateOnly(2027, 1, 8)));
        subscription.AccessOn(new DateOnly(2027, 1, 8), Grace).Access.ShouldBe(SubscriptionAccess.ReadOnly);
    }

    [Fact]
    public void A_cancelled_trial_is_never_charged()
    {
        var subscription = Subscription.Start(School, NewPlan(), Day1, 14, 0).Value;
        subscription.Cancel(Day1).IsSuccess.ShouldBeTrue();

        subscription.CatchUp(new DateOnly(2027, 1, 1), NewPlan(), 10).ShouldBe(0);

        subscription.Status.ShouldBe(SubscriptionStatus.Cancelled);
        subscription.Charges.ShouldBeEmpty();
        subscription.AccessOn(new DateOnly(2027, 1, 1), Grace).Access.ShouldBe(SubscriptionAccess.ReadOnly);
        subscription.Reactivate().IsSuccess.ShouldBeTrue();
        subscription.Status.ShouldBe(SubscriptionStatus.Trialing);
    }

    [Fact]
    public void Suspension_wins_and_resuming_late_starts_a_new_period_today()
    {
        var subscription = Paid();
        subscription.RecordPayment(subscription.Charges[0].Id, Money.Try(1500m), Day1, SubscriptionPaymentMethod.Cash, null, null);
        subscription.Suspend(Now, "ödeme yok").IsSuccess.ShouldBeTrue();

        subscription.Status.ShouldBe(SubscriptionStatus.Suspended);
        subscription.AccessOn(Day1, Grace).Access.ShouldBe(SubscriptionAccess.Suspended);
        subscription.CatchUp(new DateOnly(2027, 3, 1), NewPlan(), 10).ShouldBe(0);
        subscription.Renew(Day1, NewPlan(), 10).Error.ShouldBe(SubscriptionErrors.Suspended);

        subscription.Resume(new DateOnly(2027, 3, 10), NewPlan(), 10).IsSuccess.ShouldBeTrue();

        subscription.Charges.Count.ShouldBe(2);
        subscription.PeriodStart.ShouldBe(new DateOnly(2027, 3, 10));
        subscription.SuspensionReason.ShouldBeNull();
    }

    [Fact]
    public void Custom_limits_replace_the_plans_as_a_whole()
    {
        var plan = NewPlan();
        var subscription = Paid(plan);

        subscription.EffectiveLimits(plan).ShouldBe(plan.Limits);
        subscription.SetCustomLimits(PlanLimits.Create(500, null, null, null).Value);

        subscription.EffectiveLimits(plan).ShouldBe(PlanLimits.Create(500, null, null, null).Value);
    }

    [Fact]
    public void An_archived_plan_cannot_be_started_or_moved_to()
    {
        var archived = NewPlan();
        archived.Archive();

        Subscription.Start(School, archived, Day1, 0, 0).Error.ShouldBe(PlanErrors.Archived);
        Paid().ChangePlan(archived).Error.ShouldBe(PlanErrors.Archived);
    }

    [Fact]
    public void The_trial_end_moves_only_during_the_trial_and_not_into_the_past()
    {
        var subscription = Subscription.Start(School, NewPlan(), Day1, 14, 0).Value;

        subscription.SetTrialEnd(new DateOnly(2026, 11, 30), Day1).Error.ShouldBe(SubscriptionErrors.DateInPast);
        subscription.SetTrialEnd(new DateOnly(2027, 1, 31), Day1).IsSuccess.ShouldBeTrue();
        Paid().SetTrialEnd(new DateOnly(2027, 1, 31), Day1).Error.ShouldBe(SubscriptionErrors.NotTrialing);
    }

    [Theory]
    [InlineData("2027-01-31", "2027-02-27", "2027-02-28", "2027-03-30")]
    [InlineData("2027-01-30", "2027-02-27", "2027-02-28", "2027-03-29")]
    [InlineData("2027-01-15", "2027-02-14", "2027-02-15", "2027-03-14")]
    public void Monthly_periods_keep_the_day_of_the_first_period(string start, string firstEnd, string secondStart, string secondEnd)
    {
        var first = DateOnly.Parse(start, System.Globalization.CultureInfo.InvariantCulture);
        var subscription = Subscription.Start(School, NewPlan(), first, 0, 10).Value;

        subscription.CatchUp(DateOnly.Parse(secondStart, System.Globalization.CultureInfo.InvariantCulture), NewPlan(), 10).ShouldBe(1);

        subscription.Charges[0].PeriodEnd.ShouldBe(DateOnly.Parse(firstEnd, System.Globalization.CultureInfo.InvariantCulture));
        subscription.Charges[1].PeriodStart.ShouldBe(DateOnly.Parse(secondStart, System.Globalization.CultureInfo.InvariantCulture));
        subscription.Charges[1].PeriodEnd.ShouldBe(DateOnly.Parse(secondEnd, System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public void A_yearly_period_from_the_29th_of_february_keeps_the_anchor()
    {
        var subscription = Subscription.Start(School, NewPlan(BillingPeriod.Yearly, 0), new DateOnly(2028, 2, 29), 0, 10).Value;

        subscription.PeriodEnd.ShouldBe(new DateOnly(2029, 2, 27));
    }

    [Fact]
    public void A_cancelled_subscription_is_not_renewed_by_hand()
    {
        var subscription = Paid();
        subscription.Cancel(Day1);

        subscription.Renew(Day1, NewPlan(), 10).Error.ShouldBe(SubscriptionErrors.AlreadyCancelled);
    }

    [Fact]
    public void Renewing_during_the_trial_starts_the_first_period_today_and_renewing_again_queues_the_next()
    {
        var subscription = Subscription.Start(School, NewPlan(), Day1, 14, 0).Value;

        subscription.Renew(new DateOnly(2026, 12, 5), NewPlan(), 10).IsSuccess.ShouldBeTrue();
        subscription.TrialEndsOn.ShouldBe(new DateOnly(2026, 12, 4));
        subscription.PeriodStart.ShouldBe(new DateOnly(2026, 12, 5));

        subscription.Renew(new DateOnly(2026, 12, 6), NewPlan(), 10).IsSuccess.ShouldBeTrue();
        subscription.PeriodStart.ShouldBe(new DateOnly(2027, 1, 5));
    }

    [Fact]
    public void Every_change_raises_the_revision_so_the_root_row_guards_it()
    {
        var subscription = Paid();
        var before = subscription.Revision;

        subscription.RecordPayment(subscription.Charges[0].Id, Money.Try(1m), Day1, SubscriptionPaymentMethod.Cash, null, null);

        subscription.Revision.ShouldBeGreaterThan(before);
    }
}
