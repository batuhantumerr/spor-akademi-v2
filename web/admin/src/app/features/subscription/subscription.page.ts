import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';

import { Api } from '../../api/api';
import { apiV1SubscriptionGet } from '../../api/functions';
import { SubscriptionDto } from '../../api/models';
import { problemMessage, toProblem } from '../../core/api/problem';
import { ui } from '../../core/i18n/tr';
import { PageHeaderComponent } from '../../shared/ui/page-header.component';
import { SubscriptionChargesComponent, SubscriptionOverviewComponent } from './subscription-view';

/**
 * S-06 (DEC-723): the School Admin's read-only view of the school's subscription: plan, period, access, usage against
 * the limits, charges and payments. The school cannot pay here; the Platform Admin records payments.
 */
@Component({
  selector: 'app-subscription-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [PageHeaderComponent, SubscriptionOverviewComponent, SubscriptionChargesComponent],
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
    } @else if (loading()) {
      <p role="status" class="card p-6 text-sm text-muted-foreground">{{ common.loading }}</p>
    } @else if (subscription(); as s) {
      <section class="card p-4" aria-labelledby="subscription-overview-title">
        <h2 id="subscription-overview-title" class="sr-only">{{ text.title }}</h2>
        <app-subscription-overview [subscription]="s" idPrefix="school" />
      </section>
      <section class="card mt-4 p-4" aria-labelledby="subscription-charges-title">
        <h2 id="subscription-charges-title" class="mb-3 text-base font-semibold">
          {{ text.charges }}
        </h2>
        <app-subscription-charges [charges]="s.charges" captionId="school-charges-caption" />
      </section>
    } @else {
      <p class="card p-6 text-sm text-muted-foreground" data-testid="no-subscription">
        {{ text.none }}
      </p>
    }
  `,
})
export class SubscriptionPage {
  private readonly api = inject(Api);

  protected readonly text = ui.subscription;
  protected readonly common = ui.common;
  protected readonly subscription = signal<SubscriptionDto | null>(null);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);

  constructor() {
    void this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    try {
      this.subscription.set(await this.api.invoke(apiV1SubscriptionGet));
    } catch (err) {
      const problem = toProblem(err);
      if (problem.code === 'Subscription.NotFound') {
        this.subscription.set(null);
      } else {
        this.error.set(problemMessage(problem) || this.text.loadError);
      }
    } finally {
      this.loading.set(false);
    }
  }
}
