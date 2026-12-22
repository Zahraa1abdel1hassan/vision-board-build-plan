import { Page, expect, test } from '@playwright/test';
import { register, review } from './helpers';

const ar = {
  toEnglish: 'التبديل إلى الإنجليزية',
  goal: 'حفظ القرآن ومراجعته',
};

const boardCount = async (page: Page) => (await (await page.request.get('/api/boards')).json()).length;
const goals = (page: Page) => page.locator('app-goal-card');

test('browse, preview, use and replace a template', async ({ page }, info) => {
  test.slow(); // One long journey with many full-page screenshots.
  const errors: string[] = [];
  page.on('pageerror', (error) => errors.push(error.message));
  await register(page, info, 'flow');

  // Gallery: search ignores letter variants, and filters survive a reload.
  await expect(page.locator('app-template-card')).toHaveCount(10);
  await review(page, info, 'gallery-ar');
  await page.getByLabel('ابحث في القوالب').fill('الاكاديمي');
  await expect(page.locator('app-template-card')).toHaveCount(1);
  await page.reload();
  await expect(page.locator('app-template-card')).toHaveCount(1);
  await page.getByLabel('ابحث في القوالب').fill('');
  await page.getByRole('button', { name: /^صحة وتوازن/ }).click();
  await expect(page.locator('app-template-card')).toHaveCount(2);
  await page.getByRole('button', { name: /^الكل/ }).click();

  // Preview changes nothing, and Back returns to the gallery.
  await page.getByRole('link', { name: /^معاينة .*رؤيتي/ }).click();
  await expect(goals(page)).toHaveCount(5);
  await review(page, info, 'preview-ar');
  expect(await boardCount(page)).toBe(0);
  await page.goBack();
  await expect(page.locator('app-template-card')).toHaveCount(10);

  await page.getByRole('button', { name: /^استخدام القالب .*رؤيتي/ }).click();
  await expect(page).toHaveURL('/');
  await expect(goals(page)).toHaveCount(5);
  await review(page, info, 'cover-ar');

  // The plan has its own address and survives a reload.
  await goals(page).nth(1).getByRole('button').click();
  await expect(page).toHaveURL(/\/plan\/.+/);
  const second = await page.locator('app-goal-plan h2').innerText();
  await page.reload();
  await expect(page.locator('app-goal-plan h2')).toHaveText(second);
  await expect(page.getByText('المرحلة الحالية')).toBeVisible();
  await review(page, info, 'plan-ar');

  // Switching language changes the interface but never the user's own text, and is remembered.
  if (info.project.name === 'mobile') await page.getByRole('link', { name: 'الغلاف' }).click();
  const saved = page.waitForResponse('**/api/auth/me/language');
  await page.getByRole('button', { name: ar.toEnglish }).click();
  await expect(page.locator('html')).toHaveAttribute('dir', 'ltr');
  await expect(goals(page).first()).toContainText(ar.goal);
  await expect(goals(page).first()).toContainText('October 2027');
  expect((await saved).status()).toBe(204);
  await page.reload();
  await expect(page.locator('html')).toHaveAttribute('dir', 'ltr');
  await expect(goals(page).first()).toContainText(ar.goal);

  if (info.project.name === 'mobile') {
    await page.getByRole('link', { name: 'Today' }).click();
    await expect(page.getByRole('heading', { name: 'Due Today' })).toBeVisible();
    await review(page, info, 'today-en');
    await page.getByRole('link', { name: 'Cover' }).click();
  }

  // Replacing needs confirmation.
  await page.getByRole('link', { name: 'Template Library' }).click();
  await expect(page.locator('app-template-card')).toHaveCount(10);
  await review(page, info, 'gallery-en');
  await page.getByRole('link', { name: /^Preview .*Travel/ }).click();
  await expect(goals(page)).toHaveCount(3);
  await review(page, info, 'preview-en');
  await page.getByRole('link', { name: 'Back to templates' }).click();
  await page.getByRole('button', { name: /^Use Template .*Travel/ }).click();
  await expect(page.getByRole('dialog')).toContainText('5 goals');
  await page.screenshot({ path: info.outputPath('replace-en.png') });
  await page.keyboard.press('Escape');
  await expect(page.getByRole('dialog')).toBeHidden();
  await page.getByRole('link', { name: 'My notebook' }).click();
  await expect(goals(page)).toHaveCount(5);

  await page.goBack();
  await page.getByRole('button', { name: /^Use Template .*Travel/ }).click();
  await page.getByRole('button', { name: 'Replace notebook' }).click();
  await expect(page).toHaveURL('/');
  await expect(goals(page)).toHaveCount(3);
  await review(page, info, 'cover-en');
  await page.goto('/plan');
  await review(page, info, 'plan-en');
  expect(await boardCount(page)).toBe(1);
  expect(errors).toEqual([]);
});

test('customize a template before using it', async ({ page }, info) => {
  await register(page, info, 'custom');
  await page.getByRole('link', { name: /^معاينة .*رؤيتي/ }).click();
  await page.getByRole('link', { name: 'تخصيص' }).click();
  await expect(page.locator('#board-title')).toHaveValue('رؤيتي لعام ٢٠٢٧');
  await review(page, info, 'editor-ar');

  // Board, goal, photo, stage and task changes.
  await page.locator('#board-title').fill('دفتري الخاص');
  await page.locator('#goal-title').fill('هدف معدّل');
  await page.locator('#goal-month').selectOption({ label: 'نوفمبر' });
  await page.route('**/api/photos', async (route) => {
    await new Promise((resolve) => setTimeout(resolve, 1000));
    await route.continue();
  });
  await page.locator('input[type=file]').setInputFiles('public/images/desk.webp');
  await expect(page.locator('button[type=submit]')).toBeDisabled(); // or the photo would be lost
  await expect(page.locator('app-picture-picker .own img')).toHaveAttribute('src', /\/api\/photos\//);
  await page.locator('#stage-1-title').fill('بداية جديدة');
  await page.locator('#stage-1-task-1-minutes').fill('٤٥');
  await page.locator('#stage-1-task-2-repeat').selectOption('Daily');

  // Remove a goal, undo, then remove it for good.
  await page.locator('app-goal-chip').nth(4).getByRole('button').click();
  await page.getByRole('button', { name: /^حذف الهدف/ }).click();
  await expect(page.locator('app-goal-chip')).toHaveCount(4);
  await page.getByRole('button', { name: 'تراجع' }).click();
  await expect(page.locator('app-goal-chip')).toHaveCount(5);
  await page.locator('app-goal-chip').nth(4).getByRole('button').click();
  await page.getByRole('button', { name: /^حذف الهدف/ }).click();

  // A new goal is incomplete, so the notebook is not created and the problem gets focus.
  await page.getByRole('button', { name: 'إضافة هدف' }).click();
  await expect(page.locator('#goal-title')).toBeFocused();
  await page.locator('app-goal-chip').first().getByRole('button').click();
  await page.getByRole('button', { name: 'إنشاء الدفتر' }).click();
  await expect(page.locator('#goal-title')).toBeFocused();
  await page.screenshot({ path: info.outputPath('editor-errors-ar.png') });
  expect(await boardCount(page)).toBe(0);
  await page.locator('#goal-title').fill('هدف جديد تمامًا');
  await page.locator('#stage-1-title').fill('مرحلة');
  await page.locator('#stage-1-task-1-title').fill('مهمة');

  // Switching the interface language keeps the edits; leaving asks first.
  await page.getByRole('button', { name: ar.toEnglish }).click();
  await expect(page.locator('#board-title')).toHaveValue('دفتري الخاص');
  await review(page, info, 'editor-en');
  await page.getByRole('link', { name: 'Back to preview' }).click();
  await page.getByRole('dialog', { name: 'Leave this page?' }).getByRole('button', { name: 'Keep editing' }).click();
  await expect(page.locator('#goal-title')).toHaveValue('هدف جديد تمامًا');

  await page.getByRole('button', { name: 'Create Notebook' }).click();
  await expect(page).toHaveURL('/');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('دفتري الخاص');
  await expect(goals(page)).toHaveCount(5);
  await expect(goals(page).first()).toContainText('هدف معدّل');
  await expect(goals(page).first()).toContainText('November 2027');
  await expect(goals(page).nth(4)).toContainText('هدف جديد تمامًا');
  const photo = await page.locator('app-photo-collage img').first().getAttribute('src');
  expect((await page.request.get(photo!)).status()).toBe(200);
  await goals(page).first().getByRole('button').click();
  await expect(page.locator('app-stage-timeline')).toContainText('بداية جديدة');
  await expect(page.locator('app-task-item').first()).toContainText('45 minutes');
  await expect(page.locator('app-task-item').nth(1)).toContainText('Daily');

  // The original template is unchanged.
  await page.goto('/templates?lang=ar');
  await page.getByRole('link', { name: /^Preview .*رؤيتي/ }).click();
  await expect(goals(page).first()).toContainText(ar.goal);
  await expect(goals(page).first()).toContainText('October 2027');
});
