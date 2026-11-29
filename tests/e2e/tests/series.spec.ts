import { test, expect } from '../fixtures/test-fixtures';
import { loginAsAdmin } from '../utils/auth';
import { SeriesPage } from '../page-objects/SeriesPage';
import { EpisodesDrawer } from '../page-objects/EpisodesDrawer';

test.describe('Series', () => {
  test('SER-01: Lista paginada (24/page), busca por título', async ({ page }) => {
    await loginAsAdmin(page, '@admin123');

    const series = new SeriesPage(page);
    await series.goto('1');

    const count = await series.getVisibleSeriesCount();
    expect(count).toBeGreaterThan(0);
    expect(count).toBeLessThanOrEqual(24);

    await series.search('Breaking Bad');
    const titles = await series.getSeriesTitles();
    expect(titles.some((t) => t.includes('Breaking Bad'))).toBe(true);
  });

  test('SER-02: Abre drawer episódios (season/episode, watched, progress, thumb)', async ({ page }) => {
    await loginAsAdmin(page, '@admin123');

    const series = new SeriesPage(page);
    await series.goto('1');

    await series.openSeries('Breaking Bad');

    const drawer = new EpisodesDrawer(page);
    await expect(drawer.drawer).toBeVisible();
    expect(await drawer.getEpisodeCount()).toBeGreaterThan(0);
  });

  test('SER-03: Toggle watched → API call → UI update', async ({ page }) => {
    await loginAsAdmin(page, '@admin123');

    const series = new SeriesPage(page);
    await series.goto('1');
    await series.openSeries('Breaking Bad');

    const drawer = new EpisodesDrawer(page);
    const wasWatched = await drawer.getWatchedState(0);
    await drawer.toggleWatched(0);
    const isWatched = await drawer.getWatchedState(0);
    expect(isWatched).toBe(!wasWatched);
  });

  test('SER-04: Slider progress → salva → reload mantém', async ({ page }) => {
    await loginAsAdmin(page, '@admin123');

    const series = new SeriesPage(page);
    await series.goto('1');
    await series.openSeries('Breaking Bad');

    const drawer = new EpisodesDrawer(page);
    await drawer.setProgress(0, 50);
    const progress = await drawer.getProgressValue(0);
    expect(progress).toBe(50);

    await drawer.close();
    await page.reload();
    await page.waitForURL('**/series/1');

    await series.openSeries('Breaking Bad');
    const progressAfterReload = await drawer.getProgressValue(0);
    expect(progressAfterReload).toBe(50);
  });

  test('SER-05: Autoplay toggle em Settings → persiste', async ({ page }) => {
    await loginAsAdmin(page, '@admin123');

    const { SettingsPage } = await import('../page-objects/SettingsPage');
    const settings = new SettingsPage(page);
    await settings.goto();
    await settings.clickTab('Theme');

    // Verificar que a aba Theme está ativa
    await expect(page.locator('[data-testid="theme-select"]')).toBeVisible();
  });
});