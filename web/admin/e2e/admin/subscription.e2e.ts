import { expect, test } from '../support/test';

import { expectNoSeriousA11yViolations } from '../support/a11y';
import { ApiClient } from '../support/api';
import { emailDomain, newPassword, runId, schoolTimeZone } from '../support/data';
import { TotpSequence } from '../support/totp';
import { answerRefreshWithoutSession, dialog, signIn, toast } from '../support/ui';

/**
 * S-06: SaaS plans and subscriptions end to end. The Platform Admin creates a plan, opens a school made for this file,
 * starts a subscription on the plan without a trial (the first period's charge is issued at once) and records a bank
 * transfer for it; the school's School Admin then sees the plan, the paid charge and the payment note on the read-only
 * subscription page (DEC-723, DEC-731).
 *
 * One desktop browser only: the Platform Admin signs in with a TOTP code, and a code is good once and never older than
 * the last (see mfa.e2e.ts), so the first code here is taken after any step the mfa spec may have used.
 */
test.skip(
  ({ browserName }) => browserName !== 'chromium',
  'One browser only: a code is good once (replay protection).',
);

test('a platform admin sells a plan to a school and the school admin sees it', async ({
  browser,
}) => {
  test.setTimeout(240_000);
  const testInfo = test.info();
  const id = runId();
  const planName = `E2E Paket ${id}`;
  const schoolName = `E2E Abonelik Okulu ${id}`;
  const adminEmail = `sub-admin-${id}@${emailDomain}`;
  const adminPassword = newPassword();

  // --- The Platform Admin signs in (password + code) and lands on the summary. ---
  const platformContext = await browser.newContext();
  const adminContext = await browser.newContext();
  try {
    const page = await platformContext.newPage();
    await answerRefreshWithoutSession(platformContext);
    const secret = process.env['E2E_PLATFORM_ADMIN_MFA_SECRET']!;
    // Steps up to the next one may already be spent by the global setup and the mfa spec.
    const codes = new TotpSequence(secret, Math.floor(Date.now() / 1000 / 30) + 1);

    await page.goto('/login');
    await page
      .getByLabel('E-posta', { exact: true })
      .fill(process.env['E2E_PLATFORM_ADMIN_EMAIL']!);
    await page
      .getByLabel('Şifre', { exact: true })
      .fill(process.env['E2E_PLATFORM_ADMIN_NEW_PASSWORD']!);
    await page.getByRole('button', { name: 'Giriş yap' }).click();
    await expect(page.getByLabel('Doğrulama kodu')).toBeVisible();
    let platformToken: string | undefined;
    await page.route('**/api/v1/auth/mfa/verify', async (route) => {
      const response = await route.fetch();
      if (response.ok())
        platformToken = ((await response.json()) as { accessToken: string }).accessToken;
      await route.fulfill({ response });
    });
    await page.getByLabel('Doğrulama kodu').fill(await codes.next());
    await page.getByRole('button', { name: 'Doğrula' }).click();
    await expect(page).toHaveURL(/\/platform\/summary$/);
    await page.unroute('**/api/v1/auth/mfa/verify');
    await expect(page.getByRole('heading', { level: 1, name: 'Özet' })).toBeVisible();
    expect(platformToken).toBeTruthy();

    // A school of this file, with its first School Admin (arranged through the API).
    const platform = await ApiClient.withToken(platformToken!);
    const created = await platform.post<{ school: { id: string }; temporaryPassword: string }>(
      '/api/v1/platform/schools',
      {
        name: schoolName,
        slug: `e2e-abone-${id}`,
        timeZone: schoolTimeZone,
        admin: { firstName: 'Deniz', lastName: `Abone ${id}`, email: adminEmail },
      },
    );
    await platform.dispose();
    const schoolAdmin = await ApiClient.login(adminEmail, created.temporaryPassword);
    await schoolAdmin.changePassword(created.temporaryPassword, adminPassword);
    await schoolAdmin.dispose();

    // --- A plan: 1.000 TL a month, one unlimited tier at 0, no limits. ---
    await page.getByRole('link', { name: 'Paketler' }).click();
    await expect(page.getByRole('heading', { level: 1, name: 'Paketler' })).toBeVisible();
    await page.getByRole('button', { name: 'Paket ekle' }).click();
    const form = dialog(page);
    await expect(form.getByRole('heading', { name: 'Paket ekle' })).toBeVisible();
    await form.getByLabel('Paket adı').fill(planName);
    await form.getByLabel('Kod', { exact: true }).fill(`e2e-paket-${id}`);
    await form.getByLabel('Taban ücret').fill('1000');
    await expectNoSeriousA11yViolations(page, testInfo, 'plan-form');
    await form.getByRole('button', { name: 'Kaydet' }).click();
    await expect(toast(page, 'Paket oluşturuldu.')).toBeVisible();
    await expect(page.getByRole('row').filter({ hasText: planName })).toBeVisible();

    // --- The school: start the subscription without a trial, then record the payment. ---
    await page.getByRole('link', { name: 'Okullar' }).click();
    await page.getByRole('link', { name: schoolName }).click();
    await expect(page.getByRole('heading', { level: 1, name: schoolName })).toBeVisible();
    const section = page.getByRole('region', { name: 'Abonelik', exact: true });
    await expect(section.getByText('Bu okulun aboneliği yok')).toBeVisible();
    await section.getByLabel('Paket', { exact: true }).selectOption({ label: planName });
    await section.getByLabel('Deneme süresi (gün, isteğe bağlı)').fill('0');
    await section.getByRole('button', { name: 'Aboneliği başlat' }).click();
    await expect(toast(page, 'Abonelik başlatıldı.')).toBeVisible();
    await expect(section.getByTestId('subscription-plan')).toHaveText(planName);
    await expect(section.getByTestId('subscription-status')).toHaveText('Aktif');
    await expectNoSeriousA11yViolations(page, testInfo, 'school-subscription');

    await section.getByRole('button', { name: /^Ödeme kaydet: / }).click();
    const payment = dialog(page);
    await expect(payment.getByLabel('Tutar')).toHaveValue('1.000,00');
    await payment.getByLabel('Yöntem').selectOption({ label: 'Havale/EFT' });
    await payment.getByLabel('Referans (isteğe bağlı)').fill(`EFT-${id}`);
    await payment.getByLabel('Not (isteğe bağlı)').fill('Kasım dönemi');
    await payment.getByRole('button', { name: 'Ödeme kaydet', exact: true }).click();
    await expect(toast(page, 'Ödeme kaydedildi.')).toBeVisible();
    await expect(section.getByText('Ödendi', { exact: true })).toBeVisible();
    await expect(section.getByTestId('subscription-balance')).toHaveText('₺0,00');

    // --- The School Admin sees the subscription, read-only. ---
    const adminPage = await adminContext.newPage();
    await answerRefreshWithoutSession(adminContext);
    await adminPage.goto('/login');
    await signIn(adminPage, adminEmail, adminPassword);
    await expect(adminPage).toHaveURL(/\/dashboard$/);
    // Full access and no limits near: no banner.
    await expect(adminPage.getByTestId('subscription-banner')).toHaveCount(0);
    await expect(adminPage.getByTestId('subscription-notice')).toHaveCount(0);
    await adminPage.getByRole('link', { name: 'Abonelik', exact: true }).click();
    await expect(adminPage.getByRole('heading', { level: 1, name: 'Abonelik' })).toBeVisible();
    await expect(adminPage.getByTestId('subscription-plan')).toHaveText(planName);
    await expect(adminPage.getByTestId('subscription-access')).toHaveText('Tam erişim');
    await expect(adminPage.getByText('Ödendi', { exact: true })).toBeVisible();
    await expect(adminPage.getByText('Not: Kasım dönemi')).toBeVisible();
    await expect(adminPage.getByRole('button', { name: /^Ödeme kaydet/ })).toHaveCount(0);
    await expectNoSeriousA11yViolations(adminPage, testInfo, 'school-admin-subscription');
  } finally {
    await adminContext.close();
    await platformContext.close();
  }
});
