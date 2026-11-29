import { type Page, type Locator } from '@playwright/test';

export class ChangePasswordPage {
  readonly page: Page;
  readonly currentInput: Locator;
  readonly newInput: Locator;
  readonly confirmInput: Locator;
  readonly submitBtn: Locator;
  readonly successToast: Locator;
  readonly errorToast: Locator;

  constructor(page: Page) {
    this.page = page;
    this.currentInput = page.locator('[data-testid="current-input"]');
    this.newInput = page.locator('[data-testid="new-input"]');
    this.confirmInput = page.locator('[data-testid="confirm-input"]');
    this.submitBtn = page.locator('[data-testid="submit-btn"]');
    this.successToast = page.locator('[data-testid="toast-success"]');
    this.errorToast = page.locator('[data-testid="toast-error"]');
  }

  async goto() {
    await this.page.goto('/change-password');
    await this.page.waitForURL('**/change-password');
  }

  async fillCurrent(password: string) {
    await this.currentInput.fill(password);
  }

  async fillNew(password: string) {
    await this.newInput.fill(password);
  }

  async fillConfirm(password: string) {
    await this.confirmInput.fill(password);
  }

  async submit() {
    await this.submitBtn.click();
  }

  async changePassword(current: string, newPassword: string) {
    await this.fillCurrent(current);
    await this.fillNew(newPassword);
    await this.fillConfirm(newPassword);
    await this.submit();
    await this.successToast.waitFor({ state: 'visible' });
    await this.page.waitForURL('**/');
  }

  async expectSuccess() {
    await this.successToast.waitFor({ state: 'visible' });
  }

  async expectError(message?: string) {
    await this.errorToast.waitFor({ state: 'visible' });
    if (message) {
      await expect(this.errorToast).toContainText(message);
    }
  }
}