import { test, expect } from '@playwright/test';
import { LoginPage } from '../page-objects/LoginPage';
import { ChangePasswordPage } from '../page-objects/ChangePasswordPage';
import { Navbar } from '../page-objects/Navbar';
import { loginAsAdmin } from '../utils/auth';

test.describe('Auth Flow', () => {
  test('AUTH-02: Login existente → login → dashboard', async ({ page }) => {
    const loginPage = new LoginPage(page);
    await loginPage.goto();
    await loginPage.login('@admin123');

    await expect(page).toHaveURL('/');
  });

  test('AUTH-03: Senha incorreta → erro no formulário', async ({ page }) => {
    const loginPage = new LoginPage(page);
    await loginPage.goto();
    await loginPage.fillPassword('senha_errada');
    await loginPage.submit();
    await loginPage.expectError();
  });

  test('AUTH-04: Troca de senha logado → success → logout → login com nova', async ({ page }) => {
    await loginAsAdmin(page, '@admin123');

    const navbar = new Navbar(page);
    await navbar.gotoChangePassword();

    const changePwdPage = new ChangePasswordPage(page);
    await changePwdPage.changePassword('@admin123', '@admin456');

    // After password change, user is still logged in (redirected to /)
    // Need to log out first, then login with new password
    await navbar.logout();

    await expect(page).toHaveURL('/login');

    const loginPage = new LoginPage(page);
    await loginPage.login('@admin456');
    await expect(page).toHaveURL('/');

    // Change password back to @admin123 for subsequent tests
    await navbar.gotoChangePassword();
    await changePwdPage.changePassword('@admin456', '@admin123');
    await navbar.logout();
  });

  test('AUTH-05: Logout → redirect login', async ({ page }) => {
    await loginAsAdmin(page, '@admin123');

    const navbar = new Navbar(page);
    await navbar.logout();

    await expect(page).toHaveURL('/login');
  });

  test('AUTH-06: Persistência tema/locale após reload', async ({ page }) => {
    await loginAsAdmin(page, '@admin123');

    const navbar = new Navbar(page);
    await navbar.selectTheme('dark');
    await navbar.selectLocale('en');

    await page.reload();
    await page.waitForURL('**/');

    await expect(page.locator('html')).toHaveAttribute('data-theme', 'dark');
    await expect(page.locator('[data-testid="locale-select"]')).toBeVisible();
  });
});