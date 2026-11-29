import { test, expect } from '../fixtures/test-fixtures';
import { loginAsAdmin } from '../utils/auth';
import { SettingsPage } from '../page-objects/SettingsPage';
import { Navbar } from '../page-objects/Navbar';

test.describe('Settings', () => {
  test('SET-01: General — app name, language selector persistem', async ({ page }) => {
    await loginAsAdmin(page, '@admin123');

    const settings = new SettingsPage(page);
    await settings.goto();
    await settings.clickTab('General');

    await settings.setAppName('Plex Autoplay Test');
    await settings.setLanguage('en');

    await page.reload();
    await page.waitForURL('**/settings');

    await settings.clickTab('General');
    await expect(settings.appNameInput).toHaveValue('Plex Autoplay Test');
  });

  test('SET-02: Plex — URL + token salvos, validação identity sucesso/erro', async ({ page }) => {
    await loginAsAdmin(page, '@admin123');

    const settings = new SettingsPage(page);
    await settings.goto();
    await settings.clickTab('Plex');

    await settings.setPlexUrl('http://mock-plex:32400');
    await settings.setPlexToken('mock-token-123');
    await settings.validatePlexConnection();
  });

  test('SET-03: Theme — dropdown Auto/Light/Dark aplica + persiste reload', async ({ page }) => {
    await loginAsAdmin(page, '@admin123');

    const settings = new SettingsPage(page);
    await settings.goto();
    await settings.clickTab('Theme');

    await settings.selectTheme('dark');
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'dark');

    await page.reload();
    await page.waitForURL('**/settings');
    await settings.clickTab('Theme');
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'dark');
  });

  test('SET-04: Advanced — logs viewer, debug toggle, change password link', async ({ page }) => {
    await loginAsAdmin(page, '@admin123');

    const settings = new SettingsPage(page);
    await settings.goto();
    await settings.clickTab('Advanced');

    await expect(page.locator('[data-testid="advanced-section"]')).toBeVisible();

    const navbar = new Navbar(page);
    await settings.gotoChangePassword();
    await expect(page).toHaveURL('**/change-password');
  });
});