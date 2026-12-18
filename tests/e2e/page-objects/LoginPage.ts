import { type Page, type Locator } from '@playwright/test';
import { TEST_PASSWORD } from '../utils/testPassword';

export class LoginPage {
  readonly page: Page;
  readonly passwordInput: Locator;
  readonly submitBtn: Locator;
  readonly errorToast: Locator;

  constructor(page: Page) {
    this.page = page;
    this.passwordInput = page.locator('[data-testid="password-input"]').first();
    this.submitBtn = page.locator('[data-testid="submit-btn"]');
    this.errorToast = page.locator('[data-testid="login-error"]');
  }

  async goto() {
    const currentUrl = this.page.url();
    if (!currentUrl.includes('/login')) {
      await this.page.goto('/login');
      await this.page.waitForURL('**/login');
    }
    // Wait for password input to be visible (indicates Vue app mounted)
    await this.passwordInput.waitFor({ state: 'visible', timeout: 15000 });
  }

  async fillPassword(password: string) {
    await this.passwordInput.fill(password);
  }

  async submit() {
    await this.submitBtn.click();
  }

  async login(password: string = TEST_PASSWORD) {
    await this.fillPassword(password);
    await this.submit();
    await this.page.waitForLoadState('networkidle');
    // Wait for navigation to complete (router guard may redirect)
    await this.page.waitForURL('**/', { timeout: 30000 });
  }

  async expectError(message?: string) {
    await this.errorToast.waitFor({ state: 'visible' });
    if (message) {
      await expect(this.errorToast).toContainText(message);
    }
  }
}