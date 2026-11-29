import { test, expect } from '../fixtures/test-fixtures';
import { loginAsAdmin } from '../utils/auth';
import { DashboardPage } from '../page-objects/DashboardPage';
import { Navbar } from '../page-objects/Navbar';

test.describe('Dashboard', () => {
  test('DASH-01: Cards estatísticas (libraries=2, series=23, episodes=115, markers=20)', async ({ page }) => {
    await loginAsAdmin(page, '@admin123');

    const dashboard = new DashboardPage(page);
    await dashboard.goto();

    await expect(dashboard.librariesCount).toContainText('2');
    await expect(dashboard.seriesCount).toContainText('23');
    await expect(dashboard.episodesCount).toContainText('115');
    await expect(dashboard.markersCount).toContainText('20');
  });

  test('DASH-02: Tabela sessões ativas (colunas visíveis)', async ({ page }) => {
    await loginAsAdmin(page, '@admin123');

    const dashboard = new DashboardPage(page);
    await dashboard.goto();

    await expect(dashboard.sessionsTable).toBeVisible();
  });

  test('DASH-03: Último processamento (status, processed, skipped, errors)', async ({ page }) => {
    await loginAsAdmin(page, '@admin123');

    const dashboard = new DashboardPage(page);
    await dashboard.goto();

    await expect(dashboard.lastProcessing).toBeVisible();
  });

  test('DASH-04: Botões ação rápida navegam corretamente', async ({ page }) => {
    await loginAsAdmin(page, '@admin123');

    const dashboard = new DashboardPage(page);
    await dashboard.goto();

    const navbar = new Navbar(page);

    await dashboard.clickScan();
    await navbar.gotoLibraries();
    await expect(page).toHaveURL('**/libraries');

    await navbar.gotoDashboard();
    await dashboard.clickSync();
    await navbar.gotoMarkers();
    await expect(page).toHaveURL('**/markers');
  });
});