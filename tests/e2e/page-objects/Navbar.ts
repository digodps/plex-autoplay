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
    await this.themeSelect.first().click();
  }

  async selectTheme(theme: 'auto' | 'light' | 'dark') {
    // ThemeSelect cycles through themes by clicking: auto -> light -> dark -> auto
    // Click until we reach the desired theme (max 3 clicks)
    for (let i = 0; i < 3; i++) {
      const currentTheme = await this.page.getAttribute('html', 'data-theme');
      if (currentTheme === theme) break;
      await this.themeSelect.first().click();
      await this.page.waitForTimeout(100);
    }
  }

  async openLocaleDropdown() {
    await this.localeSelect.first().click();
  }

  async selectLocale(locale: 'pt-BR' | 'en' | 'es') {
    // LocaleSelect cycles through locales by clicking the button: pt-BR -> en -> es -> pt-BR
    // Click until we reach the desired locale (max 3 clicks)
    for (let i = 0; i < 3; i++) {
      const currentLocale = await this.page.evaluate(() => {
        // Check localStorage for current locale
        return localStorage.getItem('locale') || 'pt-BR';
      });
      if (currentLocale === locale) break;
      await this.localeSelect.first().click();
      await this.page.waitForTimeout(100);
    }
  }

  async logout() {
    console.log('Navbar logout - starting');
    // Dismiss any toasts that might intercept clicks
    const toasts = this.page.locator('[data-testid^="toast-"]');
    const count = await toasts.count();
    console.log('Navbar logout - toast count:', count);
    for (let i = 0; i < count; i++) {
      const toast = toasts.nth(i);
      if (await toast.isVisible({ timeout: 1000 }).catch(() => false)) {
        console.log('Navbar logout - dismissing toast', i);
        await toast.click({ force: true });
        await this.page.waitForTimeout(500);
      }
    }
    // Wait for ALL toasts to be hidden (not just dismissed)
    await this.page.locator('[data-testid^="toast-"]').first().waitFor({ state: 'hidden', timeout: 10000 }).catch(() => {});
    await this.page.waitForTimeout(500);
    // Logout uses router.push (client-side navigation)
    // Use first visible logout button (desktop or mobile)
    const logoutBtn = this.page.locator('[data-testid="logout-btn"]').first();
    console.log('Navbar logout - clicking logout button');
    await logoutBtn.click({ force: true });
    console.log('Navbar logout - clicked, waiting for URL change');
    // Wait for client-side navigation to /login
    await this.page.waitForURL('**/login', { timeout: 20000 });
    console.log('After logout - URL:', this.page.url());
    // Wait for login form to be visible after logout redirect
    await this.page.locator('[data-testid="password-input"]').first().waitFor({ state: 'visible', timeout: 15000 });
    console.log('After logout - password input visible');
    const content = await this.page.content();
    console.log('After logout - content includes login-form:', content.includes('login-form'));
  }

  async gotoChangePassword() {
    await this.page.goto('/change-password');
    await this.page.waitForURL('**/change-password');
    console.log('gotoChangePassword - URL:', this.page.url());
    const cookies = await this.page.context().cookies();
    console.log('gotoChangePassword - cookies:', cookies.filter(c => c.name.includes('auth') || c.name.includes('refresh')));
    // Wait for current password input to be visible (indicates form is rendered)
    await this.page.locator('[data-testid="current-input"]').waitFor({ state: 'visible', timeout: 15000 });
  }
}