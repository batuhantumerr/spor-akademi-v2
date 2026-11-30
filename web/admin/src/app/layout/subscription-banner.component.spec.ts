import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component, computed, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { firstValueFrom } from 'rxjs';

import { SubscriptionStatusDto } from '../api/models';
import { AuthService, CurrentUser } from '../core/auth/auth.service';
import { interpolate, ui } from '../core/i18n/tr';
import { subscriptionInterceptor } from '../core/subscription/subscription-status.service';
import { SubscriptionBannerComponent } from './subscription-banner.component';

@Component({ template: '' })
class BlankPage {}

const userOf = (role: CurrentUser['role']): CurrentUser => ({
  id: 'u1',
  email: 'kisi@example.test',
  firstName: 'Selin',
  lastName: 'Aksoy',
  role,
  tenantId: role === 'PlatformAdmin' ? null : 's1',
  mustChangePassword: false,
});

const full: SubscriptionStatusDto = {
  hasSubscription: true,
  planName: 'Standart',
  access: { access: 'Full', reason: 'None', since: null, readOnlyFrom: null },
  limitAlerts: [],
};

async function settle(fixture: ComponentFixture<unknown>): Promise<void> {
  await new Promise((resolve) => setTimeout(resolve));
  fixture.detectChanges();
}

describe('SubscriptionBannerComponent (S-06, DEC-723)', () => {
  let fixture: ComponentFixture<SubscriptionBannerComponent>;
  let backend: HttpTestingController;
  let root: HTMLElement;
  const user = signal<CurrentUser | null>(null);

  async function setup(role: CurrentUser['role'], status?: SubscriptionStatusDto): Promise<void> {
    user.set(userOf(role));
    TestBed.configureTestingModule({
      imports: [SubscriptionBannerComponent],
      providers: [
        provideHttpClient(withInterceptors([subscriptionInterceptor])),
        provideHttpClientTesting(),
        provideRouter([
          { path: 'a', component: BlankPage },
          { path: 'b', component: BlankPage },
        ]),
        {
          provide: AuthService,
          useValue: { user, role: computed(() => user()?.role ?? null) },
        },
      ],
    });
    fixture = TestBed.createComponent(SubscriptionBannerComponent);
    backend = TestBed.inject(HttpTestingController);
    root = fixture.nativeElement as HTMLElement;
    await settle(fixture);
    if (status) {
      backend.expectOne('/api/v1/subscription/status').flush(status);
      await settle(fixture);
    }
  }

  afterEach(() => backend.verify());

  it('stays empty with full access', async () => {
    await setup('SchoolAdmin', full);
    expect(root.querySelector('[data-testid="subscription-banner"]')).toBeNull();
    expect(root.querySelector('[data-testid="subscription-notice"]')).toBeNull();
  });

  it('warns with the day the account turns read-only, politely', async () => {
    await setup('SchoolAdmin', {
      ...full,
      access: {
        access: 'Warning',
        reason: 'Overdue',
        since: '2026-11-02',
        readOnlyFrom: '2026-12-08',
      },
    });
    const notice = root.querySelector('[data-testid="subscription-notice"]') as HTMLElement;
    expect(notice.closest('[role="status"]')).not.toBeNull();
    expect(notice.textContent).toContain(ui.subscription.banner.Overdue);
    expect(notice.textContent).toContain(
      interpolate(ui.subscription.banner.readOnlyFrom, { date: '08.12.2026' }),
    );
    expect(notice.querySelector('a')?.getAttribute('href')).toBe('/settings/subscription');
  });

  it('alerts a coach to the read-only state, without the School Admin link', async () => {
    await setup('Coach', {
      ...full,
      access: { access: 'ReadOnly', reason: 'Expired', since: '2026-11-08', readOnlyFrom: null },
    });
    const banner = root.querySelector('[data-testid="subscription-banner"]') as HTMLElement;
    expect(banner.getAttribute('role')).toBe('alert');
    expect(banner.textContent).toContain(ui.subscription.banner.readOnly);
    expect(banner.querySelector('a')).toBeNull();
  });

  it('lists limits that are near or reached', async () => {
    await setup('SchoolAdmin', {
      ...full,
      limitAlerts: [
        { kind: 'Students', used: 45, limit: 50, level: 'Near' },
        { kind: 'Groups', used: 10, limit: 10, level: 'Reached' },
      ],
    });
    const items = [...root.querySelectorAll('[data-testid="subscription-notice"] li')].map((li) =>
      li.textContent?.trim(),
    );
    expect(items).toEqual([
      interpolate(ui.subscription.banner.limitNear, {
        kind: ui.subscription.kinds['Students'],
        used: '45',
        limit: '50',
      }),
      interpolate(ui.subscription.banner.limitReached, {
        kind: ui.subscription.kinds['Groups'],
        used: '10',
        limit: '10',
      }),
    ]);
  });

  it('shows nothing for a school without a subscription', async () => {
    await setup('SchoolAdmin', {
      hasSubscription: false,
      planName: null,
      access: { access: 'Full', reason: 'None', since: null, readOnlyFrom: null },
      limitAlerts: [],
    });
    expect(root.textContent?.trim()).toBe('');
  });

  it('asks nothing for the Platform Admin', async () => {
    await setup('PlatformAdmin');
    backend.expectNone('/api/v1/subscription/status');
  });

  it('reloads on navigation and after a subscription error', async () => {
    await setup('SchoolAdmin', full);

    await TestBed.inject(Router).navigateByUrl('/a');
    await settle(fixture);
    backend.expectOne('/api/v1/subscription/status').flush({
      ...full,
      access: { access: 'ReadOnly', reason: 'Overdue', since: '2026-11-08', readOnlyFrom: null },
    });
    await settle(fixture);
    expect(root.querySelector('[data-testid="subscription-banner"]')).not.toBeNull();

    const refused = firstValueFrom(TestBed.inject(HttpClient).post('/api/v1/students', {})).catch(
      () => undefined,
    );
    backend
      .expectOne('/api/v1/students')
      .flush({ code: 'Subscription.LimitReached' }, { status: 422, statusText: 'Unprocessable' });
    await refused;
    backend.expectOne('/api/v1/subscription/status').flush(full);
    await settle(fixture);
    expect(root.querySelector('[data-testid="subscription-banner"]')).toBeNull();
  });

  it('shows the suspension when the API refuses even the status request', async () => {
    await setup('SchoolAdmin', full);

    await TestBed.inject(Router).navigateByUrl('/a');
    await settle(fixture);
    backend
      .expectOne('/api/v1/subscription/status')
      .flush({ code: 'Subscription.SchoolSuspended' }, { status: 403, statusText: 'Forbidden' });
    await settle(fixture);

    const banner = root.querySelector('[data-testid="subscription-banner"]');
    expect(banner).not.toBeNull();
    expect(banner?.textContent).toContain(ui.subscription.banner.suspended);
  });

  it('marks the suspension from any refused request without asking again', async () => {
    await setup('Coach', full);

    const refused = firstValueFrom(TestBed.inject(HttpClient).get('/api/v1/me/groups')).catch(
      () => undefined,
    );
    backend
      .expectOne('/api/v1/me/groups')
      .flush({ code: 'Subscription.SchoolSuspended' }, { status: 403, statusText: 'Forbidden' });
    await refused;
    await settle(fixture);

    expect(root.querySelector('[data-testid="subscription-banner"]')?.textContent).toContain(
      ui.subscription.banner.suspended,
    );
  });
});
