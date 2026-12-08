import { type Page } from '@playwright/test';
import { LoginPage } from '../page-objects/LoginPage';
import { SetupPage } from '../page-objects/SetupPage';
import { TEST_PASSWORD } from './testPassword';

export async function loginAsAdmin(page: Page, password: string = TEST_PASSWORD) {
  const loginPage = new LoginPage(page);
  
  // Always ensure we're at login page with form ready
  // Use goto() which handles navigation and form readiness
  await loginPage.goto();
  
  await loginPage.login(password);
  
  // Wait for auth cookie to be set and auth state to be restored
  await page.waitForLoadState('networkidle');
  await page.waitForTimeout(5000);
  
  // Debug: check cookies
  const cookies = await page.context().cookies();
  console.log('Cookies after login:', cookies.filter(c => c.name.includes('auth') || c.name.includes('refresh')));
}

export async function setupInitialPassword(page: Page, password: string = TEST_PASSWORD) {
  const setupPage = new SetupPage(page);
  await setupPage.goto();
  await setupPage.setup(password);
}

export async function logout(page: Page) {
  const { Navbar } = await import('../page-objects/Navbar');
  const navbar = new Navbar(page);
  await navbar.logout();
}

export async function getStorageState(page: Page): Promise<string> {
  return JSON.stringify(await page.context().storageState());
}

export async function clearAuth(page: Page) {
  // Reset password to known value via API
  // After setup, the backend blocks password reset without PASSWORD_RESET env var.
  // Try the reset; if it fails, use the current password from test context
  // instead of assuming the test password (TEST_PASSWORD).
  try {
    const response = await page.request.post('/api/auth/setup/password', {
      data: { password: TEST_PASSWORD },
      headers: { 'Content-Type': 'application/json' },
    });
    if (response.ok) {
      console.log('clearAuth - password reset to default via API');
    } else {
      // Reset blocked (PASSWORD_RESET not set) — keep whatever password
      // the test explicitly passes to loginAsAdmin()
      console.log('clearAuth - password reset blocked (already configured), skipping');
    }
  } catch (e) {
    console.log('clearAuth - password reset failed (may not be needed):', e);
  }

  // Clear all cookies
  await page.context().clearCookies();
  console.log('clearAuth - cookies cleared');
  // Full page reload to reinitialize Vue app after cookie clear
  await page.reload({ waitUntil: 'networkidle' });
  console.log('clearAuth - after reload, URL:', page.url());
  // Wait for Vue app to fully initialize after reload
  await page.waitForLoadState('networkidle');
  await page.waitForTimeout(3000);
  // Navigate to login (triggers router guard which calls checkAuth)
  await page.goto('/login', { waitUntil: 'networkidle' });
  console.log('clearAuth - after goto, URL:', page.url());
  await page.waitForURL('**/login');
  console.log('clearAuth - after waitForURL, URL:', page.url());
  // Clear localStorage and sessionStorage (must be on a real page, not about:blank)
  await page.evaluate(() => {
    localStorage.clear();
    sessionStorage.clear();
  });
  console.log('clearAuth - localStorage/sessionStorage cleared');
  // Wait for Vue app to mount and login form to be ready
  await page.waitForLoadState('networkidle');
  await page.waitForTimeout(3000); // Extra wait for Vue to mount
  const content = await page.content();
  console.log('clearAuth - page content length:', content.length);
  console.log('clearAuth - content includes login-form:', content.includes('login-form'));
  console.log('clearAuth - content includes password-input:', content.includes('password-input'));
  await page.locator('[data-testid="password-input"]').first().waitFor({ state: 'visible', timeout: 30000 });
  console.log('clearAuth - password input visible');
}