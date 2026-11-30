import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

import {
  LimitUsageDto,
  PlanLimitsDto,
  SubscriptionAccess,
  SubscriptionChargeDto,
  SubscriptionDto,
  SubscriptionPaymentDto,
  SubscriptionStatus,
  UsageLevel,
} from '../../api/models';
import { formatDate, formatNumber } from '../../core/format/format';
import { interpolate, ui } from '../../core/i18n/tr';
import { displayMoney } from '../../core/money/money';

/**
 * S-06: the parts of a school's subscription that both the Platform Admin (school detail) and the School Admin
 * (read-only page, DEC-723) show: the overview with the usage against the limits, and the charges with their payments.
 */

export function statusBadge(status: SubscriptionStatus | string): string {
  switch (status) {
    case 'Active':
      return 'badge-success';
    case 'Trialing':
      return 'badge-info';
    case 'Suspended':
      return 'badge-danger';
    default:
      return 'badge-muted';
  }
}

export function accessBadge(access: SubscriptionAccess | string): string {
  switch (access) {
    case 'Full':
      return 'badge-success';
    case 'Warning':
      return 'badge-warning';
    default:
      return 'badge-danger';
  }
}

export function usageBadge(level: UsageLevel | string): string {
  switch (level) {
    case 'Near':
      return 'badge-warning';
    case 'Reached':
      return 'badge-danger';
    default:
      return 'badge-muted';
  }
}

/** "12 / 50" or "12 / sınırsız". */
export function usageText(used: number | string, limit: number | string | null): string {
  const text = ui.subscription;
  return limit === null || limit === undefined
    ? interpolate(text.usageUnlimited, { used: formatNumber(Number(used)) })
    : interpolate(text.usageOf, {
        used: formatNumber(Number(used)),
        limit: formatNumber(Number(limit)),
      });
}

/** "01.11.2026 – 30.11.2026". */
export function periodText(start: string | null, end: string | null): string {
  return start && end
    ? interpolate(ui.subscription.periodRange, { start: formatDate(start), end: formatDate(end) })
    : ui.subscription.noPeriod;
}

/** Limits on one line: "Öğrenci 200 · Antrenör sınırsız · …". */
export function limitsText(limits: PlanLimitsDto): string {
  const names = ui.plans.limitNames;
  return (['students', 'coaches', 'groups', 'storageMb'] as const)
    .map((key) => {
      const value = limits[key];
      return `${names[key]} ${value === null ? ui.plans.unlimited : formatNumber(Number(value))}`;
    })
    .join(' · ');
}

/** Usage bars against the limits; a level badge says what the colour shows (WCAG 1.4.1). */
@Component({
  selector: 'app-subscription-usage',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <ul class="grid gap-3 sm:grid-cols-2" [attr.aria-label]="text.usageCaption">
      @for (item of usage(); track item.kind) {
        <li class="rounded-lg border border-border p-3" [attr.data-testid]="'usage-' + item.kind">
          <div class="flex items-center justify-between gap-2 text-sm">
            <span class="font-medium" [id]="idPrefix() + '-usage-' + item.kind">{{
              text.kinds[item.kind]
            }}</span>
            <span class="font-mono text-xs">{{ amount(item) }}</span>
          </div>
          @if (item.limit !== null) {
            <progress
              class="capacity-bar mt-2 h-2 w-full"
              [class.capacity-full]="item.level !== 'Ok'"
              [max]="max(item)"
              [value]="value(item)"
              [attr.aria-labelledby]="idPrefix() + '-usage-' + item.kind"
              [attr.aria-valuetext]="amount(item)"
            ></progress>
          }
          @if (item.level !== 'Ok') {
            <span class="badge mt-2" [class]="badge(item.level)">{{
              text.levels[item.level]
            }}</span>
          }
        </li>
      }
    </ul>
  `,
})
export class SubscriptionUsageComponent {
  readonly usage = input.required<LimitUsageDto[]>();
  /** Keeps element ids unique when the component appears more than once. */
  readonly idPrefix = input('sub');

  protected readonly text = ui.subscription;
  protected readonly badge = usageBadge;

  protected amount(item: LimitUsageDto): string {
    return usageText(item.used, item.limit);
  }

  protected max(item: LimitUsageDto): number {
    return Math.max(1, Number(item.limit));
  }

  protected value(item: LimitUsageDto): number {
    return Math.min(Number(item.used), this.max(item));
  }
}

/** The subscription at a glance: plan, status, access, period, prices and usage. */
@Component({
  selector: 'app-subscription-overview',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [SubscriptionUsageComponent],
  template: `
    @let s = subscription();
    <div class="flex flex-wrap items-center gap-2">
      <span class="text-base font-semibold" data-testid="subscription-plan">{{ s.planName }}</span>
      <span class="badge" [class]="statusClass(s.status)" data-testid="subscription-status">{{
        text.statuses[s.status]
      }}</span>
      <span
        class="badge"
        [class]="accessClass(s.access.access)"
        data-testid="subscription-access"
        >{{ text.accesses[s.access.access] }}</span
      >
    </div>
    <dl class="mt-4 grid gap-x-6 gap-y-3 text-sm sm:grid-cols-2 lg:grid-cols-3">
      <div>
        <dt class="text-xs text-muted-foreground">{{ text.period }}</dt>
        <dd class="font-medium">{{ period(s) }}</dd>
      </div>
      @if (s.trialEndsOn) {
        <div>
          <dt class="text-xs text-muted-foreground">{{ text.trialEnds }}</dt>
          <dd class="font-medium">{{ date(s.trialEndsOn) }}</dd>
        </div>
      }
      <div>
        <dt class="text-xs text-muted-foreground">{{ text.nextPrice }}</dt>
        <dd class="font-mono font-medium">{{ money(s.nextPeriodPrice) }}</dd>
      </div>
      <div>
        <dt class="text-xs text-muted-foreground">{{ text.openBalance }}</dt>
        <dd class="font-mono font-medium" data-testid="subscription-balance">
          {{ money(s.openBalance) }}
        </dd>
      </div>
      <div>
        <dt class="text-xs text-muted-foreground">{{ text.activeStudents }}</dt>
        <dd class="font-mono font-medium">{{ count(s.activeStudents) }}</dd>
      </div>
      <div>
        <dt class="text-xs text-muted-foreground">{{ text.autoRenew }}</dt>
        <dd class="font-medium">{{ s.autoRenew ? text.yes : text.no }}</dd>
      </div>
      @if (s.access.access !== 'Full') {
        <div>
          <dt class="text-xs text-muted-foreground">{{ text.access }}</dt>
          <dd class="font-medium">{{ text.reasons[s.access.reason] }}</dd>
        </div>
      }
      @if (s.access.readOnlyFrom && s.access.access === 'Warning') {
        <div>
          <dt class="text-xs text-muted-foreground">{{ text.readOnlyFrom }}</dt>
          <dd class="font-medium">{{ date(s.access.readOnlyFrom) }}</dd>
        </div>
      }
      @if (s.customPrice) {
        <div>
          <dt class="text-xs text-muted-foreground">{{ text.customPrice }}</dt>
          <dd class="font-mono font-medium">{{ money(s.customPrice) }}</dd>
        </div>
      }
      @if (s.customLimits) {
        <div class="sm:col-span-2">
          <dt class="text-xs text-muted-foreground">{{ text.customLimits }}</dt>
          <dd class="font-medium">{{ limits(s.customLimits) }}</dd>
        </div>
      }
      @if (s.cancelledOn) {
        <div>
          <dt class="text-xs text-muted-foreground">{{ text.cancelledOn }}</dt>
          <dd class="font-medium">{{ date(s.cancelledOn) }}</dd>
        </div>
      }
      @if (s.suspensionReason) {
        <div class="sm:col-span-2">
          <dt class="text-xs text-muted-foreground">{{ text.suspension }}</dt>
          <dd class="font-medium break-words">{{ s.suspensionReason }}</dd>
        </div>
      }
    </dl>
    <h3 class="mt-5 mb-2 text-sm font-semibold">{{ text.usage }}</h3>
    <app-subscription-usage [usage]="s.usage" [idPrefix]="idPrefix()" />
  `,
})
export class SubscriptionOverviewComponent {
  readonly subscription = input.required<SubscriptionDto>();
  readonly idPrefix = input('sub');

  protected readonly text = ui.subscription;
  protected readonly statusClass = statusBadge;
  protected readonly accessClass = accessBadge;
  protected readonly date = formatDate;
  protected readonly money = displayMoney;
  protected readonly limits = limitsText;

  protected period(s: SubscriptionDto): string {
    return periodText(s.periodStart, s.periodEnd);
  }

  protected count(value: number | string): string {
    return formatNumber(Number(value));
  }
}

/** Charges with their payments; the Platform Admin's copy has actions, the School Admin's is read-only. */
@Component({
  selector: 'app-subscription-charges',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (charges().length === 0) {
      <p class="text-sm text-muted-foreground">{{ text.chargesEmpty }}</p>
    } @else {
      <div class="table-shell" tabindex="0" role="region" [attr.aria-labelledby]="captionId()">
        <table class="data-table min-w-[48rem]">
          <caption [id]="captionId()" class="sr-only">
            {{
              text.chargesCaption
            }}
          </caption>
          <thead>
            <tr>
              <th scope="col">{{ text.chargePeriod }}</th>
              <th scope="col">{{ text.dueOn }}</th>
              <th scope="col">{{ text.amount }}</th>
              <th scope="col">{{ text.paid }}</th>
              <th scope="col">{{ text.balance }}</th>
              <th scope="col">{{ text.state }}</th>
              @if (editable()) {
                <th scope="col">
                  <span class="sr-only">{{ actionsLabel }}</span>
                </th>
              }
            </tr>
          </thead>
          <tbody>
            @for (charge of charges(); track charge.id) {
              <tr [attr.data-testid]="'charge-' + charge.periodStart">
                <th scope="row">
                  {{ period(charge) }}
                  <span class="block text-xs font-normal text-muted-foreground"
                    >{{ charge.planName }} · {{ text.students }}
                    {{ count(charge.activeStudents) }}</span
                  >
                  @if (charge.voidReason) {
                    <span class="block text-xs font-normal break-words text-muted-foreground">{{
                      voidReason(charge.voidReason)
                    }}</span>
                  }
                  @if (charge.payments.length > 0) {
                    <ul
                      class="mt-2 space-y-1 text-xs font-normal"
                      [attr.aria-label]="text.payments"
                    >
                      @for (payment of charge.payments; track payment.id) {
                        <li class="break-words">
                          {{ paymentLine(payment) }}
                          @if (payment.reference) {
                            <span class="block text-muted-foreground">{{
                              reference(payment.reference)
                            }}</span>
                          }
                          @if (payment.note) {
                            <span class="block text-muted-foreground">{{
                              note(payment.note)
                            }}</span>
                          }
                          @if (payment.voidReason) {
                            <span class="block text-muted-foreground">
                              <span class="badge badge-muted">{{ text.voidedState }}</span>
                              {{ voidReason(payment.voidReason) }}
                            </span>
                          }
                          @if (editable() && !payment.voidedAt) {
                            <button
                              type="button"
                              class="btn btn-ghost btn-sm mt-1"
                              [disabled]="busy()"
                              [attr.aria-label]="voidPaymentAria(payment)"
                              (click)="voidPayment.emit({ charge, payment })"
                            >
                              {{ voidPaymentLabel }}
                            </button>
                          }
                        </li>
                      }
                    </ul>
                  }
                </th>
                <td>{{ date(charge.dueOn) }}</td>
                <td class="font-mono">{{ money(charge.amount) }}</td>
                <td class="font-mono">{{ money(charge.paid) }}</td>
                <td class="font-mono">{{ money(charge.balance) }}</td>
                <td>
                  <span class="badge" [class]="stateClass(charge)">{{ state(charge) }}</span>
                </td>
                @if (editable()) {
                  <td>
                    @if (!charge.voidedAt) {
                      <div class="flex flex-wrap justify-end gap-1">
                        @if (!charge.isPaid) {
                          <button
                            type="button"
                            class="btn btn-secondary btn-sm"
                            [disabled]="busy()"
                            [attr.aria-label]="paymentAria(charge)"
                            (click)="recordPayment.emit(charge)"
                          >
                            {{ recordPaymentLabel }}
                          </button>
                        }
                        <!-- The API refuses to void a charge with payments (Subscription.ChargeHasPayments). -->
                        @if (!hasPayments(charge)) {
                          <button
                            type="button"
                            class="btn btn-ghost btn-sm"
                            [disabled]="busy()"
                            [attr.aria-label]="voidAria(charge)"
                            (click)="voidCharge.emit(charge)"
                          >
                            {{ voidChargeLabel }}
                          </button>
                        }
                      </div>
                    }
                  </td>
                }
              </tr>
            }
          </tbody>
        </table>
      </div>
    }
  `,
})
export class SubscriptionChargesComponent {
  readonly charges = input.required<SubscriptionChargeDto[]>();
  readonly editable = input(false);
  readonly busy = input(false);
  readonly captionId = input('charges-caption');
  readonly recordPayment = output<SubscriptionChargeDto>();
  readonly voidCharge = output<SubscriptionChargeDto>();
  readonly voidPayment = output<{
    charge: SubscriptionChargeDto;
    payment: SubscriptionPaymentDto;
  }>();

  protected readonly text = ui.subscription;
  protected readonly actionsLabel = ui.table.actions;
  protected readonly recordPaymentLabel = ui.subscriptionAdmin.recordPayment;
  protected readonly voidChargeLabel = ui.subscriptionAdmin.voidCharge;
  protected readonly voidPaymentLabel = ui.subscriptionAdmin.voidPayment;
  protected readonly date = formatDate;
  protected readonly money = displayMoney;

  protected period(charge: SubscriptionChargeDto): string {
    return periodText(charge.periodStart, charge.periodEnd);
  }

  protected count(value: number | string): string {
    return formatNumber(Number(value));
  }

  protected state(charge: SubscriptionChargeDto): string {
    if (charge.voidedAt) return this.text.voidedState;
    if (charge.isPaid) return this.text.paidState;
    return charge.isOverdue ? this.text.overdueState : this.text.openState;
  }

  protected stateClass(charge: SubscriptionChargeDto): string {
    if (charge.voidedAt) return 'badge-muted';
    if (charge.isPaid) return 'badge-success';
    return charge.isOverdue ? 'badge-danger' : 'badge-warning';
  }

  protected voidReason(reason: string): string {
    return interpolate(this.text.voidReason, { reason });
  }

  protected reference(reference: string): string {
    return interpolate(this.text.reference, { reference });
  }

  protected note(note: string): string {
    return interpolate(this.text.note, { note });
  }

  protected paymentLine(payment: SubscriptionPaymentDto): string {
    return interpolate(this.text.paymentLine, {
      date: formatDate(payment.paidOn),
      amount: displayMoney(payment.amount),
      method: this.text.methods[payment.method],
    });
  }

  protected paymentAria(charge: SubscriptionChargeDto): string {
    return interpolate(ui.subscriptionAdmin.recordPaymentFor, { period: this.period(charge) });
  }

  protected voidAria(charge: SubscriptionChargeDto): string {
    return interpolate(ui.subscriptionAdmin.voidChargeFor, { period: this.period(charge) });
  }

  protected voidPaymentAria(payment: SubscriptionChargeDto['payments'][number]): string {
    return interpolate(ui.subscriptionAdmin.voidPaymentFor, {
      payment: `${this.date(payment.paidOn)} ${this.money(payment.amount)}`,
    });
  }

  protected hasPayments(charge: SubscriptionChargeDto): boolean {
    return charge.payments.some((p) => !p.voidedAt);
  }
}
