import { test, expect } from '@playwright/test';
import { LoginPage } from '../page-objects/LoginPage';
import { ChangePasswordPage } from '../page-objects/ChangePasswordPage';
import { Navbar } from '../page-objects/Navbar';
import { loginAsAdmin, clearAuth } from '../utils/auth';
import { TEST_PASSWORD } from '../utils/testPassword';
// Use unique password per test run to avoid password history conflict
const NEW_PASSWORD = `@AdminNew${Date.now()}`;
const THIRD_PASSWORD = `@AdminNew2${Date.now() + 1}`;

test.describe('Auth Flow', () => {
  test('DEBUG: check auth/me in fresh context', async ({ page }) => {
    await clearAuth(page);
    // Check cookies before navigation
    const cookiesBefore = await page.context().cookies();
    console.log('Cookies before:', cookiesBefore.filter(c => c.name.includes('auth') || c.name.includes('refresh')));
    
    // Navigate to login
    await page.goto('/login');
    await page.waitForURL('**/login');
    console.log('After goto login, URL:', page.url());
    
    // Check cookies after navigation
    const cookiesAfter = await page.context().cookies();
    console.log('Cookies after:', cookiesAfter.filter(c => c.name.includes('auth') || c.name.includes('refresh')));
    
    // Call /api/auth/me directly
    const response = await page.request.get('/api/auth/me');
    console.log('auth/me status:', response.status());
    console.log('auth/me body:', await response.text());
    
    // Check page content
    const content = await page.content();
    console.log('Page content includes password-input:', content.includes('password-input'));
  });

  test('AUTH-02: Login existente → login → dashboard', async ({ page }) => {
    await clearAuth(page);
    const loginPage = new LoginPage(page);
    await loginPage.goto();
    console.log('After goto login, URL:', page.url());
    const content = await page.content();
    console.log('Page content includes password-input:', content.includes('password-input'));
    console.log('Page content includes login-form:', content.includes('login-form'));
    await loginPage.login(TEST_PASSWORD);

    await expect(page).toHaveURL('/');
  });

  test('AUTH-03: Senha incorreta → erro no formulário', async ({ page }) => {
    await clearAuth(page);
    const loginPage = new LoginPage(page);
    await loginPage.goto();
    await loginPage.fillPassword('senha_errada');
    await loginPage.submit();
    await loginPage.expectError();
  });

  test('AUTH-04: Troca de senha logado → success → logout → login com nova', async ({ page }) => {
    await clearAuth(page);
    await loginAsAdmin(page, TEST_PASSWORD);
    console.log('After login, URL:', page.url());

    // Debug: check /api/auth/me directly
    const response = await page.request.get('/api/auth/me');
    console.log('auth/me status after login:', response.status());
    console.log('auth/me body:', await response.text());

    const navbar = new Navbar(page);
    await navbar.gotoChangePassword();
    console.log('After gotoChangePassword, URL:', page.url());
    
    const changePwdPage = new ChangePasswordPage(page);
    // Change to new password
    await changePwdPage.changePassword(TEST_PASSWORD, NEW_PASSWORD);

    // After password change, user is still logged in
    // Need to log out first, then login with new password
    await navbar.logout();

    await expect(page).toHaveURL('/login');

    const loginPage = new LoginPage(page);
    await loginPage.login(NEW_PASSWORD);
    await expect(page).toHaveURL('/');

    // Change password to a THIRD password (not TEST_PASSWORD, due to password history)
    await navbar.gotoChangePassword();
    await changePwdPage.changePassword(NEW_PASSWORD, THIRD_PASSWORD);

    // Restore TEST_PASSWORD for subsequent tests
    await navbar.gotoChangePassword();
    await changePwdPage.changePassword(THIRD_PASSWORD, TEST_PASSWORD);
    await navbar.logout();
  });

  test('AUTH-05: Logout → redirect login', async ({ page }) => {
    await clearAuth(page);
    await loginAsAdmin(page, TEST_PASSWORD);

    const navbar = new Navbar(page);
    await navbar.logout();

    await expect(page).toHaveURL('/login');
  });

  test('AUTH-06: Persistência tema/locale após reload', async ({ page }) => {
    await clearAuth(page);
    await loginAsAdmin(page, TEST_PASSWORD);

    const navbar = new Navbar(page);
    await navbar.selectTheme('dark');
    await navbar.selectLocale('en');

    await page.reload();
    await page.waitForURL('**/');

    await expect(page.locator('html')).toHaveAttribute('data-theme', 'dark');
    await expect(page.locator('[data-testid="locale-select"]').first()).toBeVisible();
  });
});