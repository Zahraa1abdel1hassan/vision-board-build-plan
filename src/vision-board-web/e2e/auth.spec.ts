import { expect, test } from '@playwright/test';

test('register, reload, log out, log in', async ({ page, context }, info) => {
  const email = `e2e_${info.project.name}@example.com`;
  const password = 'correct horse 27';
  const html = page.locator('html');

  await page.goto('/');
  await expect(page).toHaveURL('/login');
  await expect(html).toHaveAttribute('dir', 'rtl');

  await page.getByRole('link', { name: 'حساب جديد' }).click();
  await page.getByRole('button', { name: 'التبديل إلى الإنجليزية' }).click();
  await expect(html).toHaveAttribute('dir', 'ltr');
  await page.getByLabel('Full name').fill('زهرة');
  await page.getByLabel('Email address').fill(email);
  await page.getByLabel('Password', { exact: true }).fill(password);
  await page.getByRole('button', { name: 'Create Account & Start' }).click();
  await expect(page).toHaveURL('/templates'); // a new user has no notebook yet

  const session = (await context.cookies()).find((c) => c.name === 'VisionBoard.Auth');
  expect(session?.httpOnly).toBe(true);
  expect(await page.evaluate(() => document.cookie)).not.toContain('VisionBoard.');

  await page.reload();
  await expect(page.getByRole('heading', { name: 'Template Library' })).toBeVisible();
  await expect(html).toHaveAttribute('dir', 'ltr'); // from the account; the browser is Arabic

  await page.getByRole('button', { name: 'Log out' }).click();
  await expect(page).toHaveURL('/login');
  await page.goto('/');
  await expect(page).toHaveURL('/login');

  await page.getByLabel('البريد الإلكتروني').fill(email);
  await page.getByLabel('كلمة المرور', { exact: true }).fill('wrong password');
  await page.getByRole('button', { name: 'فتح الدفتر' }).click();
  await expect(page.getByRole('alert')).toHaveText('بيانات تسجيل الدخول غير صحيحة.');
  await page.getByLabel('كلمة المرور', { exact: true }).fill(password);
  await page.getByRole('button', { name: 'فتح الدفتر' }).click();
  await expect(page.getByRole('heading', { name: 'Template Library' })).toBeVisible();
});

for (const path of ['login', 'register']) {
  test(`${path} fits the screen and explains invalid input`, async ({ page }, info) => {
    const external: string[] = [];
    page.on('request', (r) => {
      if (/^https?:/.test(r.url()) && new URL(r.url()).hostname !== 'localhost') external.push(r.url());
    });
    await page.goto(`/${path}`);
    await page.evaluate(() => document.fonts.ready);
    await page.screenshot({ path: info.outputPath(`${path}-ar.png`), fullPage: true });

    await page.locator('button[type=submit]').click();
    await expect(page.getByText('هذا الحقل مطلوب.').first()).toBeVisible();
    await page.getByRole('button', { name: 'التبديل إلى الإنجليزية' }).click();
    await page.screenshot({ path: info.outputPath(`${path}-en.png`), fullPage: true });

    const overflow = await page.evaluate(
      () => document.documentElement.scrollWidth - document.documentElement.clientWidth,
    );
    expect(overflow).toBe(0);
    expect(external).toEqual([]);
  });
}
