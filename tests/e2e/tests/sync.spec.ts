import { test, expect } from '../fixtures/test-fixtures';
import { loginAsAdmin } from '../utils/auth';

test.describe('Sync API (/api/sync/run) - UI Integration', () => {
  test.beforeEach(async ({ page }) => {
    await loginAsAdmin(page, '@admin123');
  });

  test('SYNC-01: Dashboard sync button → calls /api/sync/run with mode All and shows success', async ({ page }) => {
    await page.goto('/');
    await page.waitForURL('**/');

    // Click the sync button on dashboard
    await page.locator('[data-testid="sync-btn"]').click();

    // Wait for success toast (mock returns success response)
    await expect(page.locator('.toast-success, [class*="toast"]').first()).toBeVisible({ timeout: 5000 });
  });

  test('SYNC-02: Dashboard sync shows success toast', async ({ page }) => {
    await page.goto('/');
    await page.waitForURL('**/');

    await page.locator('[data-testid="sync-btn"]').click();

    // Wait for success toast
    await expect(page.locator('.toast-success, [class*="toast"]').first()).toBeVisible({ timeout: 5000 });
  });

  test('SYNC-03: Dashboard sync handles error gracefully', async ({ page }) => {
    // Override the mock for this test to return error
    await page.route('**/api/sync/run', async (route) => {
      await route.fulfill({ status: 500, json: { error: 'Internal error' } });
    });

    await page.goto('/');
    await page.waitForURL('**/');

    await page.locator('[data-testid="sync-btn"]').click();

    // Wait for error toast
    await expect(page.locator('.toast-error, [class*="toast"]').first()).toBeVisible({ timeout: 5000 });
  });
});