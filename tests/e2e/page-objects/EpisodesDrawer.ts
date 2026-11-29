import { type Page, type Locator } from '@playwright/test';

export class EpisodesDrawer {
  readonly page: Page;
  readonly drawer: Locator;
  readonly episodeRows: Locator;
  readonly watchedToggle: Locator;
  readonly progressSlider: Locator;
  readonly closeBtn: Locator;

  constructor(page: Page) {
    this.page = page;
    this.drawer = page.locator('[data-testid="episodes-drawer"]');
    this.episodeRows = page.locator('[data-testid="episode-row"]');
    this.watchedToggle = page.locator('[data-testid="watched-toggle"]');
    this.progressSlider = page.locator('[data-testid="progress-slider"]');
    this.closeBtn = page.locator('[data-testid="close-drawer"]');
  }

  async isVisible(): Promise<boolean> {
    return this.drawer.isVisible();
  }

  async getEpisodeCount(): Promise<number> {
    return this.episodeRows.count();
  }

  async toggleWatched(episodeIndex: number) {
    const row = this.episodeRows.nth(episodeIndex);
    await row.locator('[data-testid="watched-toggle"]').click();
    await this.page.waitForTimeout(200); // API call
  }

  async setProgress(episodeIndex: number, progress: number) {
    const row = this.episodeRows.nth(episodeIndex);
    const slider = row.locator('[data-testid="progress-slider"]');
    await slider.fill(String(progress));
    await this.page.waitForTimeout(200); // API call
  }

  async getWatchedState(episodeIndex: number): Promise<boolean> {
    const row = this.episodeRows.nth(episodeIndex);
    return row.locator('[data-testid="watched-toggle"]').isChecked();
  }

  async getProgressValue(episodeIndex: number): Promise<number> {
    const row = this.episodeRows.nth(episodeIndex);
    const value = await row.locator('[data-testid="progress-slider"]').inputValue();
    return parseInt(value, 10);
  }

  async close() {
    await this.closeBtn.click();
    await this.drawer.waitFor({ state: 'hidden' });
  }
}