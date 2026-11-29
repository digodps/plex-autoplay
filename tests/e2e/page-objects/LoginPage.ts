import { type Page, type Locator } from '@playwright/test';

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
    await this.page.goto('/login');
    await this.page.waitForURL('**/login');
  }

  async fillPassword(password: string) {
    await this.passwordInput.fill(password);
  }

  async submit() {
    await this.submitBtn.click();
  }

  async login(password: string = '@admin123') {
    await this.fillPassword(password);
    await this.submit();
    await this.page.waitForURL('**/');
  }

  async expectError(message?: string) {
    await this.errorToast.waitFor({ state: 'visible' });
    if (message) {
      await expect(this.errorToast).toContainText(message);
    }
  }
}