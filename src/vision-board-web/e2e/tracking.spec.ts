import { Page, expect, test } from '@playwright/test';
import { register, review } from './helpers';

// The API runs on 15 January 2027; see playwright.config.ts.

const tasks = (page: Page) => page.locator('app-today-task button');

test('complete a task, reload, view the log, undo, switch language and log out', async ({ page }, info) => {
  test.slow();
  const errors: string[] = [];
  page.on('pageerror', (error) => errors.push(error.message));
  await register(page, info, 'track');
  await page.getByRole('button', { name: /^استخدام القالب .*رؤيتي/ }).click();
  await expect(page).toHaveURL('/');

  await page.getByRole('link', { name: 'اليوم' }).click();
  await expect(page.getByRole('heading', { name: 'مهام اليوم' })).toBeVisible();
  await expect(page.getByText('١٥ يناير ٢٠٢٧')).toBeVisible();
  const before = await tasks(page).count();
  expect(before).toBeGreaterThan(3);
  await review(page, info, 'today-ar');

  // A quick second click on a repeating task must not record it twice.
  const repeating = tasks(page).filter({ hasText: '(٠/' }).filter({ hasText: '٢. ' }).first();
  const title = await repeating.locator('.title bdi').innerText();
  await repeating.dblclick();
  await expect(page.getByRole('status').filter({ hasText: title })).toBeVisible();
  await expect(tasks(page).filter({ hasText: title })).toContainText('(١/');
  await expect(page.locator('.completed')).toHaveCount(1);

  // A numeric goal counts the amount, and the cover follows.
  const numeric = tasks(page).filter({ hasText: '٣٥ صفحة' });
  const numericTitle = await numeric.locator('.title bdi').innerText();
  await numeric.press('Enter');
  await expect(page.locator('.completed')).toHaveCount(2);
  await expect(page.locator('.banner')).toBeFocused();
  await expect(numeric).toHaveCount(0);
  await expect(page.locator('app-goal-card').first()).toContainText('٣٥ / ٣٥٠');
  await review(page, info, 'today-done-ar');

  // Undo from the message, then complete it again.
  await page.locator('.banner .undo').click();
  await expect(numeric).toHaveCount(1);
  await expect(page.locator('app-goal-card').first()).toContainText('٠ / ٣٥٠');
  await numeric.click();
  await expect(page.locator('.completed')).toHaveCount(2);

  await page.reload();
  await expect(page.locator('.completed')).toHaveCount(2);
  await expect(page.locator('.completed').filter({ hasText: numericTitle })).toHaveCount(1);

  // The log: correct the amount, add notes, filter.
  await page.getByRole('link', { name: 'السجل' }).click();
  const entries = page.locator('app-log-entry');
  await expect(entries).toHaveCount(2);
  const entry = entries.filter({ hasText: numericTitle });
  await entry.getByRole('button', { name: /^تعديل/ }).click();
  await entry.getByLabel('ملاحظة').fill('قراءة هادئة بعد الفجر');
  await entry.getByLabel(/^الكمية/).fill('٢٠');
  await review(page, info, 'log-editing-ar');
  await entry.getByRole('button', { name: 'حفظ' }).click();
  await expect(entry).toContainText('«قراءة هادئة بعد الفجر»');
  await expect(page.locator('app-goal-card').first()).toContainText('٢٠ / ٣٥٠');
  await page.getByLabel('ملاحظة اليوم').fill('يوم جميل');
  await page.getByRole('button', { name: 'حفظ الملاحظة' }).click();
  await expect(page.locator('app-log-page section')).toContainText('«يوم جميل»');
  await page.reload();
  await expect(page.getByLabel('ملاحظة اليوم')).toHaveValue('يوم جميل');
  await expect(entry).toContainText('«قراءة هادئة بعد الفجر»');
  await review(page, info, 'log-ar');
  await page.locator('app-goal-chip button').first().click();
  await expect(entries).toHaveCount(1);
  await page.getByRole('button', { name: 'الكل', exact: true }).click();

  // Undo from the log asks first, because the note is lost too.
  await entry.getByRole('button', { name: /^تعديل/ }).click();
  await entry.getByRole('button', { name: 'التراجع عن الإنجاز' }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'التراجع عن الإنجاز' }).click();
  await expect(entries).toHaveCount(1);
  await expect(page.locator('app-goal-card').first()).toContainText('٠ / ٣٥٠');
  await page.getByRole('link', { name: 'اليوم' }).click();
  await expect(numeric).toHaveCount(1);

  // Language, then logout.
  if (info.project.name === 'mobile') await page.getByRole('link', { name: 'الغلاف' }).click();
  const saved = page.waitForResponse('**/api/auth/me/language');
  await page.getByRole('button', { name: 'التبديل إلى الإنجليزية' }).click();
  await saved;
  await page.getByRole('link', { name: 'Today' }).click();
  await expect(page.getByRole('heading', { name: 'Due Today' })).toBeVisible();
  await expect(tasks(page).filter({ hasText: title })).toContainText('(1/');
  await review(page, info, 'today-en');
  await page.getByRole('link', { name: 'Log' }).click();
  await expect(entries).toHaveCount(1);
  await review(page, info, 'log-en');
  if (info.project.name === 'mobile') await page.getByRole('link', { name: 'Cover' }).click();
  await page.getByRole('button', { name: 'Log out' }).click();
  await expect(page).toHaveURL(/\/login/);
  await page.goto('/today');
  await expect(page).toHaveURL(/\/login/);
  expect(errors).toEqual([]);
});

test('explains an empty list, an outdated page and a failed save', async ({ page }, info) => {
  await register(page, info, 'edge');
  await page.getByRole('button', { name: /^استخدام القالب .*رؤيتي/ }).click();
  await expect(page).toHaveURL('/');
  await page.getByRole('link', { name: 'اليوم' }).click();
  const first = tasks(page).first();
  const title = await first.locator('.title bdi').innerText();

  // The connection drops: nothing is lost and the task can be tried again.
  await page.context().setOffline(true);
  await first.click();
  await expect(page.getByRole('alert')).toContainText('تعذّر الحفظ');
  await expect(first).toContainText(title);
  await review(page, info, 'today-offline-ar');
  await page.context().setOffline(false);

  // Completed elsewhere in the meantime: nothing is recorded twice and the list catches up.
  await page.evaluate(async () => {
    const boards = await (await fetch('/api/boards')).json();
    const { due } = await (await fetch(`/api/boards/${boards[0].id}/today`)).json();
    const token = decodeURIComponent(document.cookie.match(/XSRF-TOKEN=([^;]+)/)![1]);
    const response = await fetch(`/api/tasks/${due[0].taskId}/completions`, {
      method: 'POST', headers: { 'X-XSRF-TOKEN': token, 'Content-Type': 'application/json' }, body: '{}',
    });
    if (response.status !== 201) throw new Error(String(response.status));
  });
  await expect(page.locator('.completed')).toHaveCount(0); // not refreshed yet
  await tasks(page).filter({ hasText: title }).click();
  await expect(page.getByRole('alert')).toContainText('تغيّرت هذه المهمة');
  await expect(page.locator('.completed')).toHaveCount(1);

  // What users see before the year starts.
  await page.route('**/api/boards/*/today', (route) =>
    route.fulfill({ json: { date: '2026-12-22', due: [], completed: [] } }));
  await page.reload();
  await expect(page.getByText('تبدأ مهامك في يناير ٢٠٢٧')).toBeVisible();
  await review(page, info, 'today-before-ar');
});
