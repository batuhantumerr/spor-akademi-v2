import { Dialog } from '@angular/cdk/dialog';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';

import { errorMessages, interpolate, ui } from '../../core/i18n/tr';
import { ConfirmService } from '../../shared/ui/confirm-dialog.component';
import { ToastService } from '../../shared/ui/toast.service';
import { planOf } from '../subscription/subscription-fixtures';
import { PlanFormDialog } from './plan-form.dialog';
import { PlansPage } from './plans.page';

async function settle(fixture: ComponentFixture<unknown>): Promise<void> {
  await new Promise((resolve) => setTimeout(resolve));
  fixture.detectChanges();
}

describe('PlansPage (S-06)', () => {
  let fixture: ComponentFixture<PlansPage>;
  let backend: HttpTestingController;
  let root: HTMLElement;
  const open = vi.fn();
  const confirm = vi.fn<() => Promise<boolean>>();
  const toasts = { success: vi.fn(), error: vi.fn() };

  beforeEach(async () => {
    open.mockReset();
    confirm.mockReset().mockResolvedValue(true);
    toasts.success.mockReset();
    toasts.error.mockReset();
    TestBed.configureTestingModule({
      imports: [PlansPage],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: Dialog, useValue: { open } },
        { provide: ConfirmService, useValue: { confirm } },
        { provide: ToastService, useValue: toasts },
      ],
    });
    fixture = TestBed.createComponent(PlansPage);
    backend = TestBed.inject(HttpTestingController);
    root = fixture.nativeElement as HTMLElement;
    await settle(fixture);
  });

  afterEach(() => backend.verify());

  const list = () => backend.expectOne('/api/v1/platform/plans');
  const button = (label: string) =>
    root.querySelector(`button[aria-label="${label}"]`) as HTMLButtonElement;

  it('lists plans with price, tiers, limits, features and status', async () => {
    list().flush([
      planOf({ isDefault: true }),
      planOf({ id: 'p2', code: 'eski', name: 'Eski', status: 'Archived', features: [] }),
    ]);
    await settle(fixture);

    expect(root.querySelector('caption')?.textContent).toContain(ui.plans.caption);
    const first = root.querySelector('[data-testid="plan-standart"]') as HTMLElement;
    expect(first.textContent).toContain('Standart');
    expect(first.textContent).toContain(ui.plans.default);
    expect(first.textContent).toContain('₺1.000,00');
    expect(first.textContent).toContain(ui.plans.periods['Monthly']);
    expect(first.textContent).toContain(
      interpolate(ui.plans.tierSummaryLast, { price: '₺500,00' }),
    );
    expect(first.textContent).toContain(ui.schoolFeatures.names['reports']);
    expect(first.textContent).toContain(`${ui.plans.limitNames['coaches']} ${ui.plans.unlimited}`);
    const archived = root.querySelector('[data-testid="plan-eski"]') as HTMLElement;
    expect(archived.textContent).toContain(ui.plans.statuses['Archived']);
    expect(archived.textContent).toContain(ui.plans.noFeatures);
    expect(button(interpolate(ui.plans.restoreLabel, { name: 'Eski' }))).not.toBeNull();
  });

  it('shows the empty state', async () => {
    list().flush([]);
    await settle(fixture);
    expect(root.textContent).toContain(ui.plans.empty);
  });

  it('archives a plan after confirmation', async () => {
    list().flush([planOf()]);
    await settle(fixture);

    button(interpolate(ui.plans.archiveLabel, { name: 'Standart' })).click();
    await settle(fixture);
    expect(confirm).toHaveBeenCalledOnce();
    const post = backend.expectOne('/api/v1/platform/plans/p1/archive');
    expect(post.request.method).toBe('POST');
    post.flush(planOf({ status: 'Archived' }));
    await settle(fixture);

    expect(toasts.success).toHaveBeenCalledWith(ui.plans.archived);
    expect(root.textContent).toContain(ui.plans.statuses['Archived']);
  });

  it('restores an archived plan and reports errors', async () => {
    list().flush([planOf({ status: 'Archived' })]);
    await settle(fixture);

    button(interpolate(ui.plans.restoreLabel, { name: 'Standart' })).click();
    await settle(fixture);
    backend
      .expectOne('/api/v1/platform/plans/p1/restore')
      .flush({ code: 'Plan.NotFound' }, { status: 404, statusText: 'Not Found' });
    await settle(fixture);

    expect(toasts.error).toHaveBeenCalledWith(errorMessages['Plan.NotFound']);
  });

  it('opens the form for a new plan and reloads the list after a save', async () => {
    list().flush([]);
    await settle(fixture);
    open.mockReturnValue({ closed: of(planOf()) });

    (root.querySelector('.btn-primary') as HTMLButtonElement).click();
    await settle(fixture);

    expect(open).toHaveBeenCalledWith(
      PlanFormDialog,
      expect.objectContaining({ data: null, ariaLabelledBy: 'plan-form-title' }),
    );
    expect(toasts.success).toHaveBeenCalledWith(ui.plans.created);
    list().flush([planOf()]);
    await settle(fixture);
    expect(root.textContent).toContain('Standart');
  });
});
