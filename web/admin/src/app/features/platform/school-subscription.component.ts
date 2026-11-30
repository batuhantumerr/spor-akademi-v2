import { Dialog } from '@angular/cdk/dialog';
import { ComponentType } from '@angular/cdk/portal';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  signal,
  untracked,
} from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';

import { Api } from '../../api/api';
import {
  apiV1PlatformPlansGet,
  apiV1PlatformSchoolsIdSubscriptionCancelPost,
  apiV1PlatformSchoolsIdSubscriptionChargesChargeIdVoidPost,
  apiV1PlatformSchoolsIdSubscriptionGet,
  apiV1PlatformSchoolsIdSubscriptionPaymentsPaymentIdVoidPost,
  apiV1PlatformSchoolsIdSubscriptionPost,
  apiV1PlatformSchoolsIdSubscriptionReactivatePost,
  apiV1PlatformSchoolsIdSubscriptionRenewPost,
  apiV1PlatformSchoolsIdSubscriptionResumePost,
  apiV1PlatformSchoolsIdSubscriptionSuspendPost,
} from '../../api/functions';
import {
  PlanDto,
  SubscriptionChargeDto,
  SubscriptionDto,
  SubscriptionPaymentDto,
} from '../../api/models';
import { problemMessage, toProblem } from '../../core/api/problem';
import { formatDate } from '../../core/format/format';
import { errorMessages, interpolate, ui } from '../../core/i18n/tr';
import { displayMoney } from '../../core/money/money';
import { ConfirmService } from '../../shared/ui/confirm-dialog.component';
import { ToastService } from '../../shared/ui/toast.service';
import {
  SubscriptionChargesComponent,
  SubscriptionOverviewComponent,
  periodText,
} from '../subscription/subscription-view';
import {
  ChangePlanData,
  ChangePlanDialog,
  ReasonData,
  ReasonDialog,
  RecordPaymentData,
  RecordSubscriptionPaymentDialog,
  SUBSCRIPTION_DIALOG_TITLE_ID,
  SubscriptionData,
  SubscriptionSettingsDialog,
  TrialEndDialog,
} from './subscription-dialogs';

/**
 * S-06: the "Abonelik" section of a school's detail page (Platform Admin). Without a subscription it offers to start
 * one; otherwise it shows the subscription with its actions and the charges with their payments (DEC-714, DEC-720).
 */
@Component({
  selector: 'app-school-subscription',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    RouterLink,
    SubscriptionOverviewComponent,
    SubscriptionChargesComponent,
  ],
  template: `
    <section class="card mb-4 p-4" aria-labelledby="subscription-title">
      <h2 id="subscription-title" class="mb-3 text-base font-semibold">{{ text.title }}</h2>

      @if (loadError(); as message) {
        <div role="alert" class="flex items-center justify-between gap-3 text-sm text-destructive">
          <span>{{ message }}</span>
          <button type="button" class="btn btn-secondary btn-sm" (click)="load()">
            {{ common.retry }}
          </button>
        </div>
      } @else if (loading()) {
        <p role="status" class="text-sm text-muted-foreground">{{ common.loading }}</p>
      } @else if (subscription(); as s) {
        <app-subscription-overview [subscription]="s" idPrefix="platform" />

        <div
          class="mt-4 flex flex-wrap gap-2 border-t border-border/60 pt-4"
          role="group"
          [attr.aria-label]="text.actions"
        >
          <button
            type="button"
            class="btn btn-secondary btn-sm"
            [disabled]="busy() || activePlans().length === 0"
            (click)="changePlan(s)"
          >
            {{ text.changePlan }}
          </button>
          <button
            type="button"
            class="btn btn-secondary btn-sm"
            [disabled]="busy()"
            (click)="settings(s)"
          >
            {{ text.settings }}
          </button>
          @if (s.phase === 'Trialing') {
            <button
              type="button"
              class="btn btn-secondary btn-sm"
              [disabled]="busy()"
              (click)="trial(s)"
            >
              {{ text.extendTrial }}
            </button>
          }
          @if (s.status === 'Active' || s.status === 'Trialing') {
            <button
              type="button"
              class="btn btn-secondary btn-sm"
              [disabled]="busy()"
              (click)="renew(s)"
            >
              {{ text.renew }}
            </button>
          }
          @if (s.cancelledOn) {
            <button
              type="button"
              class="btn btn-secondary btn-sm"
              [disabled]="busy()"
              (click)="reactivate()"
            >
              {{ text.reactivate }}
            </button>
          } @else {
            <button
              type="button"
              class="btn btn-secondary btn-sm"
              [disabled]="busy()"
              (click)="cancel()"
            >
              {{ text.cancel }}
            </button>
          }
          @if (s.status === 'Suspended') {
            <button
              type="button"
              class="btn btn-secondary btn-sm"
              [disabled]="busy()"
              (click)="resume()"
            >
              {{ text.resume }}
            </button>
          } @else {
            <button
              type="button"
              class="btn btn-destructive btn-sm"
              [disabled]="busy()"
              (click)="suspend()"
            >
              {{ text.suspend }}
            </button>
          }
        </div>

        <h3 class="mt-6 mb-1 text-sm font-semibold">{{ sub.charges }}</h3>
        <p class="mb-3 text-xs text-muted-foreground">{{ text.visibleToSchool }}</p>
        <app-subscription-charges
          [charges]="s.charges"
          [editable]="true"
          [busy]="busy()"
          captionId="platform-charges-caption"
          (recordPayment)="recordPayment(s, $event)"
          (voidCharge)="voidCharge($event)"
          (voidPayment)="voidPayment($event.payment)"
        />
      } @else {
        <p class="text-sm text-muted-foreground" data-testid="no-subscription">{{ text.none }}</p>
        @if (activePlans().length === 0) {
          <p class="mt-3 text-sm">
            {{ text.noPlans }}
            <a routerLink="/platform/plans" class="text-primary underline underline-offset-4">{{
              plansLink
            }}</a>
          </p>
        } @else {
          <form
            class="mt-4 grid gap-4 sm:grid-cols-2"
            [formGroup]="start"
            (ngSubmit)="startSubscription()"
            novalidate
          >
            <div>
              <label class="field-label" for="start-plan">{{ text.plan }}</label>
              <select id="start-plan" class="input" formControlName="planId">
                @for (plan of activePlans(); track plan.id) {
                  <option [value]="plan.id">{{ plan.name }}</option>
                }
              </select>
            </div>
            <div>
              <label class="field-label" for="start-trial-days">{{ text.trialDays }}</label>
              <input
                id="start-trial-days"
                class="input font-mono"
                inputmode="numeric"
                autocomplete="off"
                formControlName="trialDays"
                [attr.aria-invalid]="!!trialMessage()"
                [attr.aria-describedby]="
                  'start-trial-days-hint' + (trialMessage() ? ' start-trial-days-error' : '')
                "
              />
              <p id="start-trial-days-hint" class="mt-1.5 text-xs text-muted-foreground">
                {{ text.trialDaysHint }}
              </p>
              @if (trialMessage(); as m) {
                <p id="start-trial-days-error" class="field-error">{{ m }}</p>
              }
            </div>
            <label class="flex items-center gap-2 text-sm font-medium sm:col-span-2">
              <input
                type="checkbox"
                role="switch"
                class="size-4 accent-[var(--primary)]"
                formControlName="autoRenew"
                [attr.aria-checked]="start.controls.autoRenew.value"
              />
              {{ text.autoRenew }}
            </label>
            <div class="sm:col-span-2">
              <button type="submit" class="btn btn-primary" [disabled]="busy()">
                {{ text.start }}
              </button>
            </div>
          </form>
        }
      }
    </section>
  `,
})
export class SchoolSubscriptionComponent {
  private readonly api = inject(Api);
  private readonly dialog = inject(Dialog);
  private readonly toasts = inject(ToastService);
  private readonly confirmer = inject(ConfirmService);

  readonly schoolId = input.required<string>();

  protected readonly text = ui.subscriptionAdmin;
  protected readonly sub = ui.subscription;
  protected readonly common = ui.common;
  protected readonly plansLink = ui.nav.plans;
  protected readonly subscription = signal<SubscriptionDto | null>(null);
  protected readonly plans = signal<PlanDto[]>([]);
  protected readonly activePlans = computed(() =>
    this.plans().filter((plan) => plan.status === 'Active'),
  );
  protected readonly loading = signal(true);
  protected readonly loadError = signal<string | null>(null);
  protected readonly busy = signal(false);
  private readonly startSubmitted = signal(false);

  protected readonly start = inject(FormBuilder).nonNullable.group({
    planId: ['', Validators.required],
    trialDays: ['', [Validators.pattern(/^\d+$/), Validators.max(90)]],
    autoRenew: [true],
  });

  constructor() {
    effect(() => {
      this.schoolId();
      untracked(() => void this.load());
    });
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.loadError.set(null);
    try {
      const [subscription, plans] = await Promise.all([
        this.api
          .invoke(apiV1PlatformSchoolsIdSubscriptionGet, { id: this.schoolId() })
          .catch((err: unknown) => {
            if (toProblem(err).code === 'Subscription.NotFound') return null;
            throw err;
          }),
        this.api.invoke(apiV1PlatformPlansGet),
      ]);
      this.plans.set(plans);
      this.subscription.set(subscription);
      if (!subscription) {
        const preferred =
          this.activePlans().find((plan) => plan.isDefault) ?? this.activePlans()[0];
        this.start.reset({ planId: preferred?.id ?? '', trialDays: '', autoRenew: true });
      }
    } catch (err) {
      this.loadError.set(problemMessage(toProblem(err)) || this.text.loadError);
    } finally {
      this.loading.set(false);
    }
  }

  protected trialMessage(): string | null {
    const control = this.start.controls.trialDays;
    return (this.startSubmitted() || control.touched) && control.invalid
      ? errorMessages['Field.Invalid']
      : null;
  }

  protected async startSubscription(): Promise<void> {
    this.startSubmitted.set(true);
    if (this.start.invalid) {
      if (this.trialMessage()) document.getElementById('start-trial-days')?.focus();
      return;
    }
    const v = this.start.getRawValue();
    await this.act(
      () =>
        this.api.invoke(apiV1PlatformSchoolsIdSubscriptionPost, {
          id: this.schoolId(),
          body: {
            planId: v.planId,
            trialDays: v.trialDays.trim() === '' ? null : Number(v.trialDays),
            autoRenew: v.autoRenew,
          },
        }),
      this.text.started,
    );
  }

  protected changePlan(s: SubscriptionDto): Promise<void> {
    const plans = this.activePlans().some((p) => p.id === s.planId)
      ? this.activePlans()
      : [...this.plans().filter((p) => p.id === s.planId), ...this.activePlans()];
    return this.openDialog<ChangePlanData>(
      ChangePlanDialog,
      { schoolId: this.schoolId(), currentPlanId: s.planId, plans },
      this.text.planChanged,
    );
  }

  protected settings(s: SubscriptionDto): Promise<void> {
    return this.openDialog<SubscriptionData>(
      SubscriptionSettingsDialog,
      { schoolId: this.schoolId(), subscription: s },
      this.text.settingsSaved,
    );
  }

  protected trial(s: SubscriptionDto): Promise<void> {
    return this.openDialog<SubscriptionData>(
      TrialEndDialog,
      { schoolId: this.schoolId(), subscription: s },
      this.text.trialSaved,
    );
  }

  protected recordPayment(s: SubscriptionDto, charge: SubscriptionChargeDto): Promise<void> {
    return this.openDialog<RecordPaymentData>(
      RecordSubscriptionPaymentDialog,
      { schoolId: this.schoolId(), charge, today: s.today },
      this.text.paymentRecorded,
    );
  }

  protected voidCharge(charge: SubscriptionChargeDto): Promise<void> {
    return this.openDialog<ReasonData>(
      ReasonDialog,
      {
        title: interpolate(this.text.voidChargeFor, {
          period: periodText(charge.periodStart, charge.periodEnd),
        }),
        message: this.text.voidChargeText,
        label: this.text.reason,
        hint: this.text.visibleToSchool,
        required: true,
        destructive: true,
        confirmLabel: this.text.voidCharge,
        run: (reason) =>
          this.api.invoke(apiV1PlatformSchoolsIdSubscriptionChargesChargeIdVoidPost, {
            id: this.schoolId(),
            chargeId: charge.id,
            body: { reason: reason ?? '' },
          }),
      },
      this.text.chargeVoided,
    );
  }

  protected voidPayment(payment: SubscriptionPaymentDto): Promise<void> {
    return this.openDialog<ReasonData>(
      ReasonDialog,
      {
        title: interpolate(this.text.voidPaymentFor, {
          payment: `${formatDate(payment.paidOn)} · ${displayMoney(payment.amount)}`,
        }),
        message: this.text.voidPaymentText,
        label: this.text.reason,
        hint: this.text.visibleToSchool,
        required: true,
        destructive: true,
        confirmLabel: this.text.voidPayment,
        run: (reason) =>
          this.api.invoke(apiV1PlatformSchoolsIdSubscriptionPaymentsPaymentIdVoidPost, {
            id: this.schoolId(),
            paymentId: payment.id,
            body: { reason: reason ?? '' },
          }),
      },
      this.text.paymentVoided,
    );
  }

  protected suspend(): Promise<void> {
    return this.openDialog<ReasonData>(
      ReasonDialog,
      {
        title: this.text.suspendTitle,
        message: this.text.suspendText,
        label: this.text.reasonOptional,
        hint: this.text.visibleToSchool,
        required: false,
        destructive: true,
        confirmLabel: this.text.suspend,
        run: (reason) =>
          this.api.invoke(apiV1PlatformSchoolsIdSubscriptionSuspendPost, {
            id: this.schoolId(),
            body: { reason },
          }),
      },
      this.text.suspended,
    );
  }

  protected async renew(s: SubscriptionDto): Promise<void> {
    await this.confirmed(
      {
        title: this.text.renewTitle,
        message: interpolate(this.text.renewText, { price: displayMoney(s.nextPeriodPrice) }),
        confirmLabel: this.text.renew,
      },
      () => this.api.invoke(apiV1PlatformSchoolsIdSubscriptionRenewPost, { id: this.schoolId() }),
      this.text.renewed,
    );
  }

  protected async cancel(): Promise<void> {
    await this.confirmed(
      {
        title: this.text.cancelTitle,
        message: this.text.cancelText,
        confirmLabel: this.text.cancel,
        destructive: true,
      },
      () => this.api.invoke(apiV1PlatformSchoolsIdSubscriptionCancelPost, { id: this.schoolId() }),
      this.text.cancelled,
    );
  }

  protected reactivate(): Promise<void> {
    return this.act(
      () =>
        this.api.invoke(apiV1PlatformSchoolsIdSubscriptionReactivatePost, { id: this.schoolId() }),
      this.text.reactivated,
    );
  }

  protected resume(): Promise<void> {
    return this.act(
      () => this.api.invoke(apiV1PlatformSchoolsIdSubscriptionResumePost, { id: this.schoolId() }),
      this.text.resumed,
    );
  }

  private async confirmed(
    options: { title: string; message: string; confirmLabel: string; destructive?: boolean },
    action: () => Promise<SubscriptionDto>,
    success: string,
  ): Promise<void> {
    if (this.busy()) return;
    this.busy.set(true);
    try {
      if (!(await this.confirmer.confirm(options))) return;
      await this.apply(action, success);
    } finally {
      this.busy.set(false);
    }
  }

  private async act(action: () => Promise<SubscriptionDto>, success: string): Promise<void> {
    if (this.busy()) return;
    this.busy.set(true);
    try {
      await this.apply(action, success);
    } finally {
      this.busy.set(false);
    }
  }

  private async apply(action: () => Promise<SubscriptionDto>, success: string): Promise<void> {
    try {
      this.subscription.set(await action());
      this.toasts.success(success);
    } catch (err) {
      this.toasts.error(problemMessage(toProblem(err)));
    }
  }

  private async openDialog<D>(
    component: ComponentType<unknown>,
    data: D,
    success: string,
  ): Promise<void> {
    if (this.busy()) return;
    this.busy.set(true);
    try {
      const ref = this.dialog.open<SubscriptionDto, D, unknown>(component, {
        data,
        ariaLabelledBy: SUBSCRIPTION_DIALOG_TITLE_ID,
        backdropClass: ['bg-slate-900/60'],
      });
      const saved = await firstValueFrom(ref.closed);
      if (saved) {
        this.subscription.set(saved);
        this.toasts.success(success);
      }
    } finally {
      this.busy.set(false);
    }
  }
}
