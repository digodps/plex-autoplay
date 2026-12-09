import { chromium, type FullConfig } from '@playwright/test';
import { TEST_PASSWORD } from './utils/testPassword';

async function globalSetup(config: FullConfig) {
  const browser = await chromium.launch({ headless: false, slowMo: 500 });
  const page = await browser.newPage();

  // Capture console logs
  page.on('console', msg => console.log('BROWSER CONSOLE:', msg.type(), msg.text()));
  page.on('pageerror', err => console.log('BROWSER ERROR:', err.message));
  
  // Capture network requests
  page.on('response', response => {
    if (response.url().includes('/api/auth/')) {
      console.log('API RESPONSE:', response.url(), response.status());
    }
  });

  const baseURL = 'http://localhost:8080';

  // Setup inicial de senha
  await page.goto(`${baseURL}/setup`);
  await page.waitForURL('**/setup');
  await page.screenshot({ path: 'debug-setup-page.png', fullPage: true });

  const passwordInput = page.locator('[data-testid="password-input"]').first();
  await passwordInput.fill(TEST_PASSWORD);

  const confirmPasswordInput = page.locator('[data-testid="confirm-password-input"]');
  if (await confirmPasswordInput.isVisible()) {
    await confirmPasswordInput.fill(TEST_PASSWORD);
  }

  const submitBtn = page.locator('[data-testid="submit-btn"]');
  await submitBtn.click();
  
  // Wait for either settings (if auto-login worked) or login page
  try {
    await page.waitForURL('**/settings**', { timeout: 15000 });
    console.log('Setup completed, redirected to settings');
  } catch {
    // If redirected to login, log in
    console.log('Redirected to login, logging in...');
    await page.waitForURL('**/login');
    await page.screenshot({ path: 'debug-login-page.png', fullPage: true });
    
    const loginPasswordInput = page.locator('[data-testid="password-input"]').first();
    await loginPasswordInput.fill(TEST_PASSWORD);
    const loginSubmitBtn = page.locator('[data-testid="submit-btn"]');
    await loginSubmitBtn.click();
    
    // Wait for network idle and check URL
    await page.waitForLoadState('networkidle');
    await page.waitForTimeout(3000);
    console.log('URL after login:', page.url());
    
    // Check auth store state
    const authState = await page.evaluate(() => {
      // @ts-ignore
      const app = document.querySelector('#app').__vue_app__;
      if (app) {
        const store = app._context.provides.get('pinia')?.state?.value?.auth;
        return store;
      }
      return null;
    });
    console.log('Auth store state:', JSON.stringify(authState, null, 2));
    
    // Check cookies
    const cookies = await page.context().cookies();
    console.log('Cookies after login:', JSON.stringify(cookies, null, 2));
    
    await page.screenshot({ path: 'debug-after-login.png', fullPage: true });
    
    // If still on login, check for error
    if (page.url().includes('/login')) {
      const errorMsg = await page.locator('[data-testid="login-error"]').textContent().catch(() => '');
      console.log('Login error:', errorMsg);
    }
    
    await page.waitForURL('**/settings**', { timeout: 15000 });
    console.log('Login after setup completed');
  }

  await page.context().storageState({ path: 'storageState.json' });
  await browser.close();
}

export default globalSetup;