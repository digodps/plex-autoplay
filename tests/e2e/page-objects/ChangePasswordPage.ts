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
    await this.page.waitForLoadState('networkidle');
    console.log('ChangePasswordPage URL:', this.page.url());
    await this.currentInput.waitFor({ state: 'visible', timeout: 15000 });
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
    // Ensure page is loaded and elements are visible
    await this.page.locator('[data-testid="change-password-form"]').waitFor({ state: 'visible', timeout: 15000 });
    await this.currentInput.waitFor({ state: 'visible', timeout: 15000 });
    await this.fillCurrent(current);
    await this.fillNew(newPassword);
    await this.fillConfirm(newPassword);
    // Listen for API response
    const apiPromise = this.page.waitForResponse(r => r.url().includes('/api/auth/password') && r.request().method() === 'PUT');
    await this.submit();
    const apiResponse = await apiPromise;
    console.log('changePassword - API response status:', apiResponse.status());
    const responseText = await apiResponse.text();
    if (responseText) {
      console.log('changePassword - API response body:', responseText);
    }
    // Wait for network idle
    await this.page.waitForLoadState('networkidle');
    console.log('changePassword - after networkidle, URL:', this.page.url());
    // Check for success or error toast
    try {
      await this.successToast.waitFor({ state: 'visible', timeout: 10000 });
      console.log('changePassword - success toast appeared');
    } catch {
      try {
        await this.errorToast.waitFor({ state: 'visible', timeout: 2000 });
        const errorText = await this.errorToast.textContent();
        console.log('changePassword - error toast:', errorText);
      } catch {
        console.log('changePassword - no toast appeared');
        const content = await this.page.content();
        console.log('changePassword - page content:', content.substring(0, 5000));
      }
      throw new Error('Password change did not show success toast');
    }
    // Password change doesn't redirect, stay on page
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