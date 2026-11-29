import { type Page, type Locator, expect } from '@playwright/test';

export async function waitForToast(page: Page, message: string, type: 'success' | 'error' = 'success') {
  const toast = page.locator(`[data-testid="toast-${type}"]`);
  await toast.waitFor({ state: 'visible' });
  await expect(toast).toContainText(message);
}

export async function waitForDrawer(page: Page, testId: string) {
  const drawer = page.locator(`[data-testid="${testId}"]`);
  await drawer.waitFor({ state: 'visible' });
  return drawer;
}

export async function waitForTableRow(page: Page, tableTestId: string, text: string) {
  const table = page.locator(`[data-testid="${tableTestId}"]`);
  const row = table.locator('tr', { hasText: text });
  await row.waitFor({ state: 'visible' });
  return row;
}

export async function waitForNetworkIdle(page: Page, timeout: number = 5000) {
  await page.waitForLoadState('networkidle', { timeout });
}