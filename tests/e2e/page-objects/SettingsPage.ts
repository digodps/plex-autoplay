import { type Page, type Locator } from '@playwright/test';

export class SettingsPage {
  readonly page: Page;
  readonly tabs: Locator;
  readonly generalForm: Locator;
  readonly plexForm: Locator;
  readonly themeSelect: Locator;
  readonly advancedSection: Locator;
  readonly appNameInput: Locator;
  readonly languageSelect: Locator;
  readonly plexUrlInput: Locator;
  readonly plexTokenInput: Locator;
  readonly validatePlexBtn: Locator;
  readonly changePasswordLink: Locator;

  constructor(page: Page) {
    this.page = page;
    this.tabs = page.locator('[data-testid="settings-tab"]');
    this.generalForm = page.locator('[data-testid="general-form"]');
    this.plexForm = page.locator('[data-testid="plex-form"]');
    this.themeSelect = page.locator('[data-testid="theme-select"]');
    this.advancedSection = page.locator('[data-testid="advanced-section"]');
    this.appNameInput = page.locator('[data-testid="app-name-input"]');
    this.languageSelect = page.locator('[data-testid="language-select"]');
    this.plexUrlInput = page.locator('[data-testid="plex-url-input"]');
    this.plexTokenInput = page.locator('[data-testid="plex-token-input"]');
    this.validatePlexBtn = page.locator('[data-testid="validate-plex-btn"]');
    this.changePasswordLink = page.locator('[data-testid="change-password-link"]');
  }

  async goto() {
    await this.page.goto('/settings');
    await this.page.waitForURL('**/settings');
    await this.generalForm.waitFor({ state: 'visible' });
  }

  async clickTab(tabName: string) {
    await this.tabs.filter({ hasText: tabName }).click();
    await this.page.waitForTimeout(100);
  }

  async setAppName(name: string) {
    await this.appNameInput.fill(name);
    await this.page.locator('[data-testid="save-general-btn"]').click();
    await this.page.locator('[data-testid="toast-success"]').waitFor({ state: 'visible' });
  }

  async setLanguage(lang: 'pt-BR' | 'en' | 'es') {
    await this.languageSelect.selectOption(lang);
    await this.page.locator('[data-testid="save-general-btn"]').click();
    await this.page.locator('[data-testid="toast-success"]').waitFor({ state: 'visible' });
  }

  async setPlexUrl(url: string) {
    await this.plexUrlInput.fill(url);
  }

  async setPlexToken(token: string) {
    await this.plexTokenInput.fill(token);
  }

  async validatePlexConnection() {
    await this.validatePlexBtn.click();
    await this.page.locator('[data-testid="toast-success"]').waitFor({ state: 'visible' });
  }

  async selectTheme(theme: 'auto' | 'light' | 'dark') {
    await this.themeSelect.click();
    await this.page.locator(`[data-testid="theme-option-${theme}"]`).click();
    await this.page.waitForTimeout(100);
  }

  async gotoChangePassword() {
    await this.changePasswordLink.click();
    await this.page.waitForURL('**/change-password');
  }
}