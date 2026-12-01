import { type Page, type Locator } from '@playwright/test';

export class SettingsPage {
  readonly page: Page;
  readonly tabsNav: Locator;
  readonly plexUrlInput: Locator;
  readonly plexTokenInput: Locator;
  readonly validatePlexBtn: Locator;
  readonly mediaRootInput: Locator;
  readonly mediaRootAddBtn: Locator;
  readonly mediaRootItem: Locator;
  readonly saveBtn: Locator;
  readonly currentPasswordInput: Locator;
  readonly newPasswordInput: Locator;
  readonly confirmPasswordInput: Locator;
  readonly changePasswordBtn: Locator;

  constructor(page: Page) {
    this.page = page;
    this.tabsNav = page.locator('[data-testid="settings-tabs"]');
    this.plexUrlInput = page.locator('[data-testid="plex-url-input"]');
    this.plexTokenInput = page.locator('[data-testid="plex-token-input"]');
    this.validatePlexBtn = page.locator('[data-testid="validate-plex-btn"]');
    this.mediaRootInput = page.locator('[data-testid="media-root-input"]');
    this.mediaRootAddBtn = page.locator('[data-testid="media-root-add-btn"]');
    this.mediaRootItem = page.locator('[data-testid="media-root-item"]');
    this.saveBtn = page.locator('[data-testid="settings-save-btn"]');
    this.currentPasswordInput = page.locator('[data-testid="current-password-input"]');
    this.newPasswordInput = page.locator('[data-testid="new-password-input"]');
    this.confirmPasswordInput = page.locator('[data-testid="confirm-password-input"]');
    this.changePasswordBtn = page.locator('[data-testid="change-password-btn"]');
  }

  async goto() {
    await this.page.goto('/settings');
    await this.page.waitForURL('**/settings');
    await this.tabsNav.waitFor({ state: 'visible' });
  }

  /** Navega por uma aba pelo id da tab (plex | theme | security), independente do locale. */
  async clickTab(tabId: string) {
    await this.page.locator(`[data-testid="settings-tab-${tabId}"]`).click();
    await this.page.waitForTimeout(100);
  }

  async setPlexUrl(url: string) {
    await this.plexUrlInput.fill(url);
  }

  async setPlexToken(token: string) {
    await this.plexTokenInput.fill(token);
  }

  async validatePlexConnection() {
    await this.validatePlexBtn.click();
    await this.page.locator('[data-testid="plex-connection-success"]').waitFor({ state: 'visible' });
  }

  /** Dispara o teste de conexão e espera o bloco de erro aparecer. */
  async expectPlexConnectionError() {
    await this.validatePlexBtn.click();
    await this.page.locator('[data-testid="plex-connection-error"]').waitFor({ state: 'visible' });
  }

  async addMediaRoot(root: string) {
    await this.mediaRootInput.fill(root);
    await this.mediaRootAddBtn.click();
    await this.mediaRootItem.filter({ hasText: root }).waitFor({ state: 'visible' });
  }

  /** Salva as configurações da aba Plex e espera o toast de sucesso. */
  async saveSettings() {
    await this.saveBtn.click();
    await this.page.locator('[data-testid="toast-success"]').waitFor({ state: 'visible' });
  }

  /** Seleciona o modo do tema (auto | light | dark) pelos radios da aba Theme. */
  async selectTheme(mode: 'auto' | 'light' | 'dark') {
    await this.page.locator(`[data-testid="theme-mode-${mode}"]`).click();
  }

  /** Preenche e submete o form de troca de senha da aba Security. */
  async changePassword(current: string, next: string) {
    await this.currentPasswordInput.fill(current);
    await this.newPasswordInput.fill(next);
    await this.confirmPasswordInput.fill(next);
    await this.changePasswordBtn.click();
    await this.page.locator('[data-testid="toast-success"]').waitFor({ state: 'visible' });
  }
}
