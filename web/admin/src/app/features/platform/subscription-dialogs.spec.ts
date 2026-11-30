import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { Type } from '@angular/core';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { errorMessages, ui } from '../../core/i18n/tr';
import { chargeOf, planOf, subscriptionOf } from '../subscription/subscription-fixtures';
import {
  ChangePlanDialog,
  ReasonData,
  ReasonDialog,
  RecordSubscriptionPaymentDialog,
  SubscriptionSettingsDialog,
  TrialEndDialog,
} from './subscription-dialogs';

async function settle(fixture: ComponentFixture<unknown>): Promise<void> {
  await new Promise((resolve) => setTimeout(resolve));
  fixture.detectChanges();
}

describe('subscription dialogs (S-06)', () => {
  let fixture: ComponentFixture<unknown>;
  let backend: HttpTestingController;
  let root: HTMLElement;
  const close = vi.fn();

  async function open<T>(component: Type<T>, data: unknown): Promise<void> {
    close.mockReset();
    TestBed.configureTestingModule({
      imports: [component],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: DIALOG_DATA, useValue: data },
        { provide: DialogRef, useValue: { close } },
      ],
    });
    fixture = TestBed.createComponent(component);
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

  describe('RecordSubscriptionPaymentDialog', () => {
    const data = { schoolId: 's1', charge: chargeOf(), today: '2026-11-30' };

    it('starts with the balance and today, says the note is visible to the school, and records', async () => {
      await open(RecordSubscriptionPaymentDialog, data);
      expect(input('sub-pay-amount').value).toBe('1.000,00');
      expect(input('sub-pay-paid-on').value).toBe('2026-11-30');
      expect(root.textContent).toContain(ui.subscriptionAdmin.visibleToSchool);
      expect(input('sub-pay-note').getAttribute('aria-describedby')).toContain('sub-pay-visible');

      await type('sub-pay-amount', '400');
      (input('sub-pay-method') as unknown as HTMLSelectElement).value = 'Cash';
      input('sub-pay-method').dispatchEvent(new Event('change'));
      await type('sub-pay-reference', ' MAKBUZ-7 ');
      await submit();

      const post = backend.expectOne(
        '/api/v1/platform/schools/s1/subscription/charges/c1/payments',
      );
      expect(post.request.body).toEqual({
        amount: { amount: '400.00', currency: 'TRY' },
        paidOn: '2026-11-30',
        method: 'Cash',
        reference: 'MAKBUZ-7',
        note: null,
      });
      post.flush(subscriptionOf());
      await settle(fixture);
      expect(close).toHaveBeenCalledWith(subscriptionOf());
    });

    it('puts an amount above the balance on the amount field', async () => {
      await open(RecordSubscriptionPaymentDialog, data);
      await type('sub-pay-amount', '5000');
      await submit();
      backend
        .expectOne('/api/v1/platform/schools/s1/subscription/charges/c1/payments')
        .flush(
          { code: 'Subscription.PaymentExceedsBalance' },
          { status: 422, statusText: 'Unprocessable' },
        );
      await settle(fixture);

      expect(root.querySelector('#sub-pay-amount-error')?.textContent).toContain(
        errorMessages['Subscription.PaymentExceedsBalance'],
      );
      expect(document.activeElement).toBe(input('sub-pay-amount'));
      expect(close).not.toHaveBeenCalled();
    });

    it('refuses a zero or unreadable amount without calling the API', async () => {
      await open(RecordSubscriptionPaymentDialog, data);
      await type('sub-pay-amount', '0');
      await submit();
      expect(root.querySelector('#sub-pay-amount-error')).not.toBeNull();
      await type('sub-pay-amount', 'abc');
      await submit();
      expect(root.querySelector('#sub-pay-amount-error')?.textContent).toContain(
        errorMessages['Money.Invalid'],
      );
      backend.expectNone('/api/v1/platform/schools/s1/subscription/charges/c1/payments');
    });
  });

  describe('ReasonDialog', () => {
    it('requires a reason when asked to, then runs the action', async () => {
      const run = vi.fn().mockResolvedValue(subscriptionOf());
      const data: ReasonData = {
        title: 'Tahakkuku iptal et',
        message: 'Metin',
        label: ui.subscriptionAdmin.reason,
        hint: ui.subscriptionAdmin.visibleToSchool,
        required: true,
        confirmLabel: ui.subscriptionAdmin.voidCharge,
        run,
      };
      await open(ReasonDialog, data);
      await submit();
      expect(run).not.toHaveBeenCalled();
      expect(root.querySelector('#reason-error')?.textContent).toContain(
        errorMessages['Field.Required'],
      );
      expect(input('reason-text').getAttribute('aria-describedby')).toBe(
        'reason-hint reason-error',
      );

      await type('reason-text', ' Ücretsiz dönem ');
      await submit();
      expect(run).toHaveBeenCalledWith('Ücretsiz dönem');
      expect(close).toHaveBeenCalledWith(subscriptionOf());
    });

    it('sends no reason when it is optional and left empty', async () => {
      const run = vi.fn().mockResolvedValue(subscriptionOf());
      await open(ReasonDialog, {
        title: 't',
        message: 'm',
        label: ui.subscriptionAdmin.reasonOptional,
        required: false,
        confirmLabel: ui.subscriptionAdmin.suspend,
        destructive: true,
        run,
      } satisfies ReasonData);
      await submit();
      expect(run).toHaveBeenCalledWith(null);
    });
  });

  describe('SubscriptionSettingsDialog', () => {
    it('saves auto-renew, a custom price and custom limits', async () => {
      await open(SubscriptionSettingsDialog, { schoolId: 's1', subscription: subscriptionOf() });
      expect(input('settings-limit-students')).toBeNull();

      (root.querySelector('input[role="switch"]') as HTMLInputElement).click();
      await type('settings-custom-price', '750');
      (root.querySelectorAll('input[type="checkbox"]')[1] as HTMLInputElement).click();
      await settle(fixture);
      expect(input('settings-limit-students').value).toBe('200');
      await type('settings-limit-groups', '');
      await submit();

      const put = backend.expectOne('/api/v1/platform/schools/s1/subscription/settings');
      expect(put.request.body).toEqual({
        autoRenew: false,
        customPrice: { amount: '750.00', currency: 'TRY' },
        customLimits: { students: 200, coaches: null, groups: null, storageMb: null },
      });
      put.flush(subscriptionOf());
      await settle(fixture);
      expect(close).toHaveBeenCalled();
    });

    it('clears the custom price and limits', async () => {
      await open(SubscriptionSettingsDialog, {
        schoolId: 's1',
        subscription: subscriptionOf({
          customPrice: { amount: '750.00', currency: 'TRY' },
          customLimits: { students: 10, coaches: null, groups: null, storageMb: null },
        }),
      });
      expect(input('settings-custom-price').value).toBe('750,00');
      await type('settings-custom-price', '');
      (root.querySelectorAll('input[type="checkbox"]')[1] as HTMLInputElement).click();
      await settle(fixture);
      await submit();

      const put = backend.expectOne('/api/v1/platform/schools/s1/subscription/settings');
      expect(put.request.body).toEqual({ autoRenew: true, customPrice: null, customLimits: null });
      put.flush(subscriptionOf());
    });
  });

  describe('ChangePlanDialog', () => {
    it('sends the new plan', async () => {
      await open(ChangePlanDialog, {
        schoolId: 's1',
        currentPlanId: 'p1',
        plans: [planOf(), planOf({ id: 'p2', name: 'Pro' })],
      });
      const select = root.querySelector('#change-plan-select') as HTMLSelectElement;
      expect(select.value).toBe('p1');
      select.value = 'p2';
      select.dispatchEvent(new Event('change'));
      await settle(fixture);
      await submit();

      const put = backend.expectOne('/api/v1/platform/schools/s1/subscription/plan');
      expect(put.request.body).toEqual({ planId: 'p2' });
      put.flush(subscriptionOf());
      await settle(fixture);
      expect(close).toHaveBeenCalled();
    });
  });

  describe('TrialEndDialog', () => {
    it('moves the end of the trial and shows API errors', async () => {
      await open(TrialEndDialog, {
        schoolId: 's1',
        subscription: subscriptionOf({ phase: 'Trialing', trialEndsOn: '2026-12-10' }),
      });
      expect(input('trial-ends-on').value).toBe('2026-12-10');
      expect(input('trial-ends-on').min).toBe('2026-11-30');
      await type('trial-ends-on', '2026-12-20');
      await submit();

      const put = backend.expectOne('/api/v1/platform/schools/s1/subscription/trial');
      expect(put.request.body).toEqual({ endsOn: '2026-12-20' });
      put.flush({ code: 'Subscription.NotTrialing' }, { status: 422, statusText: 'Unprocessable' });
      await settle(fixture);
      expect(root.querySelector('[role="alert"]')?.textContent).toContain(
        errorMessages['Subscription.NotTrialing'],
      );
    });
  });
});
