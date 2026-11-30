import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { LucideBuilding, LucideHandCoins, LucideReceipt, LucideTrendingUp } from '@lucide/angular';

import { Api } from '../../api/api';
import { apiV1PlatformSummaryGet } from '../../api/functions';
import { PlatformSummaryDto } from '../../api/models';
import { formatDate, formatNumber } from '../../core/format/format';
import { problemMessage, toProblem } from '../../core/api/problem';
import { interpolate, ui } from '../../core/i18n/tr';
import { displayMoney } from '../../core/money/money';
import { PageHeaderComponent } from '../../shared/ui/page-header.component';
import { StatCardComponent } from '../../shared/ui/stat-card.component';
import { accessBadge, statusBadge, usageBadge, usageText } from '../subscription/subscription-view';

/**
 * S-06 (DEC-722, DEC-730): the Platform Admin's dashboard: recurring revenue, receivables, schools by status and plan,
 * overdue charges, trials and periods ending within 30 days and limit alerts. Every school links to its detail page.
 */
@Component({
  selector: 'app-platform-summary-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, PageHeaderComponent, StatCardComponent],
  template: `
    <app-page-header [title]="text.title" [description]="text.description" />

    @if (error(); as message) {
      <div
        role="alert"
        class="card flex items-center justify-between gap-3 p-4 text-sm text-destructive"
      >
        <span>{{ message }}</span>
        <button type="button" class="btn btn-secondary btn-sm" (click)="load()">
          {{ common.retry }}
        </button>
      </div>
    } @else if (!summary()) {
      <p role="status" class="card p-6 text-sm text-muted-foreground">{{ common.loading }}</p>
    } @else {
      @let s = summary()!;
      <div class="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <app-stat-card
          [label]="text.mrr"
          [value]="money(s.monthlyRecurringRevenue)"
          [hint]="text.mrrHint"
          [icon]="icons.revenue"
          color="primary"
        />
        <app-stat-card
          [label]="text.openBalance"
          [value]="money(s.openBalance)"
          [icon]="icons.open"
          color="info"
        />
        <app-stat-card
          [label]="text.overdueBalance"
          [value]="money(s.overdueBalance)"
          [icon]="icons.overdue"
          [color]="s.overdue.length > 0 ? 'danger' : 'success'"
        />
        <app-stat-card
          [label]="text.schools"
          [value]="count(s.schools)"
          [hint]="subscribedHint()"
          [icon]="icons.schools"
          color="info"
        />
      </div>

      <section class="card mt-6 p-4" aria-labelledby="summary-overdue-title">
        <h2 id="summary-overdue-title" class="mb-3 text-base font-semibold">
          {{ text.overdueTitle }}
        </h2>
        @if (s.overdue.length === 0) {
          <p class="text-sm text-muted-foreground">{{ text.overdueEmpty }}</p>
        } @else {
          <div
            class="table-shell"
            tabindex="0"
            role="region"
            aria-labelledby="summary-overdue-title"
          >
            <table class="data-table min-w-[40rem]">
              <thead>
                <tr>
                  <th scope="col">{{ text.school }}</th>
                  <th scope="col">{{ text.periodStart }}</th>
                  <th scope="col">{{ text.dueOn }}</th>
                  <th scope="col">{{ text.daysLate }}</th>
                  <th scope="col">{{ text.balance }}</th>
                  <th scope="col">{{ text.access }}</th>
                </tr>
              </thead>
              <tbody>
                @for (row of s.overdue; track row.chargeId) {
                  <tr>
                    <th scope="row">
                      <a
                        class="text-primary underline-offset-4 hover:underline"
                        [routerLink]="link(row.schoolId)"
                        >{{ row.schoolName }}</a
                      >
                    </th>
                    <td>{{ date(row.periodStart) }}</td>
                    <td>{{ date(row.dueOn) }}</td>
                    <td class="font-mono">{{ days(row.daysLate) }}</td>
                    <td class="font-mono">{{ money(row.balance) }}</td>
                    <td>
                      <span class="badge" [class]="accessClass(row.access)">{{
                        sub.accesses[row.access]
                      }}</span>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        }
      </section>

      <div class="mt-6 grid gap-6 xl:grid-cols-2">
        <section class="card p-4" aria-labelledby="summary-upcoming-title">
          <h2 id="summary-upcoming-title" class="mb-3 text-base font-semibold">
            {{ text.upcomingTitle }}
          </h2>
          @if (s.upcoming.length === 0) {
            <p class="text-sm text-muted-foreground">{{ text.upcomingEmpty }}</p>
          } @else {
            <div
              class="table-shell"
              tabindex="0"
              role="region"
              aria-labelledby="summary-upcoming-title"
            >
              <table class="data-table min-w-[32rem]">
                <thead>
                  <tr>
                    <th scope="col">{{ text.school }}</th>
                    <th scope="col">{{ text.kind }}</th>
                    <th scope="col">{{ text.on }}</th>
                    <th scope="col">{{ text.autoRenew }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (row of s.upcoming; track row.schoolId + row.kind) {
                    <tr>
                      <th scope="row">
                        <a
                          class="text-primary underline-offset-4 hover:underline"
                          [routerLink]="link(row.schoolId)"
                          >{{ row.schoolName }}</a
                        >
                        <span class="block text-xs font-normal text-muted-foreground">{{
                          row.planName
                        }}</span>
                      </th>
                      <td>{{ text.kinds[row.kind] }}</td>
                      <td>{{ date(row.on) }}</td>
                      <td>{{ row.autoRenew ? sub.yes : sub.no }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          }
        </section>

        <section class="card p-4" aria-labelledby="summary-limits-title">
          <h2 id="summary-limits-title" class="mb-3 text-base font-semibold">
            {{ text.limitAlertsTitle }}
          </h2>
          @if (s.limitAlerts.length === 0) {
            <p class="text-sm text-muted-foreground">{{ text.limitAlertsEmpty }}</p>
          } @else {
            <div
              class="table-shell"
              tabindex="0"
              role="region"
              aria-labelledby="summary-limits-title"
            >
              <table class="data-table min-w-[32rem]">
                <thead>
                  <tr>
                    <th scope="col">{{ text.school }}</th>
                    <th scope="col">{{ text.limit }}</th>
                    <th scope="col">{{ text.usage }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (row of s.limitAlerts; track row.schoolId + row.kind) {
                    <tr>
                      <th scope="row">
                        <a
                          class="text-primary underline-offset-4 hover:underline"
                          [routerLink]="link(row.schoolId)"
                          >{{ row.schoolName }}</a
                        >
                      </th>
                      <td>{{ sub.kinds[row.kind] }}</td>
                      <td>
                        <span class="font-mono">{{ usage(row.used, row.limit) }}</span>
                        <span class="badge ml-2" [class]="usageClass(row.level)">{{
                          sub.levels[row.level]
                        }}</span>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          }
        </section>

        <section class="card p-4" aria-labelledby="summary-plans-title">
          <h2 id="summary-plans-title" class="mb-3 text-base font-semibold">
            {{ text.byPlanTitle }}
          </h2>
          @if (s.byPlan.length === 0) {
            <p class="text-sm text-muted-foreground">{{ text.byPlanEmpty }}</p>
          } @else {
            <ul class="divide-y divide-border/60 text-sm">
              @for (row of s.byPlan; track row.planId) {
                <li class="flex items-center justify-between gap-3 py-2">
                  <span>{{ row.planName }}</span>
                  <span class="font-mono">{{ count(row.schools) }}</span>
                </li>
              }
            </ul>
          }
        </section>

        <section class="card p-4" aria-labelledby="summary-status-title">
          <h2 id="summary-status-title" class="mb-3 text-base font-semibold">
            {{ text.byStatusTitle }}
          </h2>
          <ul class="divide-y divide-border/60 text-sm">
            @for (row of s.byStatus; track row.status) {
              <li class="flex items-center justify-between gap-3 py-2">
                <span class="badge" [class]="statusClass(row.status)">{{
                  statusName(row.status)
                }}</span>
                <span class="font-mono">{{ count(row.schools) }}</span>
              </li>
            }
          </ul>
        </section>
      </div>
    }
  `,
})
export class PlatformSummaryPage {
  private readonly api = inject(Api);

  protected readonly text = ui.platformSummary;
  protected readonly sub = ui.subscription;
  protected readonly common = ui.common;
  protected readonly summary = signal<PlatformSummaryDto | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly icons = {
    revenue: LucideTrendingUp,
    open: LucideHandCoins,
    overdue: LucideReceipt,
    schools: LucideBuilding,
  };
  protected readonly money = displayMoney;
  protected readonly date = formatDate;
  protected readonly accessClass = accessBadge;
  protected readonly usageClass = usageBadge;
  protected readonly usage = usageText;
  protected readonly subscribedHint = computed(() => {
    const s = this.summary();
    if (!s) return '';
    const none = s.byStatus.find((row) => row.status === 'None');
    return interpolate(this.text.schoolsHint, {
      count: formatNumber(Number(s.schools) - Number(none?.schools ?? 0)),
    });
  });

  constructor() {
    void this.load();
  }

  async load(): Promise<void> {
    this.error.set(null);
    try {
      this.summary.set(await this.api.invoke(apiV1PlatformSummaryGet));
    } catch (err) {
      this.error.set(problemMessage(toProblem(err)) || this.text.loadError);
    }
  }

  protected link(schoolId: string): string[] {
    return ['/platform/schools', schoolId];
  }

  protected count(value: number | string): string {
    return formatNumber(Number(value));
  }

  protected days(value: number | string): string {
    return interpolate(this.text.daysLateValue, { days: formatNumber(Number(value)) });
  }

  protected statusName(status: string): string {
    return status === 'None' ? this.text.noSubscription : (this.sub.statuses[status] ?? status);
  }

  protected statusClass(status: string): string {
    return status === 'None' ? 'badge-muted' : statusBadge(status);
  }
}
