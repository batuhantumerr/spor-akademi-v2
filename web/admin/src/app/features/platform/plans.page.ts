import { Dialog } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import {
  LucideArchive,
  LucideArchiveRestore,
  LucidePackage,
  LucidePencil,
  LucidePlus,
} from '@lucide/angular';
import { firstValueFrom } from 'rxjs';

import { Api } from '../../api/api';
import {
  apiV1PlatformPlansGet,
  apiV1PlatformPlansIdArchivePost,
  apiV1PlatformPlansIdRestorePost,
} from '../../api/functions';
import { PlanDto } from '../../api/models';
import { formatNumber } from '../../core/format/format';
import { problemMessage, toProblem } from '../../core/api/problem';
import { interpolate, ui } from '../../core/i18n/tr';
import { displayMoney } from '../../core/money/money';
import { ConfirmService } from '../../shared/ui/confirm-dialog.component';
import { PageHeaderComponent } from '../../shared/ui/page-header.component';
import { ToastService } from '../../shared/ui/toast.service';
import { limitsText } from '../subscription/subscription-view';
import { PLAN_FORM_TITLE_ID, PlanFormDialog } from './plan-form.dialog';

/** S-06 (DEC-712): the Platform Admin's SaaS plans; a plan is archived, never deleted. */
@Component({
  selector: 'app-plans-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    PageHeaderComponent,
    LucideArchive,
    LucideArchiveRestore,
    LucidePackage,
    LucidePencil,
    LucidePlus,
  ],
  template: `
    <app-page-header [title]="text.title" [description]="text.description">
      <button type="button" class="btn btn-primary" [disabled]="busy()" (click)="openForm(null)">
        <svg lucidePlus></svg>{{ text.add }}
      </button>
    </app-page-header>

    @if (error(); as message) {
      <div
        role="alert"
        class="card mb-4 flex items-center justify-between gap-3 p-4 text-sm text-destructive"
      >
        <span>{{ message }}</span>
        <button type="button" class="btn btn-secondary btn-sm" (click)="load()">
          {{ common.retry }}
        </button>
      </div>
    }

    @if (plans() === null) {
      @if (!error()) {
        <p role="status" class="card p-6 text-sm text-muted-foreground">{{ common.loading }}</p>
      }
    } @else if (plans()!.length === 0) {
      <div class="card flex flex-col items-center gap-3 px-6 py-14 text-center">
        <div class="grid size-12 place-items-center rounded-2xl bg-primary/10 text-primary">
          <svg lucidePackage class="size-6"></svg>
        </div>
        <p class="text-sm text-muted-foreground">{{ text.empty }}</p>
      </div>
    } @else {
      <div class="table-shell" tabindex="0" role="region" aria-labelledby="plans-caption">
        <table class="data-table min-w-[56rem]">
          <caption id="plans-caption" class="sr-only">
            {{
              text.caption
            }}
          </caption>
          <thead>
            <tr>
              <th scope="col">{{ text.name }}</th>
              <th scope="col">{{ text.price }}</th>
              <th scope="col">{{ text.limits }}</th>
              <th scope="col">{{ text.features }}</th>
              <th scope="col">{{ text.status }}</th>
              <th scope="col">
                <span class="sr-only">{{ table.actions }}</span>
              </th>
            </tr>
          </thead>
          <tbody>
            @for (plan of plans(); track plan.id) {
              <tr [attr.data-testid]="'plan-' + plan.code">
                <th scope="row">
                  {{ plan.name }}
                  @if (plan.isDefault) {
                    <span class="badge badge-info ml-1">{{ text.default }}</span>
                  }
                  <span class="block font-mono text-xs font-normal text-muted-foreground">{{
                    plan.code
                  }}</span>
                  @if (plan.description) {
                    <span class="block text-xs font-normal break-words text-muted-foreground">{{
                      plan.description
                    }}</span>
                  }
                </th>
                <td>
                  <span class="block font-mono"
                    >{{ money(plan.basePrice) }} · {{ text.periods[plan.billingPeriod] }}</span
                  >
                  <ul class="mt-1 text-xs text-muted-foreground">
                    @for (tier of tiers(plan); track $index) {
                      <li>{{ tier }}</li>
                    }
                  </ul>
                  <span class="block text-xs text-muted-foreground">{{ trial(plan) }}</span>
                </td>
                <td class="text-xs">{{ limits(plan) }}</td>
                <td class="text-xs">{{ features(plan) }}</td>
                <td>
                  <span
                    class="badge"
                    [class.badge-success]="plan.status === 'Active'"
                    [class.badge-muted]="plan.status !== 'Active'"
                    >{{ text.statuses[plan.status] }}</span
                  >
                </td>
                <td>
                  <div class="flex justify-end gap-1">
                    <button
                      type="button"
                      class="btn btn-ghost btn-sm"
                      [disabled]="busy()"
                      [attr.aria-label]="label(text.editLabel, plan)"
                      (click)="openForm(plan)"
                    >
                      <svg lucidePencil></svg>{{ actions.edit }}
                    </button>
                    @if (plan.status === 'Active') {
                      <button
                        type="button"
                        class="btn btn-ghost btn-sm"
                        [disabled]="busy()"
                        [attr.aria-label]="label(text.archiveLabel, plan)"
                        (click)="archive(plan)"
                      >
                        <svg lucideArchive></svg>{{ text.archive }}
                      </button>
                    } @else {
                      <button
                        type="button"
                        class="btn btn-ghost btn-sm"
                        [disabled]="busy()"
                        [attr.aria-label]="label(text.restoreLabel, plan)"
                        (click)="restore(plan)"
                      >
                        <svg lucideArchiveRestore></svg>{{ text.restore }}
                      </button>
                    }
                  </div>
                </td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    }
  `,
})
export class PlansPage {
  private readonly api = inject(Api);
  private readonly dialog = inject(Dialog);
  private readonly toasts = inject(ToastService);
  private readonly confirmer = inject(ConfirmService);

  protected readonly text = ui.plans;
  protected readonly table = ui.table;
  protected readonly actions = ui.actions;
  protected readonly common = ui.common;
  protected readonly plans = signal<PlanDto[] | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly money = displayMoney;

  constructor() {
    void this.load();
  }

  async load(): Promise<void> {
    this.error.set(null);
    try {
      this.plans.set(await this.api.invoke(apiV1PlatformPlansGet));
    } catch (err) {
      this.error.set(problemMessage(toProblem(err)) || this.text.loadError);
    }
  }

  protected label(template: string, plan: PlanDto): string {
    return interpolate(template, { name: plan.name });
  }

  protected tiers(plan: PlanDto): string[] {
    return plan.tiers.map((tier) =>
      tier.upToStudents === null
        ? interpolate(this.text.tierSummaryLast, { price: displayMoney(tier.price) })
        : interpolate(this.text.tierSummary, {
            count: formatNumber(Number(tier.upToStudents)),
            price: displayMoney(tier.price),
          }),
    );
  }

  protected trial(plan: PlanDto): string {
    return interpolate(this.text.trialDaysShort, { days: formatNumber(Number(plan.trialDays)) });
  }

  protected limits(plan: PlanDto): string {
    return limitsText(plan.limits);
  }

  protected features(plan: PlanDto): string {
    return plan.features.length === 0
      ? this.text.noFeatures
      : plan.features.map((key) => ui.schoolFeatures.names[key] ?? key).join(', ');
  }

  protected async openForm(plan: PlanDto | null): Promise<void> {
    await this.exclusive(async () => {
      const ref = this.dialog.open<PlanDto, PlanDto | null>(PlanFormDialog, {
        data: plan,
        ariaLabelledBy: PLAN_FORM_TITLE_ID,
        backdropClass: ['bg-slate-900/60'],
      });
      if (await firstValueFrom(ref.closed)) {
        this.toasts.success(plan ? this.text.saved : this.text.created);
        // Making a plan the default takes the mark from another one: reload the whole list.
        await this.load();
      }
    });
  }

  protected async archive(plan: PlanDto): Promise<void> {
    await this.exclusive(async () => {
      const confirmed = await this.confirmer.confirm({
        title: this.text.archiveTitle,
        message: this.text.archiveText,
        confirmLabel: this.text.archive,
      });
      if (confirmed) {
        await this.run(
          () => this.api.invoke(apiV1PlatformPlansIdArchivePost, { id: plan.id }),
          this.text.archived,
        );
      }
    });
  }

  protected async restore(plan: PlanDto): Promise<void> {
    await this.exclusive(() =>
      this.run(
        () => this.api.invoke(apiV1PlatformPlansIdRestorePost, { id: plan.id }),
        this.text.restored,
      ),
    );
  }

  private async run(action: () => Promise<PlanDto>, success: string): Promise<void> {
    try {
      const saved = await action();
      this.plans.update((list) => list?.map((p) => (p.id === saved.id ? saved : p)) ?? null);
      this.toasts.success(success);
    } catch (err) {
      this.toasts.error(problemMessage(toProblem(err)));
    }
  }

  private async exclusive(work: () => Promise<void>): Promise<void> {
    if (this.busy()) {
      return;
    }
    this.busy.set(true);
    try {
      await work();
    } finally {
      this.busy.set(false);
    }
  }
}
