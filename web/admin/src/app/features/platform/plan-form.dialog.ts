import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  inject,
  signal,
} from '@angular/core';
import {
  AbstractControl,
  FormArray,
  FormBuilder,
  FormGroup,
  FormControl,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { LucidePlus, LucideTrash2 } from '@lucide/angular';

import { Api } from '../../api/api';
import { apiV1PlatformPlansIdPut, apiV1PlatformPlansPost } from '../../api/functions';
import { BillingPeriod, PlanDto, PlanInput, PlanLimitsDto } from '../../api/models';
import { ApiProblem, problemMessage, toProblem } from '../../core/api/problem';
import { errorMessages, interpolate, ui } from '../../core/i18n/tr';
import { displayMoney, money, parseMoneyInput, toKurus } from '../../core/money/money';
import { focusFirstInvalid } from '../../shared/forms/focus-first-invalid';
import { ServerFieldErrors } from '../../shared/forms/server-field-errors';
import { SLUG_PATTERN } from './school-form.dialog';

export const PLAN_FORM_TITLE_ID = 'plan-form-title';

/** Feature flags a plan can include (FeatureCatalog, `PlanControlled`, DEC-727). */
export const PLAN_FEATURES = ['reports', 'parent-online-payments'] as const;

export const LIMIT_KEYS = ['students', 'coaches', 'groups', 'storageMb'] as const;
export type LimitKey = (typeof LIMIT_KEYS)[number];

/** Same bounds as the API (Plan.MaxTiers, Plan.MaxTrialDays, PlanLimits.MaxValue). */
const MAX_TIERS = 10;
const MAX_TRIAL_DAYS = 90;
const MAX_LIMIT = 1_000_000;

/** "1250.00" → "1.250,00" for an input (the ₺ sign is not typed). */
export function moneyInputText(amount: string | null | undefined): string {
  return amount ? displayMoney(amount).replace('₺', '') : '';
}

/** Empty, or an amount the user typed in the active language's format. */
export function moneyText(control: AbstractControl<string>): ValidationErrors | null {
  const value = control.value.trim();
  return value === '' || parseMoneyInput(value) !== null ? null : { money: true };
}

/** Empty, or a whole number from 1 to the API's maximum. */
export function positiveWhole(control: AbstractControl<string>): ValidationErrors | null {
  const value = control.value.trim();
  if (value === '') {
    return null;
  }
  return /^\d+$/.test(value) && Number(value) >= 1 && Number(value) <= MAX_LIMIT
    ? null
    : { whole: true };
}

/** Limits as text inputs: empty is unlimited. */
export function limitsGroup(
  limits: PlanLimitsDto | null,
): FormGroup<Record<LimitKey, FormControl<string>>> {
  const value = (key: LimitKey) => (limits && limits[key] !== null ? String(limits[key]) : '');
  return new FormGroup(
    Object.fromEntries(
      LIMIT_KEYS.map((key) => [
        key,
        new FormControl(value(key), { nonNullable: true, validators: positiveWhole }),
      ]),
    ) as Record<LimitKey, FormControl<string>>,
  );
}

export function limitsValue(
  group: FormGroup<Record<LimitKey, FormControl<string>>>,
): PlanLimitsDto {
  const v = group.getRawValue();
  const read = (key: LimitKey) => (v[key].trim() === '' ? null : Number(v[key].trim()));
  return {
    students: read('students'),
    coaches: read('coaches'),
    groups: read('groups'),
    storageMb: read('storageMb'),
  };
}

type Field =
  'code' | 'name' | 'description' | 'basePrice' | 'tiers' | 'limits' | 'features' | 'trialDays';

const ids: Record<Field, string> = {
  code: 'plan-code',
  name: 'plan-name',
  description: 'plan-description',
  basePrice: 'plan-base-price',
  tiers: 'plan-tiers',
  limits: 'plan-limits',
  features: 'plan-features',
  trialDays: 'plan-trial-days',
};

type TierGroup = FormGroup<{ upTo: FormControl<string>; price: FormControl<string> }>;

/**
 * S-06 (DEC-712, DEC-730): create or edit a SaaS plan: price per period, student tiers (the last one is unlimited),
 * limits (empty = unlimited), included features, trial days and the default mark. Closes with the saved plan.
 */
@Component({
  selector: 'app-plan-form-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, LucidePlus, LucideTrash2],
  template: `
    <form
      class="max-h-[calc(100dvh-2rem)] w-[min(44rem,calc(100vw-2rem))] overflow-y-auto rounded-lg border border-border bg-background p-6 shadow-lg"
      [formGroup]="form"
      (ngSubmit)="save()"
      novalidate
    >
      <h2 [id]="titleId" class="text-lg font-semibold">{{ plan ? text.edit : text.add }}</h2>
      @if (plan) {
        <p class="mt-1 text-xs text-muted-foreground">{{ text.editNote }}</p>
      }
      @if (error()) {
        <p
          role="alert"
          class="mt-3 rounded-lg border border-destructive/30 bg-destructive/10 p-3 text-sm text-destructive"
        >
          {{ error() }}
        </p>
      }

      <div class="mt-4 grid gap-4 sm:grid-cols-2">
        <div>
          <label class="field-label" [for]="ids.name">{{ text.name }}</label>
          <input
            [id]="ids.name"
            class="input"
            formControlName="name"
            maxlength="100"
            autocomplete="off"
            [attr.aria-invalid]="!!message('name')"
            [attr.aria-describedby]="message('name') ? ids.name + '-error' : null"
          />
          @if (message('name'); as m) {
            <p [id]="ids.name + '-error'" class="field-error">{{ m }}</p>
          }
        </div>
        <div>
          <label class="field-label" [for]="ids.code">{{ text.code }}</label>
          <input
            [id]="ids.code"
            class="input font-mono"
            formControlName="code"
            maxlength="50"
            autocapitalize="none"
            autocomplete="off"
            spellcheck="false"
            [readOnly]="!!plan"
            [attr.aria-invalid]="!!message('code')"
            [attr.aria-describedby]="
              ids.code + '-hint' + (message('code') ? ' ' + ids.code + '-error' : '')
            "
          />
          <p [id]="ids.code + '-hint'" class="mt-1.5 text-xs text-muted-foreground">
            {{ text.codeHint }}
          </p>
          @if (message('code'); as m) {
            <p [id]="ids.code + '-error'" class="field-error">{{ m }}</p>
          }
        </div>
        <div class="sm:col-span-2">
          <label class="field-label" [for]="ids.description">{{ text.descriptionLabel }}</label>
          <textarea
            [id]="ids.description"
            class="input h-auto min-h-16 py-2"
            rows="2"
            formControlName="description"
            maxlength="500"
            [attr.aria-invalid]="!!message('description')"
            [attr.aria-describedby]="message('description') ? ids.description + '-error' : null"
          ></textarea>
          @if (message('description'); as m) {
            <p [id]="ids.description + '-error'" class="field-error">{{ m }}</p>
          }
        </div>
        <div>
          <label class="field-label" for="plan-billing-period">{{ text.billingPeriod }}</label>
          <select id="plan-billing-period" class="input" formControlName="billingPeriod">
            @for (period of periods; track period) {
              <option [value]="period">{{ text.periods[period] }}</option>
            }
          </select>
        </div>
        <div>
          <label class="field-label" [for]="ids.basePrice">{{ text.basePrice }}</label>
          <input
            [id]="ids.basePrice"
            class="input font-mono"
            inputmode="decimal"
            autocomplete="off"
            formControlName="basePrice"
            [attr.aria-invalid]="!!message('basePrice')"
            [attr.aria-describedby]="
              ids.basePrice + '-hint' + (message('basePrice') ? ' ' + ids.basePrice + '-error' : '')
            "
          />
          <p [id]="ids.basePrice + '-hint'" class="mt-1.5 text-xs text-muted-foreground">
            {{ text.basePriceHint }}
          </p>
          @if (message('basePrice'); as m) {
            <p [id]="ids.basePrice + '-error'" class="field-error">{{ m }}</p>
          }
        </div>
      </div>

      <fieldset
        class="mt-6 border-t border-border pt-4"
        formArrayName="tiers"
        [attr.aria-describedby]="
          ids.tiers + '-hint' + (message('tiers') ? ' ' + ids.tiers + '-error' : '')
        "
      >
        <legend class="pr-2 text-sm font-semibold">{{ text.tiers }}</legend>
        <p [id]="ids.tiers + '-hint'" class="text-xs text-muted-foreground">{{ text.tiersHint }}</p>
        <ol class="mt-3 space-y-3" [id]="ids.tiers">
          @for (tier of tiers.controls; track tier; let i = $index; let last = $last) {
            <li
              class="grid items-end gap-3 rounded-lg border border-border p-3 sm:grid-cols-[1fr_1fr_auto]"
              [formGroupName]="i"
              [attr.aria-label]="tierLabel(i)"
              data-testid="plan-tier"
            >
              <div>
                <label class="field-label" [for]="'plan-tier-up-' + i">{{ text.tierUpTo }}</label>
                @if (last) {
                  <input
                    [id]="'plan-tier-up-' + i"
                    class="input"
                    [value]="text.tierUnlimited"
                    readonly
                  />
                } @else {
                  <input
                    [id]="'plan-tier-up-' + i"
                    class="input font-mono"
                    inputmode="numeric"
                    autocomplete="off"
                    formControlName="upTo"
                    [attr.aria-invalid]="!!tierMessage(i, 'upTo')"
                    [attr.aria-describedby]="
                      tierMessage(i, 'upTo') ? 'plan-tier-up-' + i + '-error' : null
                    "
                  />
                  @if (tierMessage(i, 'upTo'); as m) {
                    <p [id]="'plan-tier-up-' + i + '-error'" class="field-error">{{ m }}</p>
                  }
                }
              </div>
              <div>
                <label class="field-label" [for]="'plan-tier-price-' + i">{{
                  text.tierPrice
                }}</label>
                <input
                  [id]="'plan-tier-price-' + i"
                  class="input font-mono"
                  inputmode="decimal"
                  autocomplete="off"
                  formControlName="price"
                  [attr.aria-invalid]="!!tierMessage(i, 'price')"
                  [attr.aria-describedby]="
                    tierMessage(i, 'price') ? 'plan-tier-price-' + i + '-error' : null
                  "
                />
                @if (tierMessage(i, 'price'); as m) {
                  <p [id]="'plan-tier-price-' + i + '-error'" class="field-error">{{ m }}</p>
                }
              </div>
              <button
                type="button"
                class="btn btn-ghost btn-icon"
                [disabled]="tiers.length === 1"
                [attr.aria-label]="removeLabel(i)"
                [attr.title]="removeLabel(i)"
                (click)="removeTier(i)"
              >
                <svg lucideTrash2></svg>
              </button>
            </li>
          }
        </ol>
        @if (message('tiers'); as m) {
          <p [id]="ids.tiers + '-error'" class="field-error">{{ m }}</p>
        }
        <button
          type="button"
          class="btn btn-secondary btn-sm mt-3"
          [disabled]="tiers.length >= maxTiers"
          (click)="addTier()"
        >
          <svg lucidePlus></svg>{{ text.addTier }}
        </button>
      </fieldset>

      <fieldset
        class="mt-6 border-t border-border pt-4"
        formGroupName="limits"
        [attr.aria-describedby]="
          ids.limits + '-hint' + (message('limits') ? ' ' + ids.limits + '-error' : '')
        "
      >
        <legend class="pr-2 text-sm font-semibold">{{ text.limits }}</legend>
        <p [id]="ids.limits + '-hint'" class="text-xs text-muted-foreground">
          {{ text.limitsHint }}
        </p>
        <div class="mt-3 grid gap-3 sm:grid-cols-4" [id]="ids.limits">
          @for (key of limitKeys; track key) {
            <div>
              <label class="field-label" [for]="'plan-limit-' + key">{{
                text.limitNames[key]
              }}</label>
              <input
                [id]="'plan-limit-' + key"
                class="input font-mono"
                inputmode="numeric"
                autocomplete="off"
                [formControlName]="key"
                [placeholder]="text.unlimited"
                [attr.aria-invalid]="!!limitMessage(key)"
                [attr.aria-describedby]="limitMessage(key) ? 'plan-limit-' + key + '-error' : null"
              />
              @if (limitMessage(key); as m) {
                <p [id]="'plan-limit-' + key + '-error'" class="field-error">{{ m }}</p>
              }
            </div>
          }
        </div>
        @if (message('limits'); as m) {
          <p [id]="ids.limits + '-error'" class="field-error">{{ m }}</p>
        }
      </fieldset>

      <fieldset class="mt-6 border-t border-border pt-4" formGroupName="features">
        <legend class="pr-2 text-sm font-semibold">{{ text.features }}</legend>
        <p class="text-xs text-muted-foreground">{{ text.featuresHint }}</p>
        <div class="mt-3 space-y-2" [id]="ids.features">
          @for (key of featureKeys; track key) {
            <label class="flex items-center gap-2 text-sm">
              <input
                type="checkbox"
                class="size-4 accent-[var(--primary)]"
                [formControlName]="key"
                [attr.data-testid]="'plan-feature-' + key"
              />
              {{ featureName(key) }}
            </label>
          }
        </div>
        @if (message('features'); as m) {
          <p class="field-error">{{ m }}</p>
        }
      </fieldset>

      <div class="mt-6 grid gap-4 border-t border-border pt-4 sm:grid-cols-2">
        <div>
          <label class="field-label" [for]="ids.trialDays">{{ text.trialDays }}</label>
          <input
            [id]="ids.trialDays"
            class="input font-mono"
            inputmode="numeric"
            autocomplete="off"
            formControlName="trialDays"
            [attr.aria-invalid]="!!message('trialDays')"
            [attr.aria-describedby]="
              ids.trialDays + '-hint' + (message('trialDays') ? ' ' + ids.trialDays + '-error' : '')
            "
          />
          <p [id]="ids.trialDays + '-hint'" class="mt-1.5 text-xs text-muted-foreground">
            {{ text.trialDaysHint }}
          </p>
          @if (message('trialDays'); as m) {
            <p [id]="ids.trialDays + '-error'" class="field-error">{{ m }}</p>
          }
        </div>
        <div>
          <label class="mt-7 flex items-center gap-2 text-sm font-medium">
            <input
              type="checkbox"
              role="switch"
              class="size-4 accent-[var(--primary)]"
              formControlName="isDefault"
              aria-describedby="plan-default-hint"
              [attr.aria-checked]="form.controls.isDefault.value"
            />
            {{ text.isDefault }}
          </label>
          <p id="plan-default-hint" class="mt-1.5 text-xs text-muted-foreground">
            {{ text.isDefaultHint }}
          </p>
        </div>
      </div>

      <div class="mt-6 flex flex-wrap justify-end gap-2">
        <button type="button" class="btn btn-secondary" (click)="ref.close()">
          {{ actions.cancel }}
        </button>
        <button type="submit" class="btn btn-primary" [disabled]="saving()">
          {{ actions.save }}
        </button>
      </div>
    </form>
  `,
})
export class PlanFormDialog {
  private readonly api = inject(Api);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly fb = inject(FormBuilder).nonNullable;
  protected readonly ref = inject<DialogRef<PlanDto>>(DialogRef);
  protected readonly plan = inject<PlanDto | null>(DIALOG_DATA, { optional: true }) ?? null;

  protected readonly text = ui.plans;
  protected readonly actions = ui.actions;
  protected readonly ids = ids;
  protected readonly titleId = PLAN_FORM_TITLE_ID;
  protected readonly periods: BillingPeriod[] = ['Monthly', 'Yearly'];
  protected readonly limitKeys = LIMIT_KEYS;
  protected readonly featureKeys = PLAN_FEATURES;
  protected readonly maxTiers = MAX_TIERS;
  protected readonly saving = signal(false);
  private readonly submitted = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly form = this.fb.group({
    code: [
      this.plan?.code ?? '',
      this.plan
        ? []
        : [Validators.required, Validators.pattern(SLUG_PATTERN), Validators.minLength(3)],
    ],
    name: [this.plan?.name ?? '', [Validators.required, Validators.maxLength(100)]],
    description: [this.plan?.description ?? '', Validators.maxLength(500)],
    billingPeriod: [this.plan?.billingPeriod ?? ('Monthly' as BillingPeriod)],
    basePrice: [moneyInputText(this.plan?.basePrice.amount), [Validators.required, moneyText]],
    tiers: new FormArray<TierGroup>(
      (this.plan?.tiers.length ? this.plan.tiers : [{ upToStudents: null, price: money('0') }]).map(
        (t) =>
          this.tier(
            t.upToStudents === null ? '' : String(t.upToStudents),
            moneyInputText(t.price.amount),
          ),
      ),
    ),
    limits: limitsGroup(this.plan?.limits ?? null),
    features: this.fb.group(
      Object.fromEntries(
        PLAN_FEATURES.map((key) => [key, this.plan?.features.includes(key) ?? false]),
      ) as Record<(typeof PLAN_FEATURES)[number], boolean>,
    ),
    trialDays: [
      String(this.plan?.trialDays ?? 14),
      [Validators.required, Validators.pattern(/^\d+$/), Validators.max(MAX_TRIAL_DAYS)],
    ],
    isDefault: [this.plan?.isDefault ?? false],
  });

  private readonly server = new ServerFieldErrors<Field>(
    {
      code: 'code',
      name: 'name',
      description: 'description',
      basePrice: 'basePrice',
      tiers: 'tiers',
      limits: 'limits',
      features: 'features',
      trialDays: 'trialDays',
    },
    {
      'Plan.CodeTaken': 'code',
      'Plan.InvalidTiers': 'tiers',
      'Plan.InvalidLimits': 'limits',
      'Plan.UnknownFeature': 'features',
    },
  );

  constructor() {
    this.server.watch(
      {
        code: this.form.controls.code,
        name: this.form.controls.name,
        description: this.form.controls.description,
        basePrice: this.form.controls.basePrice,
        tiers: this.form.controls.tiers,
        limits: this.form.controls.limits,
        features: this.form.controls.features,
        trialDays: this.form.controls.trialDays,
      },
      inject(DestroyRef),
    );
  }

  protected get tiers(): FormArray<TierGroup> {
    return this.form.controls.tiers;
  }

  private tier(upTo: string, price: string): TierGroup {
    return this.fb.group({
      upTo: [upTo, positiveWhole],
      price: [price, [Validators.required, moneyText]],
    });
  }

  protected addTier(): void {
    if (this.tiers.length >= MAX_TIERS) {
      return;
    }
    // The new tier goes last (unlimited); the previous last one now needs a bound.
    this.tiers.push(this.tier('', ''));
  }

  protected removeTier(index: number): void {
    if (this.tiers.length > 1) {
      this.tiers.removeAt(index);
    }
  }

  protected tierLabel(index: number): string {
    return interpolate(this.text.tierLabel, { n: index + 1 });
  }

  protected removeLabel(index: number): string {
    return interpolate(this.text.removeTier, { n: index + 1 });
  }

  protected featureName(key: string): string {
    return ui.schoolFeatures.names[key] ?? key;
  }

  private shown(control: AbstractControl): boolean {
    return this.submitted() || control.touched || control.dirty;
  }

  protected message(field: Field): string | null {
    const server = this.server.get(field);
    if (server) {
      return server;
    }
    if (field === 'tiers') {
      return this.submitted() && !this.tiersIncrease() ? errorMessages['Plan.InvalidTiers'] : null;
    }
    if (field === 'limits' || field === 'features') {
      return null;
    }
    const control = this.form.controls[field];
    if (!this.shown(control) || control.valid) {
      return null;
    }
    if (control.hasError('required')) {
      return errorMessages['Field.Required'];
    }
    if (control.hasError('maxlength')) {
      return errorMessages['Field.TooLong'];
    }
    if (field === 'code') {
      return errorMessages['Slug.Invalid'];
    }
    if (field === 'basePrice') {
      return errorMessages['Money.Invalid'];
    }
    return errorMessages['Field.Invalid'];
  }

  protected tierMessage(index: number, field: 'upTo' | 'price'): string | null {
    const group = this.tiers.at(index);
    if (!group) {
      return null;
    }
    const control = group.controls[field];
    if (!this.shown(control)) {
      return null;
    }
    const last = index === this.tiers.length - 1;
    if (field === 'upTo') {
      if (last) {
        return null;
      }
      if (control.value.trim() === '') {
        return errorMessages['Field.Required'];
      }
      return control.valid ? null : errorMessages['Field.Invalid'];
    }
    if (control.hasError('required')) {
      return errorMessages['Field.Required'];
    }
    return control.valid ? null : errorMessages['Money.Invalid'];
  }

  protected limitMessage(key: LimitKey): string | null {
    const control = this.form.controls.limits.controls[key];
    return this.shown(control) && control.invalid ? errorMessages['Plan.InvalidLimits'] : null;
  }

  /** Every bound but the last is set, and the bounds increase (Plan.AreValidTiers). */
  private tiersIncrease(): boolean {
    const bounds = this.tiers.controls.slice(0, -1).map((t) => t.controls.upTo.value.trim());
    if (bounds.some((b) => b === '' || !/^\d+$/.test(b))) {
      return true; // reported on the field itself
    }
    return bounds.every((b, i) => i === 0 || Number(b) > Number(bounds[i - 1]));
  }

  private clientValid(): boolean {
    const boundsSet = this.tiers.controls
      .slice(0, -1)
      .every((t) => t.controls.upTo.value.trim() !== '');
    const pricesFit = this.tiers.controls.every((t) => {
      const parsed = parseMoneyInput(t.controls.price.value);
      return parsed !== null && toKurus(parsed) >= 0n;
    });
    return this.form.valid && boundsSet && pricesFit && this.tiersIncrease();
  }

  private input(): PlanInput {
    const v = this.form.getRawValue();
    const last = v.tiers.length - 1;
    return {
      name: v.name.trim(),
      description: v.description.trim() === '' ? null : v.description.trim(),
      billingPeriod: v.billingPeriod,
      basePrice: money(parseMoneyInput(v.basePrice)!),
      tiers: v.tiers.map((t, i) => ({
        upToStudents: i === last ? null : Number(t.upTo.trim()),
        price: money(parseMoneyInput(t.price)!),
      })),
      limits: limitsValue(this.form.controls.limits),
      features: PLAN_FEATURES.filter((key) => v.features[key]),
      trialDays: Number(v.trialDays),
      isDefault: v.isDefault,
    };
  }

  protected async save(): Promise<void> {
    if (this.saving()) {
      return;
    }
    this.submitted.set(true);
    if (!this.clientValid()) {
      this.form.markAllAsTouched();
      this.focusFirstInvalid();
      return;
    }
    this.saving.set(true);
    this.error.set(null);
    this.server.reset();
    try {
      const saved = this.plan
        ? await this.api.invoke(apiV1PlatformPlansIdPut, { id: this.plan.id, body: this.input() })
        : await this.api.invoke(apiV1PlatformPlansPost, {
            body: { code: this.form.controls.code.value.trim(), ...this.input() },
          });
      this.ref.close(saved);
    } catch (err) {
      const problem = withoutPlanPrefix(toProblem(err));
      this.server.apply(problem);
      this.error.set(problemMessage(problem));
      this.saving.set(false);
      this.focusFirstInvalid();
    }
  }

  private focusFirstInvalid(): void {
    const tierFields: (readonly [string, boolean])[] = this.tiers.controls.flatMap((_, i) => [
      [`plan-tier-up-${i}`, !!this.tierMessage(i, 'upTo')] as const,
      [`plan-tier-price-${i}`, !!this.tierMessage(i, 'price')] as const,
    ]);
    const limitFields = LIMIT_KEYS.map(
      (key) => [`plan-limit-${key}`, !!this.limitMessage(key)] as const,
    );
    focusFirstInvalid(this.host.nativeElement, [
      [ids.name, !!this.message('name')],
      [ids.code, !!this.message('code')],
      [ids.description, !!this.message('description')],
      [ids.basePrice, !!this.message('basePrice')],
      ...tierFields,
      ...(this.message('tiers') ? [[`plan-tier-up-0`, true] as const] : []),
      ...limitFields,
      ...(this.message('limits') ? [[`plan-limit-students`, true] as const] : []),
      [ids.trialDays, !!this.message('trialDays')],
    ]);
  }
}

/** The create and update commands nest the plan (`plan.name`); the fields here are flat. */
function withoutPlanPrefix(problem: ApiProblem): ApiProblem {
  if (!problem.errors) {
    return problem;
  }
  return {
    ...problem,
    errors: Object.fromEntries(
      Object.entries(problem.errors).map(([key, codes]) => [key.replace(/^plan\./, ''), codes]),
    ),
  };
}
