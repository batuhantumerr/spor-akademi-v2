import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  inject,
  signal,
} from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';

import { Api } from '../../api/api';
import {
  apiV1PlatformSchoolsIdSubscriptionChargesChargeIdPaymentsPost,
  apiV1PlatformSchoolsIdSubscriptionPlanPut,
  apiV1PlatformSchoolsIdSubscriptionSettingsPut,
  apiV1PlatformSchoolsIdSubscriptionTrialPut,
} from '../../api/functions';
import {
  PlanDto,
  SubscriptionChargeDto,
  SubscriptionDto,
  SubscriptionPaymentMethod,
} from '../../api/models';
import { problemMessage, toProblem } from '../../core/api/problem';
import { errorMessages, interpolate, ui } from '../../core/i18n/tr';
import { displayMoney, money, parseMoneyInput, toKurus } from '../../core/money/money';
import { focusFirstInvalid } from '../../shared/forms/focus-first-invalid';
import { ServerFieldErrors } from '../../shared/forms/server-field-errors';
import { periodText } from '../subscription/subscription-view';
import {
  LIMIT_KEYS,
  LimitKey,
  limitsGroup,
  limitsValue,
  moneyInputText,
  moneyText,
} from './plan-form.dialog';

/** S-06: the Platform Admin's dialogs on a school's subscription; each closes with the updated subscription. */

const dialogClass =
  'max-h-[calc(100dvh-2rem)] w-[min(32rem,calc(100vw-2rem))] overflow-y-auto rounded-lg border border-border bg-background p-6 shadow-lg';

export const SUBSCRIPTION_DIALOG_TITLE_ID = 'subscription-dialog-title';

const errorBox =
  'mt-3 rounded-lg border border-destructive/30 bg-destructive/10 p-3 text-sm text-destructive';

export interface ChangePlanData {
  schoolId: string;
  currentPlanId: string;
  plans: PlanDto[];
}

/** Moves the school to another active plan (DEC-713: limits and features at once, the price from the next charge). */
@Component({
  selector: 'app-change-plan-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule],
  template: `
    <form [class]="dialogClass" [formGroup]="form" (ngSubmit)="save()" novalidate>
      <h2 [id]="titleId" class="text-lg font-semibold">{{ text.changePlan }}</h2>
      <p class="mt-1 text-xs text-muted-foreground" id="change-plan-hint">
        {{ text.changePlanHint }}
      </p>
      @if (error(); as message) {
        <p role="alert" [class]="errorBox">{{ message }}</p>
      }
      <div class="mt-4">
        <label class="field-label" for="change-plan-select">{{ text.plan }}</label>
        <select
          id="change-plan-select"
          class="input"
          formControlName="planId"
          aria-describedby="change-plan-hint"
        >
          @for (plan of data.plans; track plan.id) {
            <option [value]="plan.id">{{ plan.name }}</option>
          }
        </select>
      </div>
      <div class="mt-6 flex flex-wrap justify-end gap-2">
        <button type="button" class="btn btn-secondary" [disabled]="saving()" (click)="ref.close()">
          {{ actions.cancel }}
        </button>
        <button
          type="submit"
          class="btn btn-primary"
          [disabled]="saving() || form.controls.planId.value === data.currentPlanId"
        >
          {{ actions.save }}
        </button>
      </div>
    </form>
  `,
})
export class ChangePlanDialog {
  private readonly api = inject(Api);
  protected readonly ref = inject<DialogRef<SubscriptionDto>>(DialogRef);
  protected readonly data = inject<ChangePlanData>(DIALOG_DATA);
  protected readonly text = ui.subscriptionAdmin;
  protected readonly actions = ui.actions;
  protected readonly dialogClass = dialogClass;
  protected readonly errorBox = errorBox;
  protected readonly titleId = SUBSCRIPTION_DIALOG_TITLE_ID;
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    planId: [this.data.currentPlanId],
  });

  protected async save(): Promise<void> {
    if (this.saving()) return;
    this.saving.set(true);
    // Esc and the backdrop would drop the answer of a save already on its way.
    this.ref.disableClose = true;
    this.error.set(null);
    try {
      this.ref.close(
        await this.api.invoke(apiV1PlatformSchoolsIdSubscriptionPlanPut, {
          id: this.data.schoolId,
          body: { planId: this.form.controls.planId.value },
        }),
      );
    } catch (err) {
      this.error.set(problemMessage(toProblem(err)));
      this.saving.set(false);
      this.ref.disableClose = false;
    }
  }
}

export interface SubscriptionData {
  schoolId: string;
  subscription: SubscriptionDto;
}

type SettingsField = 'customPrice' | 'customLimits';

/** Auto-renew, a school-specific price and limits (DEC-713, DEC-729). */
@Component({
  selector: 'app-subscription-settings-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule],
  template: `
    <form [class]="dialogClass" [formGroup]="form" (ngSubmit)="save()" novalidate>
      <h2 [id]="titleId" class="text-lg font-semibold">{{ text.settingsTitle }}</h2>
      @if (error(); as message) {
        <p role="alert" [class]="errorBox">{{ message }}</p>
      }
      <label class="mt-4 flex items-center gap-2 text-sm font-medium">
        <input
          type="checkbox"
          role="switch"
          class="size-4 accent-[var(--primary)]"
          formControlName="autoRenew"
          [attr.aria-checked]="form.controls.autoRenew.value"
        />
        {{ text.autoRenew }}
      </label>
      <div class="mt-4">
        <label class="field-label" for="settings-custom-price">{{ text.customPrice }}</label>
        <input
          id="settings-custom-price"
          class="input font-mono"
          inputmode="decimal"
          autocomplete="off"
          formControlName="customPrice"
          [attr.aria-invalid]="!!priceMessage()"
          [attr.aria-describedby]="
            'settings-custom-price-hint' + (priceMessage() ? ' settings-custom-price-error' : '')
          "
        />
        <p id="settings-custom-price-hint" class="mt-1.5 text-xs text-muted-foreground">
          {{ text.customPriceHint }}
        </p>
        @if (priceMessage(); as m) {
          <p id="settings-custom-price-error" class="field-error">{{ m }}</p>
        }
      </div>
      <fieldset class="mt-4 border-t border-border pt-4">
        <legend class="sr-only">{{ text.useCustomLimits }}</legend>
        <label class="flex items-center gap-2 text-sm font-medium">
          <input
            type="checkbox"
            class="size-4 accent-[var(--primary)]"
            formControlName="useCustomLimits"
            aria-describedby="settings-limits-hint"
          />
          {{ text.useCustomLimits }}
        </label>
        <p id="settings-limits-hint" class="mt-1.5 text-xs text-muted-foreground">
          {{ text.customLimitsHint }}
        </p>
        @if (form.controls.useCustomLimits.value) {
          <div class="mt-3 grid gap-3 sm:grid-cols-2" formGroupName="limits">
            @for (key of limitKeys; track key) {
              <div>
                <label class="field-label" [for]="'settings-limit-' + key">{{
                  limitNames[key]
                }}</label>
                <input
                  [id]="'settings-limit-' + key"
                  class="input font-mono"
                  inputmode="numeric"
                  autocomplete="off"
                  [formControlName]="key"
                  [placeholder]="unlimited"
                  [attr.aria-invalid]="!!limitMessage(key)"
                  [attr.aria-describedby]="
                    limitMessage(key) ? 'settings-limit-' + key + '-error' : null
                  "
                />
                @if (limitMessage(key); as m) {
                  <p [id]="'settings-limit-' + key + '-error'" class="field-error">{{ m }}</p>
                }
              </div>
            }
          </div>
        }
        @if (server.get('customLimits'); as m) {
          <p class="field-error">{{ m }}</p>
        }
      </fieldset>
      <div class="mt-6 flex flex-wrap justify-end gap-2">
        <button type="button" class="btn btn-secondary" [disabled]="saving()" (click)="ref.close()">
          {{ actions.cancel }}
        </button>
        <button type="submit" class="btn btn-primary" [disabled]="saving()">
          {{ actions.save }}
        </button>
      </div>
    </form>
  `,
})
export class SubscriptionSettingsDialog {
  private readonly api = inject(Api);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  protected readonly ref = inject<DialogRef<SubscriptionDto>>(DialogRef);
  protected readonly data = inject<SubscriptionData>(DIALOG_DATA);
  protected readonly text = ui.subscriptionAdmin;
  protected readonly actions = ui.actions;
  protected readonly limitNames = ui.plans.limitNames;
  protected readonly unlimited = ui.plans.unlimited;
  protected readonly limitKeys = LIMIT_KEYS;
  protected readonly dialogClass = dialogClass;
  protected readonly errorBox = errorBox;
  protected readonly titleId = SUBSCRIPTION_DIALOG_TITLE_ID;
  protected readonly saving = signal(false);
  private readonly submitted = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    autoRenew: [this.data.subscription.autoRenew],
    customPrice: [moneyInputText(this.data.subscription.customPrice?.amount), moneyText],
    useCustomLimits: [this.data.subscription.customLimits !== null],
    limits: limitsGroup(this.data.subscription.customLimits ?? this.data.subscription.limits),
  });

  protected readonly server = new ServerFieldErrors<SettingsField>({
    customPrice: 'customPrice',
    customLimits: 'customLimits',
  });

  constructor() {
    this.server.watch(
      { customPrice: this.form.controls.customPrice, customLimits: this.form.controls.limits },
      inject(DestroyRef),
    );
  }

  protected priceMessage(): string | null {
    const server = this.server.get('customPrice');
    if (server) return server;
    const control = this.form.controls.customPrice;
    return (this.submitted() || control.touched) && control.invalid
      ? errorMessages['Money.Invalid']
      : null;
  }

  protected limitMessage(key: LimitKey): string | null {
    const control = this.form.controls.limits.controls[key];
    return (this.submitted() || control.touched || control.dirty) && control.invalid
      ? errorMessages['Plan.InvalidLimits']
      : null;
  }

  protected async save(): Promise<void> {
    if (this.saving()) return;
    this.submitted.set(true);
    const v = this.form.getRawValue();
    const useLimits = v.useCustomLimits;
    if (
      this.form.controls.customPrice.invalid ||
      (useLimits && this.form.controls.limits.invalid)
    ) {
      this.focusFirstInvalid();
      return;
    }
    this.saving.set(true);
    // Esc and the backdrop would drop the answer of a save already on its way.
    this.ref.disableClose = true;
    this.error.set(null);
    this.server.reset();
    const price = v.customPrice.trim() === '' ? null : parseMoneyInput(v.customPrice);
    try {
      this.ref.close(
        await this.api.invoke(apiV1PlatformSchoolsIdSubscriptionSettingsPut, {
          id: this.data.schoolId,
          body: {
            autoRenew: v.autoRenew,
            customPrice: price === null ? null : money(price),
            customLimits: useLimits ? limitsValue(this.form.controls.limits) : null,
          },
        }),
      );
    } catch (err) {
      const problem = toProblem(err);
      this.server.apply(problem);
      this.error.set(problemMessage(problem));
      this.saving.set(false);
      this.ref.disableClose = false;
    }
  }

  private focusFirstInvalid(): void {
    focusFirstInvalid(this.host.nativeElement, [
      ['settings-custom-price', !!this.priceMessage()],
      ...LIMIT_KEYS.map((key) => [`settings-limit-${key}`, !!this.limitMessage(key)] as const),
    ]);
  }
}

/** Moves the end of the trial (extends or shortens it; not before today). */
@Component({
  selector: 'app-trial-end-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule],
  template: `
    <form [class]="dialogClass" [formGroup]="form" (ngSubmit)="save()" novalidate>
      <h2 [id]="titleId" class="text-lg font-semibold">{{ text.extendTrial }}</h2>
      @if (error(); as message) {
        <p role="alert" [class]="errorBox">{{ message }}</p>
      }
      <div class="mt-4">
        <label class="field-label" for="trial-ends-on">{{ text.trialEndsOn }}</label>
        <input
          id="trial-ends-on"
          type="date"
          class="input"
          formControlName="endsOn"
          [min]="data.subscription.today"
          [attr.aria-invalid]="!!message()"
          [attr.aria-describedby]="message() ? 'trial-ends-on-error' : null"
        />
        @if (message(); as m) {
          <p id="trial-ends-on-error" class="field-error">{{ m }}</p>
        }
      </div>
      <div class="mt-6 flex flex-wrap justify-end gap-2">
        <button type="button" class="btn btn-secondary" [disabled]="saving()" (click)="ref.close()">
          {{ actions.cancel }}
        </button>
        <button type="submit" class="btn btn-primary" [disabled]="saving()">
          {{ actions.save }}
        </button>
      </div>
    </form>
  `,
})
export class TrialEndDialog {
  private readonly api = inject(Api);
  protected readonly ref = inject<DialogRef<SubscriptionDto>>(DialogRef);
  protected readonly data = inject<SubscriptionData>(DIALOG_DATA);
  protected readonly text = ui.subscriptionAdmin;
  protected readonly actions = ui.actions;
  protected readonly dialogClass = dialogClass;
  protected readonly errorBox = errorBox;
  protected readonly titleId = SUBSCRIPTION_DIALOG_TITLE_ID;
  protected readonly saving = signal(false);
  private readonly submitted = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    endsOn: [
      this.data.subscription.trialEndsOn ?? this.data.subscription.today,
      Validators.required,
    ],
  });

  protected message(): string | null {
    return this.submitted() && this.form.invalid ? errorMessages['Field.Required'] : null;
  }

  protected async save(): Promise<void> {
    if (this.saving()) return;
    this.submitted.set(true);
    if (this.form.invalid) return;
    this.saving.set(true);
    // Esc and the backdrop would drop the answer of a save already on its way.
    this.ref.disableClose = true;
    this.error.set(null);
    try {
      this.ref.close(
        await this.api.invoke(apiV1PlatformSchoolsIdSubscriptionTrialPut, {
          id: this.data.schoolId,
          body: { endsOn: this.form.controls.endsOn.value },
        }),
      );
    } catch (err) {
      this.error.set(problemMessage(toProblem(err)));
      this.saving.set(false);
      this.ref.disableClose = false;
    }
  }
}

export interface ReasonData {
  title: string;
  message: string;
  label: string;
  required: boolean;
  confirmLabel: string;
  destructive?: boolean;
  /** Shown under the field, e.g. that the school sees the reason (DEC-731). */
  hint?: string;
  run: (reason: string | null) => Promise<SubscriptionDto>;
}

/** Confirms an action that takes a reason: suspend (optional), void a charge or a payment (required). */
@Component({
  selector: 'app-reason-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule],
  template: `
    <form [class]="dialogClass" [formGroup]="form" (ngSubmit)="save()" novalidate>
      <h2 [id]="titleId" class="text-lg font-semibold">{{ data.title }}</h2>
      <p class="mt-2 text-sm text-muted-foreground">{{ data.message }}</p>
      @if (error(); as message) {
        <p role="alert" [class]="errorBox">{{ message }}</p>
      }
      <div class="mt-4">
        <label class="field-label" for="reason-text">{{ data.label }}</label>
        <textarea
          id="reason-text"
          class="input h-auto min-h-16 py-2"
          rows="2"
          maxlength="200"
          formControlName="reason"
          [attr.aria-invalid]="!!message()"
          [attr.aria-describedby]="describedBy()"
        ></textarea>
        @if (data.hint) {
          <p id="reason-hint" class="mt-1.5 text-xs text-muted-foreground">{{ data.hint }}</p>
        }
        @if (message(); as m) {
          <p id="reason-error" class="field-error">{{ m }}</p>
        }
      </div>
      <div class="mt-6 flex flex-wrap justify-end gap-2">
        <button type="button" class="btn btn-secondary" [disabled]="saving()" (click)="ref.close()">
          {{ actions.cancel }}
        </button>
        <button
          type="submit"
          class="btn"
          [class.btn-destructive]="data.destructive"
          [class.btn-primary]="!data.destructive"
          [disabled]="saving()"
        >
          {{ data.confirmLabel }}
        </button>
      </div>
    </form>
  `,
})
export class ReasonDialog {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  protected readonly ref = inject<DialogRef<SubscriptionDto>>(DialogRef);
  protected readonly data = inject<ReasonData>(DIALOG_DATA);
  protected readonly actions = ui.actions;
  protected readonly dialogClass = dialogClass;
  protected readonly errorBox = errorBox;
  protected readonly titleId = SUBSCRIPTION_DIALOG_TITLE_ID;
  protected readonly saving = signal(false);
  private readonly submitted = signal(false);
  protected readonly error = signal<string | null>(null);
  private readonly serverError = signal<string | null>(null);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    reason: [
      '',
      this.data.required
        ? [Validators.required, Validators.maxLength(200)]
        : [Validators.maxLength(200)],
    ],
  });

  constructor() {
    const subscription = this.form.controls.reason.valueChanges.subscribe(() =>
      this.serverError.set(null),
    );
    inject(DestroyRef).onDestroy(() => subscription.unsubscribe());
  }

  protected message(): string | null {
    if (this.serverError()) return this.serverError();
    const control = this.form.controls.reason;
    if (!this.submitted() || control.valid) return null;
    if (control.hasError('required') || control.value.trim() === '') {
      return errorMessages['Field.Required'];
    }
    return errorMessages['Field.TooLong'];
  }

  protected describedBy(): string | null {
    const ids = [this.data.hint ? 'reason-hint' : '', this.message() ? 'reason-error' : '']
      .filter(Boolean)
      .join(' ');
    return ids || null;
  }

  protected async save(): Promise<void> {
    if (this.saving()) return;
    this.submitted.set(true);
    const reason = this.form.controls.reason.value.trim();
    if (this.form.invalid || (this.data.required && reason === '')) {
      this.host.nativeElement.querySelector<HTMLElement>('#reason-text')?.focus();
      return;
    }
    this.saving.set(true);
    // Esc and the backdrop would drop the answer of a save already on its way.
    this.ref.disableClose = true;
    this.error.set(null);
    try {
      this.ref.close(await this.data.run(reason === '' ? null : reason));
    } catch (err) {
      const problem = toProblem(err);
      const field = problem.errors?.['reason']?.[0];
      if (field) this.serverError.set(errorMessages[field] ?? errorMessages['Field.Invalid']);
      this.error.set(problemMessage(problem));
      this.saving.set(false);
      this.ref.disableClose = false;
    }
  }
}

export interface RecordPaymentData {
  schoolId: string;
  charge: SubscriptionChargeDto;
  today: string;
}

type PaymentField = 'amount' | 'paidOn' | 'method' | 'reference' | 'note';

const paymentIds: Record<PaymentField, string> = {
  amount: 'sub-pay-amount',
  paidOn: 'sub-pay-paid-on',
  method: 'sub-pay-method',
  reference: 'sub-pay-reference',
  note: 'sub-pay-note',
};

/** A manual payment against one charge (DEC-720); partial payments are fine, more than the balance is refused. */
@Component({
  selector: 'app-record-subscription-payment-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule],
  template: `
    <form [class]="dialogClass" [formGroup]="form" (ngSubmit)="save()" novalidate>
      <h2 [id]="titleId" class="text-lg font-semibold">{{ title }}</h2>
      <p class="mt-1 text-sm text-muted-foreground">{{ balance }}</p>
      @if (error(); as message) {
        <p role="alert" [class]="errorBox">{{ message }}</p>
      }
      <div class="mt-4 grid gap-4 sm:grid-cols-2">
        <div>
          <label class="field-label" [for]="ids.amount">{{ text.amount }}</label>
          <input
            [id]="ids.amount"
            class="input font-mono"
            inputmode="decimal"
            autocomplete="off"
            formControlName="amount"
            [attr.aria-invalid]="!!message('amount')"
            [attr.aria-describedby]="message('amount') ? ids.amount + '-error' : null"
          />
          @if (message('amount'); as m) {
            <p [id]="ids.amount + '-error'" class="field-error">{{ m }}</p>
          }
        </div>
        <div>
          <label class="field-label" [for]="ids.paidOn">{{ text.paidOn }}</label>
          <input
            [id]="ids.paidOn"
            type="date"
            class="input"
            formControlName="paidOn"
            [max]="data.today"
            [attr.aria-invalid]="!!message('paidOn')"
            [attr.aria-describedby]="message('paidOn') ? ids.paidOn + '-error' : null"
          />
          @if (message('paidOn'); as m) {
            <p [id]="ids.paidOn + '-error'" class="field-error">{{ m }}</p>
          }
        </div>
        <div class="sm:col-span-2">
          <label class="field-label" [for]="ids.method">{{ text.method }}</label>
          <select [id]="ids.method" class="input" formControlName="method">
            @for (method of methods; track method) {
              <option [value]="method">{{ methodNames[method] }}</option>
            }
          </select>
        </div>
        <div class="sm:col-span-2">
          <label class="field-label" [for]="ids.reference">{{ text.reference }}</label>
          <input
            [id]="ids.reference"
            class="input"
            maxlength="100"
            autocomplete="off"
            formControlName="reference"
            [attr.aria-invalid]="!!message('reference')"
            [attr.aria-describedby]="
              'sub-pay-visible' + (message('reference') ? ' ' + ids.reference + '-error' : '')
            "
          />
          @if (message('reference'); as m) {
            <p [id]="ids.reference + '-error'" class="field-error">{{ m }}</p>
          }
        </div>
        <div class="sm:col-span-2">
          <label class="field-label" [for]="ids.note">{{ text.note }}</label>
          <textarea
            [id]="ids.note"
            class="input h-auto min-h-16 py-2"
            rows="2"
            maxlength="500"
            formControlName="note"
            [attr.aria-invalid]="!!message('note')"
            [attr.aria-describedby]="
              'sub-pay-visible' + (message('note') ? ' ' + ids.note + '-error' : '')
            "
          ></textarea>
          @if (message('note'); as m) {
            <p [id]="ids.note + '-error'" class="field-error">{{ m }}</p>
          }
        </div>
      </div>
      <p id="sub-pay-visible" class="mt-3 text-xs text-muted-foreground">
        {{ text.visibleToSchool }}
      </p>
      <div class="mt-6 flex flex-wrap justify-end gap-2">
        <button type="button" class="btn btn-secondary" [disabled]="saving()" (click)="ref.close()">
          {{ actions.cancel }}
        </button>
        <button type="submit" class="btn btn-primary" [disabled]="saving()">
          {{ text.recordPayment }}
        </button>
      </div>
    </form>
  `,
})
export class RecordSubscriptionPaymentDialog {
  private readonly api = inject(Api);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  protected readonly ref = inject<DialogRef<SubscriptionDto>>(DialogRef);
  protected readonly data = inject<RecordPaymentData>(DIALOG_DATA);
  protected readonly text = ui.subscriptionAdmin;
  protected readonly actions = ui.actions;
  protected readonly methodNames = ui.subscription.methods;
  protected readonly methods: SubscriptionPaymentMethod[] = [
    'BankTransfer',
    'CreditCard',
    'Cash',
    'Other',
  ];
  protected readonly ids = paymentIds;
  protected readonly dialogClass = dialogClass;
  protected readonly errorBox = errorBox;
  protected readonly titleId = SUBSCRIPTION_DIALOG_TITLE_ID;
  protected readonly title = interpolate(ui.subscriptionAdmin.recordPaymentFor, {
    period: periodText(this.data.charge.periodStart, this.data.charge.periodEnd),
  });
  protected readonly balance = interpolate(ui.subscriptionAdmin.balanceHint, {
    balance: displayMoney(this.data.charge.balance),
  });
  protected readonly saving = signal(false);
  private readonly submitted = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    amount: [moneyInputText(this.data.charge.balance.amount), [Validators.required, moneyText]],
    paidOn: [this.data.today, Validators.required],
    method: ['BankTransfer' as SubscriptionPaymentMethod],
    reference: ['', Validators.maxLength(100)],
    note: ['', Validators.maxLength(500)],
  });

  private readonly server = new ServerFieldErrors<PaymentField>(
    { amount: 'amount', paidOn: 'paidOn', method: 'method', reference: 'reference', note: 'note' },
    { 'Subscription.PaymentExceedsBalance': 'amount' },
  );

  constructor() {
    this.server.watch(this.form.controls, inject(DestroyRef));
  }

  protected message(field: PaymentField): string | null {
    const server = this.server.get(field);
    if (server) return server;
    const control = this.form.controls[field];
    if (!(this.submitted() || control.touched) || control.valid) {
      if (field === 'amount' && this.submitted() && !this.positive()) {
        return errorMessages['Subscription.PaymentExceedsBalance'];
      }
      return null;
    }
    if (control.hasError('required')) return errorMessages['Field.Required'];
    if (control.hasError('maxlength')) return errorMessages['Field.TooLong'];
    return field === 'amount' ? errorMessages['Money.Invalid'] : errorMessages['Field.Invalid'];
  }

  private positive(): boolean {
    const parsed = parseMoneyInput(this.form.controls.amount.value);
    return parsed === null || toKurus(parsed) > 0n;
  }

  protected async save(): Promise<void> {
    if (this.saving()) return;
    this.submitted.set(true);
    if (this.form.invalid || !this.positive()) {
      this.form.markAllAsTouched();
      this.focusFirstInvalid();
      return;
    }
    const v = this.form.getRawValue();
    this.saving.set(true);
    // Esc and the backdrop would drop the answer of a save already on its way.
    this.ref.disableClose = true;
    this.error.set(null);
    this.server.reset();
    try {
      this.ref.close(
        await this.api.invoke(apiV1PlatformSchoolsIdSubscriptionChargesChargeIdPaymentsPost, {
          id: this.data.schoolId,
          chargeId: this.data.charge.id,
          body: {
            amount: money(parseMoneyInput(v.amount)!),
            paidOn: v.paidOn,
            method: v.method,
            reference: v.reference.trim() === '' ? null : v.reference.trim(),
            note: v.note.trim() === '' ? null : v.note.trim(),
          },
        }),
      );
    } catch (err) {
      const problem = toProblem(err);
      this.server.apply(problem);
      this.error.set(problemMessage(problem));
      this.saving.set(false);
      this.ref.disableClose = false;
      this.focusFirstInvalid();
    }
  }

  private focusFirstInvalid(): void {
    focusFirstInvalid(
      this.host.nativeElement,
      (Object.keys(paymentIds) as PaymentField[]).map(
        (f) => [paymentIds[f], !!this.message(f)] as const,
      ),
    );
  }
}
