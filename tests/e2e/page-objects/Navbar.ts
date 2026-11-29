import { type Page, type Locator } from '@playwright/test';

export class Navbar {
  readonly page: Page;
  readonly navbar: Locator;
  readonly logo: Locator;
  readonly navPills: Locator;
  readonly themeSelect: Locator;
  readonly localeSelect: Locator;
  readonly logoutBtn: Locator;

  constructor(page: Page) {
    this.page = page;
    this.navbar = page.locator('[data-testid="navbar"]');
    this.logo = page.locator('[data-testid="navbar-logo"]');
    this.navPills = page.locator('[data-testid="nav-pill"]');
    this.themeSelect = page.locator('[data-testid="theme-select"]');
    this.localeSelect = page.locator('[data-testid="locale-select"]');
    this.logoutBtn = page.locator('[data-testid="logout-btn"]');
  }

  async gotoDashboard() {
    await this.navPills.filter({ hasText: 'Painel' }).click();
    await this.page.waitForURL('**/');
  }

  async gotoLibraries() {
    await this.navPills.filter({ hasText: 'Bibliotecas' }).click();
    await this.page.waitForURL('**/libraries');
  }

  async gotoSeries() {
    await this.navPills.filter({ hasText: 'Séries' }).click();
    await this.page.waitForURL('**/series');
  }

  async gotoMarkers() {
    await this.navPills.filter({ hasText: 'Marcadores' }).click();
    await this.page.waitForURL('**/markers');
  }

  async gotoSettings() {
    await this.navPills.filter({ hasText: 'Configurações' }).click();
    await this.page.waitForURL('**/settings');
  }

  async openThemeDropdown() {
    await this.themeSelect.click();
  }

  async selectTheme(theme: 'auto' | 'light' | 'dark') {
    await this.openThemeDropdown();
    await this.page.locator(`[data-testid="theme-option-${theme}"]`).click();
    await this.page.waitForTimeout(100);
  }

  async openLocaleDropdown() {
    await this.localeSelect.click();
  }

  async selectLocale(locale: 'pt-BR' | 'en' | 'es') {
    await this.openLocaleDropdown();
    await this.page.locator(`[data-testid="locale-option-${locale}"]`).click();
    await this.page.waitForTimeout(100);
  }

  async logout() {
    await this.logoutBtn.click();
    await this.page.waitForURL('**/login');
  }

  async gotoChangePassword() {
    await this.page.goto('/change-password');
    await this.page.waitForURL('**/change-password');
  }
}