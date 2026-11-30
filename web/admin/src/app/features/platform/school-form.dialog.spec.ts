import { DialogRef } from '@angular/cdk/dialog';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { PlanDto } from '../../api/models';
import { errorMessages, interpolate, ui } from '../../core/i18n/tr';
import { planOf } from '../subscription/subscription-fixtures';
import { SchoolFormDialog, slugify } from './school-form.dialog';

async function settle(fixture: ComponentFixture<unknown>): Promise<void> {
  await new Promise((resolve) => setTimeout(resolve));
  fixture.detectChanges();
}

describe('slugify', () => {
  it('turns a Turkish school name into a valid slug', () => {
    expect(slugify('Kartal Spor Kulübü')).toBe('kartal-spor-kulubu');
    expect(slugify('  Işık & Çağ  Akademi! ')).toBe('isik-cag-akademi');
  });
});

describe('SchoolFormDialog', () => {
  let fixture: ComponentFixture<SchoolFormDialog>;
  let backend: HttpTestingController;
  let root: HTMLElement;
  const close = vi.fn();

  beforeEach(async () => {
    close.mockReset();
    TestBed.configureTestingModule({
      imports: [SchoolFormDialog],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: DialogRef, useValue: { close } },
      ],
    });
    fixture = TestBed.createComponent(SchoolFormDialog);
    backend = TestBed.inject(HttpTestingController);
    root = fixture.nativeElement as HTMLElement;
    document.body.appendChild(root);
    await settle(fixture);
    // S-06: no plans yet, so the school opens without a subscription.
    backend.expectOne('/api/v1/platform/plans').flush([]);
    await settle(fixture);
  });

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
  async function fillValid(): Promise<void> {
    await type('s-name', 'Kartal Spor');
    await type('s-admin-first', 'Ayşe');
    await type('s-admin-last', 'Yılmaz');
    await type('s-admin-email', 'ayse@example.test');
  }

  it('defaults the time zone to Europe/Istanbul', () => {
    expect((root.querySelector('#s-timezone') as HTMLSelectElement).value).toBe('Europe/Istanbul');
  });

  it('suggests a slug without judging it, and checks it once the user edits it', async () => {
    // A short name gives a too-short suggestion; it is not announced as an error.
    await type('s-name', 'Ab');
    expect(input('s-slug').value).toBe('ab');
    expect(input('s-slug').getAttribute('aria-invalid')).toBe('false');
    expect(root.querySelector('#s-slug-status')?.textContent?.trim()).toBe('');

    await type('s-slug', 'kartal-spor');
    expect(root.querySelector('#s-slug-status')?.textContent).toContain(ui.schools.slugValid);

    await type('s-slug', 'Kartal_Spor');
    expect(input('s-slug').getAttribute('aria-invalid')).toBe('true');
    expect(root.querySelector('#s-slug-status')?.textContent).toContain(
      errorMessages['Slug.Invalid'],
    );
    // Editing the slug by hand stops the suggestion.
    await type('s-name', 'Başka Ad');
    expect(input('s-slug').value).toBe('Kartal_Spor');
  });

  it('sends the school with its first admin and closes with the one-time password', async () => {
    await fillValid();
    await submit();

    const post = backend.expectOne('/api/v1/platform/schools');
    expect(post.request.body).toEqual({
      name: 'Kartal Spor',
      slug: 'kartal-spor',
      timeZone: 'Europe/Istanbul',
      planId: null,
      admin: { firstName: 'Ayşe', lastName: 'Yılmaz', email: 'ayse@example.test' },
    });
    post.flush({
      adminId: 'a1',
      temporaryPassword: 'tmp-123',
      school: {
        id: 's1',
        name: 'Kartal Spor',
        slug: 'kartal-spor',
        status: 'Active',
        timeZone: 'Europe/Istanbul',
      },
    });
    await settle(fixture);

    expect(close).toHaveBeenCalledWith({
      schoolName: 'Kartal Spor',
      adminName: 'Ayşe Yılmaz',
      temporaryPassword: 'tmp-123',
    });
  });

  it('puts a taken slug and a taken e-mail on their fields', async () => {
    await fillValid();
    await submit();
    backend
      .expectOne('/api/v1/platform/schools')
      .flush({ code: 'School.SlugTaken' }, { status: 409, statusText: 'Conflict' });
    await settle(fixture);

    expect(input('s-slug').getAttribute('aria-invalid')).toBe('true');
    expect(root.querySelector('#s-slug-status')?.textContent).toContain(
      errorMessages['School.SlugTaken'],
    );
    expect(document.activeElement).toBe(input('s-slug'));

    await type('s-slug', 'kartal-spor-2');
    await submit();
    backend
      .expectOne('/api/v1/platform/schools')
      .flush(
        { code: 'Validation.Failed', errors: { 'admin.email': ['User.EmailTaken'] } },
        { status: 400, statusText: 'Bad Request' },
      );
    await settle(fixture);

    expect(root.querySelector('#s-admin-email-error')?.textContent).toContain(
      errorMessages['User.EmailTaken'],
    );
    expect(close).not.toHaveBeenCalled();
  });

  it('judges a suggested slug on submit', async () => {
    await type('s-name', 'Ab');
    await submit();
    expect(root.querySelector('#s-slug-status')?.textContent).toContain(
      errorMessages['Slug.Invalid'],
    );
  });

  it('trims the admin e-mail before validating and sending', async () => {
    await fillValid();
    await type('s-admin-email', '  ayse@example.test ');
    await submit();
    const post = backend.expectOne('/api/v1/platform/schools');
    expect((post.request.body as { admin: { email: string } }).admin.email).toBe(
      'ayse@example.test',
    );
    post.flush({
      adminId: 'a1',
      temporaryPassword: 'tmp',
      school: {
        id: 's1',
        name: 'Kartal Spor',
        slug: 'kartal-spor',
        status: 'Active',
        timeZone: 'Europe/Istanbul',
      },
    });
    await settle(fixture);
  });

  it('focuses the first invalid field instead of calling the API', async () => {
    await submit();
    backend.expectNone('/api/v1/platform/schools');
    expect(document.activeElement).toBe(input('s-name'));
  });
});

describe('SchoolFormDialog plan (S-06)', () => {
  let fixture: ComponentFixture<SchoolFormDialog>;
  let backend: HttpTestingController;
  let root: HTMLElement;
  const close = vi.fn();

  async function open(plans: PlanDto[]): Promise<void> {
    close.mockReset();
    TestBed.configureTestingModule({
      imports: [SchoolFormDialog],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: DialogRef, useValue: { close } },
      ],
    });
    fixture = TestBed.createComponent(SchoolFormDialog);
    backend = TestBed.inject(HttpTestingController);
    root = fixture.nativeElement as HTMLElement;
    document.body.appendChild(root);
    await settle(fixture);
    backend.expectOne('/api/v1/platform/plans').flush(plans);
    await settle(fixture);
  }

  afterEach(() => {
    root.remove();
    backend.verify();
  });

  const select = () => root.querySelector('#s-plan') as HTMLSelectElement;

  async function fillAndSubmit(): Promise<void> {
    for (const [id, value] of [
      ['s-name', 'Kartal Spor'],
      ['s-admin-first', 'Ayşe'],
      ['s-admin-last', 'Yılmaz'],
      ['s-admin-email', 'ayse@example.test'],
    ]) {
      const input = root.querySelector(`#${id}`) as HTMLInputElement;
      input.value = value;
      input.dispatchEvent(new Event('input'));
    }
    await settle(fixture);
    (root.querySelector('form') as HTMLFormElement).requestSubmit();
    await settle(fixture);
  }

  it('preselects the default plan, leaves out archived plans and sends the choice', async () => {
    await open([
      planOf({ id: 'p1', name: 'Temel' }),
      planOf({ id: 'p2', name: 'Pro', isDefault: true }),
      planOf({ id: 'p3', name: 'Eski', status: 'Archived' }),
    ]);

    expect(select().value).toBe('p2');
    const options = [...select().options].map((o) => o.textContent?.trim());
    expect(options).toEqual(['Temel', interpolate(ui.schools.planDefault, { name: 'Pro' })]);
    expect(root.querySelector('[data-testid="no-default-plan"]')).toBeNull();

    await fillAndSubmit();
    const post = backend.expectOne('/api/v1/platform/schools');
    expect((post.request.body as { planId: string }).planId).toBe('p2');
  });

  it('warns that the school opens without a subscription when no plan is the default', async () => {
    await open([planOf({ id: 'p1', name: 'Temel' })]);

    expect(select().value).toBe('');
    expect(root.querySelector('[data-testid="no-default-plan"]')?.textContent).toContain(
      ui.schools.noDefaultPlan,
    );
    await fillAndSubmit();
    const post = backend.expectOne('/api/v1/platform/schools');
    expect((post.request.body as { planId: string | null }).planId).toBeNull();
  });

  it('says so when there is no plan at all', async () => {
    await open([]);
    expect(select()).toBeNull();
    expect(root.querySelector('[data-testid="no-plans"]')?.textContent).toContain(
      ui.schools.noPlans,
    );
  });
});
