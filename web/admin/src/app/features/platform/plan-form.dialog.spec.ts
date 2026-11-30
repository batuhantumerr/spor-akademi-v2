import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { PlanDto } from '../../api/models';
import { errorMessages, interpolate, ui } from '../../core/i18n/tr';
import { planOf } from '../subscription/subscription-fixtures';
import { PlanFormDialog } from './plan-form.dialog';

async function settle(fixture: ComponentFixture<unknown>): Promise<void> {
  await new Promise((resolve) => setTimeout(resolve));
  fixture.detectChanges();
}

describe('PlanFormDialog (S-06)', () => {
  let fixture: ComponentFixture<PlanFormDialog>;
  let backend: HttpTestingController;
  let root: HTMLElement;
  const close = vi.fn();

  async function open(data: PlanDto | null): Promise<void> {
    close.mockReset();
    TestBed.configureTestingModule({
      imports: [PlanFormDialog],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: DIALOG_DATA, useValue: data },
        { provide: DialogRef, useValue: { close } },
      ],
    });
    fixture = TestBed.createComponent(PlanFormDialog);
    backend = TestBed.inject(HttpTestingController);
    root = fixture.nativeElement as HTMLElement;
    document.body.appendChild(root);
    await settle(fixture);
  }

  afterEach(() => {
    root.remove();
    backend.verify();
  });

  const input = (id: string) => root.querySelector(`#${id}`) as HTMLInputElement;
  async function type(id: string, value: string): Promise<void> {
    input(id).value = value;
    input(id).dispatchEvent(new Event('input'));
    await settle(fixture);
  }
  async function submit(): Promise<void> {
    (root.querySelector('form') as HTMLFormElement).requestSubmit();
    await settle(fixture);
  }
  function clickButton(text: string): void {
    const button = [...root.querySelectorAll('button')].find((b) =>
      b.textContent?.includes(text),
    ) as HTMLButtonElement;
    button.click();
  }

  it('creates a plan with tiers, limits, features and the default mark', async () => {
    await open(null);
    await type('plan-name', 'Standart');
    await type('plan-code', 'standart');
    await type('plan-base-price', '1.250,50');
    await type('plan-tier-price-0', '0');
    clickButton(ui.plans.addTier);
    await settle(fixture);
    expect(root.querySelectorAll('[data-testid="plan-tier"]').length).toBe(2);
    await type('plan-tier-up-0', '50');
    await type('plan-tier-price-1', '500');
    await type('plan-limit-students', '200');
    (root.querySelector('[data-testid="plan-feature-reports"]') as HTMLInputElement).click();
    (root.querySelector('input[role="switch"]') as HTMLInputElement).click();
    await settle(fixture);
    await submit();

    const post = backend.expectOne('/api/v1/platform/plans');
    expect(post.request.body).toEqual({
      code: 'standart',
      name: 'Standart',
      description: null,
      billingPeriod: 'Monthly',
      basePrice: { amount: '1250.50', currency: 'TRY' },
      tiers: [
        { upToStudents: 50, price: { amount: '0.00', currency: 'TRY' } },
        { upToStudents: null, price: { amount: '500.00', currency: 'TRY' } },
      ],
      limits: { students: 200, coaches: null, groups: null, storageMb: null },
      features: ['reports'],
      trialDays: 14,
      isDefault: true,
    });
    post.flush(planOf());
    await settle(fixture);
    expect(close).toHaveBeenCalledWith(planOf());
  });

  it('names the tier rows and their remove buttons; the last tier is unlimited', async () => {
    await open(planOf());
    const rows = root.querySelectorAll('[data-testid="plan-tier"]');
    expect(rows[0].getAttribute('aria-label')).toBe(interpolate(ui.plans.tierLabel, { n: 1 }));
    expect(input('plan-tier-up-1').value).toBe(ui.plans.tierUnlimited);
    expect(input('plan-tier-up-1').readOnly).toBe(true);
    const remove = root.querySelector(
      `button[aria-label="${interpolate(ui.plans.removeTier, { n: 1 })}"]`,
    ) as HTMLButtonElement;
    remove.click();
    await settle(fixture);
    expect(root.querySelectorAll('[data-testid="plan-tier"]').length).toBe(1);
  });

  it('checks the fields before calling the API', async () => {
    await open(null);
    clickButton(ui.plans.addTier);
    await settle(fixture);
    await type('plan-limit-groups', '0');
    await submit();

    backend.expectNone('/api/v1/platform/plans');
    expect(input('plan-name').getAttribute('aria-invalid')).toBe('true');
    expect(root.querySelector('#plan-base-price-error')?.textContent).toContain(
      errorMessages['Field.Required'],
    );
    expect(root.querySelector('#plan-tier-up-0-error')?.textContent).toContain(
      errorMessages['Field.Required'],
    );
    expect(root.querySelector('#plan-limit-groups-error')?.textContent).toContain(
      errorMessages['Plan.InvalidLimits'],
    );
    expect(document.activeElement).toBe(input('plan-name'));
  });

  it('refuses tier bounds that do not increase', async () => {
    await open(
      planOf({
        tiers: [
          { upToStudents: 50, price: { amount: '0.00', currency: 'TRY' } },
          { upToStudents: 40, price: { amount: '100.00', currency: 'TRY' } },
          { upToStudents: null, price: { amount: '200.00', currency: 'TRY' } },
        ],
      }),
    );
    await submit();
    backend.expectNone('/api/v1/platform/plans/p1');
    expect(root.querySelector('#plan-tiers-error')?.textContent).toContain(
      errorMessages['Plan.InvalidTiers'],
    );
  });

  it('edits a plan without its code and shows the API field errors on the fields', async () => {
    await open(planOf());
    expect(input('plan-code').readOnly).toBe(true);
    expect(root.textContent).toContain(ui.plans.editNote);
    expect(input('plan-base-price').value).toBe('1.000,00');

    await type('plan-name', 'Standart+');
    await submit();
    const put = backend.expectOne('/api/v1/platform/plans/p1');
    expect(put.request.method).toBe('PUT');
    expect(put.request.body).not.toHaveProperty('code');
    expect((put.request.body as { name: string }).name).toBe('Standart+');
    put.flush(
      {
        code: 'Validation.Failed',
        errors: { 'plan.name': ['Field.TooLong'], 'plan.limits': ['Plan.InvalidLimits'] },
      },
      { status: 400, statusText: 'Bad Request' },
    );
    await settle(fixture);

    expect(root.querySelector('#plan-name-error')?.textContent).toContain(
      errorMessages['Field.TooLong'],
    );
    expect(root.querySelector('#plan-limits-error')?.textContent).toContain(
      errorMessages['Plan.InvalidLimits'],
    );
    expect(close).not.toHaveBeenCalled();
  });

  it('puts a taken code on the code field', async () => {
    await open(null);
    await type('plan-name', 'Standart');
    await type('plan-code', 'standart');
    await type('plan-base-price', '100');
    await type('plan-tier-price-0', '0');
    await submit();
    backend
      .expectOne('/api/v1/platform/plans')
      .flush({ code: 'Plan.CodeTaken' }, { status: 409, statusText: 'Conflict' });
    await settle(fixture);

    expect(root.querySelector('#plan-code-error')?.textContent).toContain(
      errorMessages['Plan.CodeTaken'],
    );
    expect(document.activeElement).toBe(input('plan-code'));
  });
});
