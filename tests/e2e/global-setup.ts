import { chromium, type FullConfig } from '@playwright/test';

async function globalSetup(config: FullConfig) {
  const browser = await chromium.launch();
  const page = await browser.newPage();

  const baseURL = 'http://localhost:8080';

  // Setup inicial de senha
  await page.goto(`${baseURL}/setup`);
  await page.waitForURL('**/setup');

  const passwordInput = page.locator('[data-testid="password-input"]').first();
  await passwordInput.fill('@admin123');

  const confirmPasswordInput = page.locator('[data-testid="confirm-password-input"]');
  if (await confirmPasswordInput.isVisible()) {
    await confirmPasswordInput.fill('@admin123');
  }

  const submitBtn = page.locator('[data-testid="submit-btn"]');
  await submitBtn.click();

  await page.waitForURL('**/settings**');

  await page.context().storageState({ path: 'storageState.json' });
  await browser.close();
}

export default globalSetup;