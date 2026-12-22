import { Page, TestInfo, expect } from '@playwright/test';

export async function register(page: Page, info: TestInfo, name: string): Promise<void> {
  await page.goto('/register');
  await page.getByLabel('الاسم').fill('زهرة');
  await page.getByLabel('البريد الإلكتروني').fill(`${name}_${info.project.name}_${Date.now()}@example.com`);
  await page.getByLabel('كلمة المرور', { exact: true }).fill('correct horse 27');
  await page.getByRole('button', { name: 'إنشاء الحساب والبدء' }).click();
  await expect(page.getByRole('heading', { name: 'مكتبة القوالب' })).toBeVisible();
}

/** Takes a screenshot for review and checks that nothing is wider than the screen. */
export async function review(page: Page, info: TestInfo, name: string): Promise<void> {
  await page.evaluate(() => document.fonts.ready);
  await page.waitForLoadState('networkidle');
  await page.screenshot({ path: info.outputPath(`${name}.png`), fullPage: true });
  const size = page.viewportSize()!;
  for (const width of [360, 960, size.width]) {
    if (info.project.name === 'mobile' && width === 960) continue;
    await page.setViewportSize({ ...size, width });
    const overflow = await page.evaluate(() => {
      const root = document.documentElement;
      const wide = [...document.querySelectorAll('body *')].filter((e) => {
        const box = e.getBoundingClientRect();
        return box.width > 1 && !e.closest('.desk') && (box.left < -1 || box.right > root.clientWidth + 1);
      });
      return { extra: root.scrollWidth - root.clientWidth, wide: wide.map((e) => e.outerHTML.slice(0, 120)) };
    });
    expect(overflow, `${name} at ${width}px`).toEqual({ extra: 0, wide: [] });
  }
}
