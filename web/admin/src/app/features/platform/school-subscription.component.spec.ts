import { Dialog } from '@angular/cdk/dialog';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';

import { PlanDto, SubscriptionDto } from '../../api/models';
import { errorMessages, interpolate, ui } from '../../core/i18n/tr';
import { ConfirmService } from '../../shared/ui/confirm-dialog.component';
import { ToastService } from '../../shared/ui/toast.service';
import { chargeOf, planOf, subscriptionOf } from '../subscription/subscription-fixtures';
import { SchoolSubscriptionComponent } from './school-subscription.component';
import {
  ChangePlanDialog,
  ReasonData,
  ReasonDialog,
  RecordSubscriptionPaymentDialog,
} from './subscription-dialogs';

async function settle(fixture: ComponentFixture<unknown>): Promise<void> {
  await new Promise((resolve) => setTimeout(resolve));
  fixture.detectChanges();
}

describe('SchoolSubscriptionComponent (S-06)', () => {
  let fixture: ComponentFixture<SchoolSubscriptionComponent>;
  let backend: HttpTestingController;
  let root: HTMLElement;
  const open = vi.fn();
  const confirm = vi.fn<() => Promise<boolean>>();
  const toasts = { success: vi.fn(), error: vi.fn() };

  async function setup(subscription: SubscriptionDto | null, plans: PlanDto[]): Promise<void> {
    open.mockReset();
    confirm.mockReset().mockResolvedValue(true);
    toasts.success.mockReset();
    toasts.error.mockReset();
    TestBed.configureTestingModule({
      imports: [SchoolSubscriptionComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: Dialog, useValue: { open } },
        { provide: ConfirmService, useValue: { confirm } },
        { provide: ToastService, useValue: toasts },
      ],
    });
    fixture = TestBed.createComponent(SchoolSubscriptionComponent);
    fixture.componentRef.setInput('schoolId', 's1');
    backend = TestBed.inject(HttpTestingController);
    root = fixture.nativeElement as HTMLElement;
    document.body.appendChild(root);
    fixture.detectChanges();
    await settle(fixture);
    const get = backend.expectOne('/api/v1/platform/schools/s1/subscription');
    if (subscription) {
      get.flush(subscription);
    } else {
      get.flush({ code: 'Subscription.NotFound' }, { status: 404, statusText: 'Not Found' });
    }
    backend.expectOne('/api/v1/platform/plans').flush(plans);
    await settle(fixture);
  }

  afterEach(() => {
    root.remove();
    backend.verify();
  });

  const button = (text: string) =>
    [...root.querySelectorAll('button')].find(
      (b) => b.textContent?.trim() === text,
    ) as HTMLButtonElement;

  it('starts a subscription without a trial on the chosen plan', async () => {
    await setup(null, [
      planOf({ id: 'p1', name: 'Temel' }),
      planOf({ id: 'p2', name: 'Pro', isDefault: true }),
      planOf({ id: 'p3', name: 'Eski', status: 'Archived' }),
    ]);

    expect(root.textContent).toContain(ui.subscriptionAdmin.none);
    const select = root.querySelector('#start-plan') as HTMLSelectElement;
    expect(select.value).toBe('p2');
    expect([...select.options].map((o) => o.textContent?.trim())).toEqual(['Temel', 'Pro']);
    const trial = root.querySelector('#start-trial-days') as HTMLInputElement;
    trial.value = '0';
    trial.dispatchEvent(new Event('input'));
    button(ui.subscriptionAdmin.start).click();
    await settle(fixture);

    const post = backend.expectOne('/api/v1/platform/schools/s1/subscription');
    expect(post.request.method).toBe('POST');
    expect(post.request.body).toEqual({ planId: 'p2', trialDays: 0, autoRenew: true });
    post.flush(subscriptionOf());
    await settle(fixture);

    expect(toasts.success).toHaveBeenCalledWith(ui.subscriptionAdmin.started);
    expect(root.querySelector('[data-testid="subscription-plan"]')?.textContent).toContain(
      'Standart',
    );
  });

  it('asks for a plan first when there is none', async () => {
    await setup(null, [planOf({ status: 'Archived' })]);
    expect(root.querySelector('#start-plan')).toBeNull();
    expect(root.textContent).toContain(ui.subscriptionAdmin.noPlans);
    expect(root.querySelector('a')?.getAttribute('href')).toBe('/platform/plans');
  });

  it('shows status, access, period, usage and charges', async () => {
    await setup(
      subscriptionOf({
        access: {
          access: 'Warning',
          reason: 'Overdue',
          since: '2026-11-02',
          readOnlyFrom: '2026-11-08',
        },
      }),
      [planOf()],
    );

    expect(root.querySelector('[data-testid="subscription-status"]')?.textContent).toContain(
      ui.subscription.statuses['Active'],
    );
    expect(root.querySelector('[data-testid="subscription-access"]')?.textContent).toContain(
      ui.subscription.accesses['Warning'],
    );
    expect(root.textContent).toContain(ui.subscription.reasons['Overdue']);
    expect(root.textContent).toContain('08.11.2026');
    expect(root.textContent).toContain('01.11.2026 – 30.11.2026');
    const groups = root.querySelector('[data-testid="usage-Groups"]') as HTMLElement;
    expect(groups.textContent).toContain('18 / 20');
    expect(groups.textContent).toContain(ui.subscription.levels['Near']);
    expect(groups.querySelector('progress')?.getAttribute('aria-valuetext')).toBe('18 / 20');
    expect(root.querySelector('[data-testid="usage-Coaches"]')?.textContent).toContain(
      interpolate(ui.subscription.usageUnlimited, { used: '3' }),
    );
    expect(root.querySelector('[data-testid="usage-Coaches"] progress')).toBeNull();
    expect(root.textContent).toContain(ui.subscriptionAdmin.visibleToSchool);
    expect(root.querySelector('caption')?.textContent).toContain(ui.subscription.chargesCaption);
  });

  it('opens the payment dialog for an open charge and shows the result', async () => {
    await setup(subscriptionOf(), [planOf()]);
    const paid = subscriptionOf({
      charges: [
        chargeOf({
          isPaid: true,
          paid: { amount: '1000.00', currency: 'TRY' },
          balance: { amount: '0.00', currency: 'TRY' },
          payments: [
            {
              id: 'pay1',
              amount: { amount: '1000.00', currency: 'TRY' },
              paidOn: '2026-11-30',
              method: 'BankTransfer',
              reference: 'EFT-1',
              note: 'Kasım',
              voidedAt: null,
              voidReason: null,
            },
          ],
        }),
      ],
    });
    open.mockReturnValue({ closed: of(paid) });

    const record = root.querySelector(
      `button[aria-label="${interpolate(ui.subscriptionAdmin.recordPaymentFor, { period: '01.11.2026 – 30.11.2026' })}"]`,
    ) as HTMLButtonElement;
    record.click();
    await settle(fixture);

    expect(open).toHaveBeenCalledWith(
      RecordSubscriptionPaymentDialog,
      expect.objectContaining({
        data: { schoolId: 's1', charge: chargeOf(), today: '2026-11-30' },
      }),
    );
    expect(toasts.success).toHaveBeenCalledWith(ui.subscriptionAdmin.paymentRecorded);
    const row = root.querySelector('[data-testid="charge-2026-11-01"]') as HTMLElement;
    expect(row.textContent).toContain(ui.subscription.paidState);
    expect(row.textContent).toContain(ui.subscription.methods['BankTransfer']);
    expect(row.textContent).toContain(interpolate(ui.subscription.note, { note: 'Kasım' }));
    expect(
      row.querySelector(`button[aria-label^="${ui.subscriptionAdmin.recordPayment}"]`),
    ).toBeNull();
  });

  it('voids a charge with a required reason through the reason dialog', async () => {
    await setup(subscriptionOf(), [planOf()]);
    open.mockReturnValue({ closed: of(undefined) });

    button(ui.subscriptionAdmin.voidCharge).click();
    await settle(fixture);

    const [component, config] = open.mock.calls[0] as [unknown, { data: ReasonData }];
    expect(component).toBe(ReasonDialog);
    expect(config.data.required).toBe(true);
    // The dialog runs the call; check it reaches the right endpoint.
    const done = config.data.run('Ücretsiz dönem');
    const post = backend.expectOne('/api/v1/platform/schools/s1/subscription/charges/c1/void');
    expect(post.request.body).toEqual({ reason: 'Ücretsiz dönem' });
    post.flush(subscriptionOf());
    await done;
  });

  it('renews after confirmation and reports an error', async () => {
    await setup(subscriptionOf(), [planOf()]);

    button(ui.subscriptionAdmin.renew).click();
    await settle(fixture);
    expect(confirm).toHaveBeenCalledWith(
      expect.objectContaining({
        message: interpolate(ui.subscriptionAdmin.renewText, { price: '₺1.000,00' }),
      }),
    );
    backend
      .expectOne('/api/v1/platform/schools/s1/subscription/renew')
      .flush({ code: 'Subscription.Suspended' }, { status: 422, statusText: 'Unprocessable' });
    await settle(fixture);
    expect(toasts.error).toHaveBeenCalledWith(errorMessages['Subscription.Suspended']);
  });

  it('offers resume instead of suspend, and reactivate instead of cancel', async () => {
    await setup(
      subscriptionOf({
        status: 'Suspended',
        cancelledOn: '2026-11-20',
        suspendedAt: '2026-11-21T10:00:00Z',
        suspensionReason: 'Ödeme yok',
      }),
      [planOf()],
    );
    expect(button(ui.subscriptionAdmin.suspend)).toBeUndefined();
    expect(button(ui.subscriptionAdmin.cancel)).toBeUndefined();
    expect(button(ui.subscriptionAdmin.renew)).toBeUndefined();
    expect(root.textContent).toContain('Ödeme yok');

    button(ui.subscriptionAdmin.resume).click();
    await settle(fixture);
    backend
      .expectOne('/api/v1/platform/schools/s1/subscription/resume')
      .flush(subscriptionOf({ cancelledOn: '2026-11-20', status: 'Cancelled' }));
    await settle(fixture);
    expect(toasts.success).toHaveBeenCalledWith(ui.subscriptionAdmin.resumed);

    button(ui.subscriptionAdmin.reactivate).click();
    await settle(fixture);
    backend
      .expectOne('/api/v1/platform/schools/s1/subscription/reactivate')
      .flush(subscriptionOf());
    await settle(fixture);
    expect(button(ui.subscriptionAdmin.cancel)).toBeDefined();
  });

  it('changes the plan through the dialog with the active plans', async () => {
    await setup(subscriptionOf(), [planOf(), planOf({ id: 'p2', name: 'Pro' })]);
    open.mockReturnValue({ closed: of(subscriptionOf({ planId: 'p2', planName: 'Pro' })) });

    button(ui.subscriptionAdmin.changePlan).click();
    await settle(fixture);

    expect(open).toHaveBeenCalledWith(
      ChangePlanDialog,
      expect.objectContaining({
        data: expect.objectContaining({ currentPlanId: 'p1' }),
      }),
    );
    expect(root.querySelector('[data-testid="subscription-plan"]')?.textContent).toContain('Pro');
  });
});
