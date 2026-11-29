import { type Page, type Locator } from '@playwright/test';

export class DashboardPage {
  readonly page: Page;
  readonly statsCards: Locator;
  readonly librariesCount: Locator;
  readonly seriesCount: Locator;
  readonly episodesCount: Locator;
  readonly markersCount: Locator;
  readonly sessionsTable: Locator;
  readonly lastProcessing: Locator;
  readonly quickActions: Locator;
  readonly scanBtn: Locator;
  readonly syncBtn: Locator;

  constructor(page: Page) {
    this.page = page;
    this.statsCards = page.locator('[data-testid="stats-cards"]');
    this.librariesCount = page.locator('[data-testid="stat-libraries"]');
    this.seriesCount = page.locator('[data-testid="stat-series"]');
    this.episodesCount = page.locator('[data-testid="stat-episodes"]');
    this.markersCount = page.locator('[data-testid="stat-markers"]');
    this.sessionsTable = page.locator('[data-testid="sessions-table"]');
    this.lastProcessing = page.locator('[data-testid="last-processing"]');
    this.quickActions = page.locator('[data-testid="quick-actions"]');
    this.scanBtn = page.locator('[data-testid="scan-btn"]');
    this.syncBtn = page.locator('[data-testid="sync-btn"]');
  }

  async goto() {
    await this.page.goto('/');
    await this.page.waitForURL('**/');
    await this.statsCards.waitFor({ state: 'visible' });
  }

  async getStatValue(label: string): Promise<string> {
    return this.page.locator(`[data-testid="stat-${label}"]`).textContent() ?? '';
  }

  async expectLibraries(count: number) {
    await expect(this.librariesCount).toContainText(String(count));
  }

  async expectSeries(count: number) {
    await expect(this.seriesCount).toContainText(String(count));
  }

  async expectEpisodes(count: number) {
    await expect(this.episodesCount).toContainText(String(count));
  }

  async expectMarkers(count: number) {
    await expect(this.markersCount).toContainText(String(count));
  }

  async clickScan() {
    await this.scanBtn.click();
  }

  async clickSync() {
    await this.syncBtn.click();
  }
}