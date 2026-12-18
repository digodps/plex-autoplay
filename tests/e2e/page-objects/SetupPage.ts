import { type Page, type Locator } from '@playwright/test';
import { TEST_PASSWORD } from '../utils/testPassword';

export class SetupPage {
  readonly page: Page;
  readonly passwordInput: Locator;
  readonly submitBtn: Locator;
  readonly errorToast: Locator;

  constructor(page: Page) {
    this.page = page;
    this.passwordInput = page.locator('[data-testid="password-input"]').first();
    this.submitBtn = page.locator('[data-testid="submit-btn"]');
    this.errorToast = page.locator('[data-testid="toast-error"]');
  }

  async goto() {
    await this.page.goto('/setup');
    await this.page.waitForURL('**/setup');
  }

  async fillPassword(password: string) {
    await this.passwordInput.fill(password);
  }

  async submit() {
    await this.submitBtn.click();
  }

  async setup(password: string = TEST_PASSWORD) {
    await this.fillPassword(password);
    await this.submit();
    await this.page.waitForURL('**/');
    await this.page.goto('/settings');
    await this.page.waitForURL('**/settings');
    await this.page.locator('[data-testid="settings-tab"]').filter({ hasText: 'Plex' }).click();
    await this.page.locator('[data-testid="plex-form"]').waitFor({ state: 'visible' });
  }

  async expectError(message?: string) {
    await this.errorToast.waitFor({ state: 'visible' });
    if (message) {
      await expect(this.errorToast).toContainText(message);
    }
  }
}