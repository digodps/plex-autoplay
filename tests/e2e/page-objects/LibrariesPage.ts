import { type Page, type Locator } from '@playwright/test';

export class LibrariesPage {
  readonly page: Page;
  readonly libraryCards: Locator;
  readonly scanBtn: Locator;
  readonly syncBadge: Locator;
  readonly logsDrawer: Locator;
  readonly logsTable: Locator;
  readonly logFilter: Locator;

  constructor(page: Page) {
    this.page = page;
    this.libraryCards = page.locator('[data-testid="library-card"]');
    this.scanBtn = page.locator('[data-testid="scan-btn"]');
    this.syncBadge = page.locator('[data-testid="sync-badge"]');
    this.logsDrawer = page.locator('[data-testid="logs-drawer"]');
    this.logsTable = page.locator('[data-testid="logs-table"]');
    this.logFilter = page.locator('[data-testid="log-filter"]');
  }

  async goto() {
    await this.page.goto('/libraries');
    await this.page.waitForURL('**/libraries');
    await this.libraryCards.first().waitFor({ state: 'visible' });
  }

  async getLibraryCount(): Promise<number> {
    return this.libraryCards.count();
  }

  async clickScan(libraryIndex: number = 0) {
    const cards = this.libraryCards;
    await cards.nth(libraryIndex).locator('[data-testid="scan-btn"]').click();
  }

  async expectSyncStatus(status: 'completed' | 'running' | 'failed') {
    await expect(this.syncBadge).toContainText(status);
  }

  async openLogs() {
    await this.page.locator('[data-testid="view-logs-btn"]').click();
    await this.logsDrawer.waitFor({ state: 'visible' });
    await this.logsTable.waitFor({ state: 'visible' });
  }

  async filterLogs(level: string) {
    await this.logFilter.fill(level);
  }
}