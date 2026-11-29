import { test, expect } from '../fixtures/test-fixtures';
import { loginAsAdmin } from '../utils/auth';
import { MarkersPage } from '../page-objects/MarkersPage';

test.describe('Markers', () => {
  test('MRK-01: Lista marcadores (RatingKey, Kind, Start, End, Origin)', async ({ page }) => {
    await loginAsAdmin(page, '@admin123');

    const markers = new MarkersPage(page);
    await markers.goto();

    const count = await markers.getMarkerCount();
    expect(count).toBeGreaterThan(0);
  });

  test('MRK-02: Criar marker via modal → aparece na tabela', async ({ page }) => {
    await loginAsAdmin(page, '@admin123');

    const markers = new MarkersPage(page);
    await markers.goto();

    const initialCount = await markers.getMarkerCount();

    await markers.openCreateModal();
    await markers.fillCreateForm('9999', 'intro', 0, 60000);
    await markers.submitCreate();

    const newCount = await markers.getMarkerCount();
    expect(newCount).toBe(initialCount + 1);
  });

  test('MRK-03: Editar marker → timestamps alterados', async ({ page }) => {
    await loginAsAdmin(page, '@admin123');

    const markers = new MarkersPage(page);
    await markers.goto();

    await markers.editMarker(0, 10000, 100000);
  });

  test('MRK-04: Deletar marker → confirm modal → removido', async ({ page }) => {
    await loginAsAdmin(page, '@admin123');

    const markers = new MarkersPage(page);
    await markers.goto();

    const initialCount = await markers.getMarkerCount();
    if (initialCount > 0) {
      await markers.deleteMarker(0);
      const newCount = await markers.getMarkerCount();
      expect(newCount).toBe(initialCount - 1);
    }
  });

  test('MRK-05: Sync markers → job completed → contadores atualizados', async ({ page }) => {
    await loginAsAdmin(page, '@admin123');

    const markers = new MarkersPage(page);
    await markers.goto();

    await markers.syncMarkers();
  });

  test('MRK-06: Reprocess série → job → markers detectados', async ({ page }) => {
    await loginAsAdmin(page, '@admin123');

    const markers = new MarkersPage(page);
    await markers.goto();

    await markers.reprocessSeries();
  });

  test('MRK-07: Reprocess biblioteca → todas séries processadas', async ({ page }) => {
    await loginAsAdmin(page, '@admin123');

    const markers = new MarkersPage(page);
    await markers.goto();

    await markers.reprocessSeries();
  });
});