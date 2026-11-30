import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { errorMessages, interpolate, ui } from '../../core/i18n/tr';
import { chargeOf, subscriptionOf } from './subscription-fixtures';
import { SubscriptionPage } from './subscription.page';

async function settle(fixture: ComponentFixture<unknown>): Promise<void> {
  await new Promise((resolve) => setTimeout(resolve));
  fixture.detectChanges();
}

describe('SubscriptionPage (S-06, DEC-723)', () => {
  let fixture: ComponentFixture<SubscriptionPage>;
  let backend: HttpTestingController;
  let root: HTMLElement;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      imports: [SubscriptionPage],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    fixture = TestBed.createComponent(SubscriptionPage);
    backend = TestBed.inject(HttpTestingController);
    root = fixture.nativeElement as HTMLElement;
    await settle(fixture);
  });

  afterEach(() => backend.verify());

  const get = () => backend.expectOne('/api/v1/subscription');

  it('shows plan, period, access, usage, charges and payments without any action', async () => {
    get().flush(
      subscriptionOf({
        customPrice: { amount: '800.00', currency: 'TRY' },
        charges: [
          chargeOf({
            paid: { amount: '400.00', currency: 'TRY' },
            balance: { amount: '600.00', currency: 'TRY' },
            isOverdue: true,
            payments: [
              {
                id: 'pay1',
                amount: { amount: '400.00', currency: 'TRY' },
                paidOn: '2026-11-05',
                method: 'BankTransfer',
                reference: null,
                note: 'İlk taksit',
                voidedAt: null,
                voidReason: null,
              },
              {
                id: 'pay2',
                amount: { amount: '100.00', currency: 'TRY' },
                paidOn: '2026-11-04',
                method: 'Cash',
                reference: null,
                note: null,
                voidedAt: '2026-11-06T09:00:00Z',
                voidReason: 'Yanlış kayıt',
              },
            ],
          }),
        ],
      }),
    );
    await settle(fixture);

    expect(root.querySelector('h1')?.textContent).toContain(ui.subscription.title);
    expect(root.querySelector('[data-testid="subscription-plan"]')?.textContent).toContain(
      'Standart',
    );
    expect(root.textContent).toContain(ui.subscription.customPrice);
    expect(root.textContent).toContain('₺800,00');
    expect(root.querySelector('[data-testid="usage-Students"]')?.textContent).toContain('42 / 200');
    const row = root.querySelector('[data-testid="charge-2026-11-01"]') as HTMLElement;
    expect(row.textContent).toContain(ui.subscription.overdueState);
    expect(row.textContent).toContain('₺600,00');
    expect(row.textContent).toContain(interpolate(ui.subscription.note, { note: 'İlk taksit' }));
    expect(row.textContent).toContain(
      interpolate(ui.subscription.voidReason, { reason: 'Yanlış kayıt' }),
    );
    // Read-only: the school sees, the Platform Admin records (DEC-723).
    expect(root.querySelectorAll('button').length).toBe(0);
  });

  it('says so when the school has no subscription', async () => {
    get().flush({ code: 'Subscription.NotFound' }, { status: 404, statusText: 'Not Found' });
    await settle(fixture);
    expect(root.querySelector('[data-testid="no-subscription"]')?.textContent).toContain(
      ui.subscription.none,
    );
  });

  it('offers a retry when loading fails', async () => {
    get().flush({ code: 'Network.Unavailable' }, { status: 503, statusText: 'Unavailable' });
    await settle(fixture);
    expect(root.querySelector('[role="alert"]')?.textContent).toContain(
      errorMessages['Network.Unavailable'],
    );
    (root.querySelector('[role="alert"] button') as HTMLButtonElement).click();
    await settle(fixture);
    get().flush(subscriptionOf());
    await settle(fixture);
    expect(root.querySelector('[role="alert"]')).toBeNull();
  });
});
