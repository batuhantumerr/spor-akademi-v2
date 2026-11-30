import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { PlatformSummaryDto } from '../../api/models';
import { errorMessages, interpolate, ui } from '../../core/i18n/tr';
import { PlatformSummaryPage } from './summary.page';

const summary: PlatformSummaryDto = {
  schools: 5,
  monthlyRecurringRevenue: { amount: '4500.00', currency: 'TRY' },
  openBalance: { amount: '3000.00', currency: 'TRY' },
  overdueBalance: { amount: '1000.00', currency: 'TRY' },
  byStatus: [
    { status: 'Trialing', schools: 1 },
    { status: 'Active', schools: 3 },
    { status: 'None', schools: 1 },
  ],
  byPlan: [{ planId: 'p1', planName: 'Standart', schools: 4 }],
  overdue: [
    {
      schoolId: 's1',
      schoolName: 'Kartal Spor',
      chargeId: 'c1',
      periodStart: '2026-11-01',
      dueOn: '2026-11-01',
      daysLate: 29,
      balance: { amount: '1000.00', currency: 'TRY' },
      access: 'ReadOnly',
    },
  ],
  upcoming: [
    {
      schoolId: 's2',
      schoolName: 'Martı Spor',
      kind: 'TrialEnds',
      on: '2026-12-05',
      autoRenew: true,
      planName: 'Standart',
    },
  ],
  limitAlerts: [
    {
      schoolId: 's3',
      schoolName: 'Doğan Spor',
      kind: 'Students',
      used: 190,
      limit: 200,
      level: 'Near',
    },
  ],
};

async function settle(fixture: ComponentFixture<unknown>): Promise<void> {
  await new Promise((resolve) => setTimeout(resolve));
  fixture.detectChanges();
}

describe('PlatformSummaryPage (S-06)', () => {
  let fixture: ComponentFixture<PlatformSummaryPage>;
  let backend: HttpTestingController;
  let root: HTMLElement;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      imports: [PlatformSummaryPage],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    fixture = TestBed.createComponent(PlatformSummaryPage);
    backend = TestBed.inject(HttpTestingController);
    root = fixture.nativeElement as HTMLElement;
    await settle(fixture);
  });

  afterEach(() => backend.verify());

  const get = () => backend.expectOne('/api/v1/platform/summary');

  it('shows the KPI tiles', async () => {
    get().flush(summary);
    await settle(fixture);

    expect(root.textContent).toContain(ui.platformSummary.mrr);
    expect(root.textContent).toContain('₺4.500,00');
    expect(root.textContent).toContain('₺3.000,00');
    expect(root.textContent).toContain('₺1.000,00');
    expect(root.textContent).toContain(interpolate(ui.platformSummary.schoolsHint, { count: '4' }));
  });

  it('links every school row to the school detail', async () => {
    get().flush(summary);
    await settle(fixture);

    const links = [...root.querySelectorAll('a')].map((a) => [
      a.textContent?.trim(),
      a.getAttribute('href'),
    ]);
    expect(links).toEqual([
      ['Kartal Spor', '/platform/schools/s1'],
      ['Martı Spor', '/platform/schools/s2'],
      ['Doğan Spor', '/platform/schools/s3'],
    ]);
    expect(root.textContent).toContain(ui.subscription.accesses['ReadOnly']);
    expect(root.textContent).toContain(ui.platformSummary.kinds['TrialEnds']);
    expect(root.textContent).toContain(ui.subscription.levels['Near']);
    expect(root.textContent).toContain(ui.platformSummary.noSubscription);
  });

  it('shows the empty states', async () => {
    get().flush({ ...summary, overdue: [], upcoming: [], limitAlerts: [], byPlan: [] });
    await settle(fixture);

    expect(root.textContent).toContain(ui.platformSummary.overdueEmpty);
    expect(root.textContent).toContain(ui.platformSummary.upcomingEmpty);
    expect(root.textContent).toContain(ui.platformSummary.limitAlertsEmpty);
    expect(root.textContent).toContain(ui.platformSummary.byPlanEmpty);
  });

  it('offers a retry when loading fails', async () => {
    get().flush({ code: 'Unexpected.Error' }, { status: 500, statusText: 'Server Error' });
    await settle(fixture);
    expect(root.querySelector('[role="alert"]')?.textContent).toContain(
      errorMessages['Unexpected.Error'].split('{')[0].trim(),
    );

    (root.querySelector('[role="alert"] button') as HTMLButtonElement).click();
    await settle(fixture);
    get().flush(summary);
    await settle(fixture);
    expect(root.querySelector('[role="alert"]')).toBeNull();
  });
});
