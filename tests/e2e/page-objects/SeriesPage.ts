import { type Page, type Locator } from '@playwright/test';

export class SeriesPage {
  readonly page: Page;
  readonly seriesGrid: Locator;
  readonly seriesSearch: Locator;
  readonly seriesCard: Locator;
  readonly episodesDrawer: Locator;
  readonly pagination: Locator;

  constructor(page: Page) {
    this.page = page;
    this.seriesGrid = page.locator('[data-testid="series-grid"]');
    this.seriesSearch = page.locator('[data-testid="series-search"]');
    this.seriesCard = page.locator('[data-testid="series-card"]');
    this.episodesDrawer = page.locator('[data-testid="episodes-drawer"]');
    this.pagination = page.locator('[data-testid="pagination"]');
  }

  async goto(sectionKey: string = '1') {
    await this.page.goto(`/series/${sectionKey}`);
    await this.page.waitForURL(`**/series/${sectionKey}`);
    await this.seriesGrid.waitFor({ state: 'visible' });
  }

  async getVisibleSeriesCount(): Promise<number> {
    return this.seriesCard.count();
  }

  async search(query: string) {
    await this.seriesSearch.fill(query);
    await this.page.waitForTimeout(300); // debounce
  }

  async openSeries(seriesTitle: string) {
    await this.seriesCard.filter({ hasText: seriesTitle }).click();
    await this.episodesDrawer.waitFor({ state: 'visible' });
  }

  async getSeriesTitles(): Promise<string[]> {
    const cards = await this.seriesCard.all();
    const titles: string[] = [];
    for (const card of cards) {
      const text = await card.textContent();
      if (text) titles.push(text.trim());
    }
    return titles;
  }
}