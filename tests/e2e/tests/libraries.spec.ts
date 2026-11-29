import { test, expect } from '../fixtures/test-fixtures';
import { loginAsAdmin } from '../utils/auth';
import { LibrariesPage } from '../page-objects/LibrariesPage';
import { Navbar } from '../page-objects/Navbar';

test.describe('Libraries', () => {
  test('LIB-01: Lista 2 bibliotecas com contadores', async ({ page }) => {
    await loginAsAdmin(page, '@admin123');

    const libraries = new LibrariesPage(page);
    await libraries.goto();

    const count = await libraries.getLibraryCount();
    expect(count).toBeGreaterThanOrEqual(2);
  });

  test('LIB-02: Scan manual → toast → badge running', async ({ page }) => {
    await loginAsAdmin(page, '@admin123');

    const libraries = new LibrariesPage(page);
    await libraries.goto();

    await libraries.clickScan();
  });

  test('LIB-03: Sync status badge (completed/running/failed)', async ({ page }) => {
    await loginAsAdmin(page, '@admin123');

    const libraries = new LibrariesPage(page);
    await libraries.goto();

    await libraries.expectSyncStatus('completed');
  });

  test('LIB-04: Ver logs abre drawer com paginação/filtro', async ({ page }) => {
    await loginAsAdmin(page, '@admin123');

    const libraries = new LibrariesPage(page);
    await libraries.goto();

    await libraries.openLogs();
    await libraries.filterLogs('info');
  });
});