import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject } from '@angular/core';
import { NavigationEnd, Router, RouterLink } from '@angular/router';
import { LucideTriangleAlert } from '@lucide/angular';
import { filter } from 'rxjs';

import { LimitUsageDto } from '../api/models';
import { AuthService } from '../core/auth/auth.service';
import { formatDate, formatNumber } from '../core/format/format';
import { interpolate, ui } from '../core/i18n/tr';
import { SubscriptionStatusService } from '../core/subscription/subscription-status.service';

/**
 * S-06 (DEC-723): the subscription banner above the page for the School Admin and the coach: a warning (with the day
 * the account turns read-only), the read-only state, and limits that are near or reached. Reloaded on every navigation.
 * The read-only and suspended states are alerts; the rest is a polite status.
 */
@Component({
  selector: 'app-subscription-banner',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, LucideTriangleAlert],
  template: `
    @if (blocked(); as message) {
      <div
        role="alert"
        class="mb-4 flex flex-wrap items-start gap-2 rounded-xl border border-destructive/30 bg-destructive/10 p-3 text-sm text-destructive"
        data-testid="subscription-banner"
      >
        <svg lucideTriangleAlert class="mt-0.5 size-4 shrink-0" aria-hidden="true"></svg>
        <p class="min-w-0 flex-1">{{ message }}</p>
        @if (isAdmin()) {
          <a
            routerLink="/settings/subscription"
            class="font-semibold underline underline-offset-4"
            >{{ text.details }}</a
          >
        }
      </div>
    }
    <div role="status">
      @if (notices().length > 0) {
        <div
          class="mb-4 flex flex-wrap items-start gap-2 rounded-xl border border-warning/30 bg-warning/10 p-3 text-sm text-warning"
          data-testid="subscription-notice"
        >
          <svg lucideTriangleAlert class="mt-0.5 size-4 shrink-0" aria-hidden="true"></svg>
          <ul class="min-w-0 flex-1 space-y-1">
            @for (notice of notices(); track $index) {
              <li>{{ notice }}</li>
            }
          </ul>
          @if (isAdmin()) {
            <a
              routerLink="/settings/subscription"
              class="font-semibold underline underline-offset-4"
              >{{ text.details }}</a
            >
          }
        </div>
      }
    </div>
  `,
})
export class SubscriptionBannerComponent {
  private readonly auth = inject(AuthService);
  private readonly service = inject(SubscriptionStatusService);

  protected readonly text = ui.subscription.banner;
  protected readonly isAdmin = computed(() => this.auth.role() === 'SchoolAdmin');

  /** Read-only or suspended: the school cannot change anything. */
  protected readonly blocked = computed(() => {
    const status = this.service.status();
    if (!status?.hasSubscription) return null;
    switch (status.access.access) {
      case 'ReadOnly':
        return this.text.readOnly;
      case 'Suspended':
        return this.text.suspended;
      default:
        return null;
    }
  });

  /** The grace-period warning and the limit alerts. */
  protected readonly notices = computed(() => {
    const status = this.service.status();
    if (!status?.hasSubscription) return [];
    const notices: string[] = [];
    if (status.access.access === 'Warning') {
      const reason = status.access.reason;
      const lead =
        reason === 'Overdue' || reason === 'Expired' || reason === 'Trial'
          ? this.text[reason]
          : this.text.Overdue;
      notices.push(
        status.access.readOnlyFrom
          ? `${lead} ${interpolate(this.text.readOnlyFrom, { date: formatDate(status.access.readOnlyFrom) })}`
          : lead,
      );
    }
    for (const alert of status.limitAlerts) {
      if (alert.level !== 'Ok') notices.push(this.limit(alert));
    }
    return notices;
  });

  constructor() {
    void this.service.refresh();
    const subscription = inject(Router)
      .events.pipe(filter((event) => event instanceof NavigationEnd))
      .subscribe(() => void this.service.refresh());
    inject(DestroyRef).onDestroy(() => subscription.unsubscribe());
  }

  private limit(alert: LimitUsageDto): string {
    return interpolate(alert.level === 'Reached' ? this.text.limitReached : this.text.limitNear, {
      kind: ui.subscription.kinds[alert.kind],
      used: formatNumber(Number(alert.used)),
      limit: alert.limit === null ? ui.plans.unlimited : formatNumber(Number(alert.limit)),
    });
  }
}
