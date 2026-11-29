import { type Page, type Locator } from '@playwright/test';

export class MarkersPage {
  readonly page: Page;
  readonly markersTable: Locator;
  readonly markerRows: Locator;
  readonly createBtn: Locator;
  readonly editBtn: Locator;
  readonly deleteBtn: Locator;
  readonly syncBtn: Locator;
  readonly reprocessBtn: Locator;
  readonly createModal: Locator;
  readonly editModal: Locator;
  readonly confirmModal: Locator;

  constructor(page: Page) {
    this.page = page;
    this.markersTable = page.locator('[data-testid="markers-table"]');
    this.markerRows = page.locator('[data-testid="marker-row"]');
    this.createBtn = page.locator('[data-testid="create-marker-btn"]');
    this.editBtn = page.locator('[data-testid="edit-marker-btn"]');
    this.deleteBtn = page.locator('[data-testid="delete-marker-btn"]');
    this.syncBtn = page.locator('[data-testid="sync-markers-btn"]');
    this.reprocessBtn = page.locator('[data-testid="reprocess-marker-btn"]');
    this.createModal = page.locator('[data-testid="create-marker-modal"]');
    this.editModal = page.locator('[data-testid="edit-marker-modal"]');
    this.confirmModal = page.locator('[data-testid="confirm-delete-modal"]');
  }

  async goto() {
    await this.page.goto('/markers');
    await this.page.waitForURL('**/markers');
    await this.markersTable.waitFor({ state: 'visible' });
  }

  async getMarkerCount(): Promise<number> {
    return this.markerRows.count();
  }

  async openCreateModal() {
    await this.createBtn.click();
    await this.createModal.waitFor({ state: 'visible' });
  }

  async fillCreateForm(ratingKey: string, kind: string, startMs: number, endMs: number) {
    await this.page.locator('[data-testid="marker-rating-key"]').fill(ratingKey);
    await this.page.locator('[data-testid="marker-kind"]').fill(kind);
    await this.page.locator('[data-testid="marker-start-ms"]').fill(String(startMs));
    await this.page.locator('[data-testid="marker-end-ms"]').fill(String(endMs));
  }

  async submitCreate() {
    await this.page.locator('[data-testid="marker-submit-btn"]').click();
    await this.createModal.waitFor({ state: 'hidden' });
  }

  async editMarker(rowIndex: number, startMs: number, endMs: number) {
    const row = this.markerRows.nth(rowIndex);
    await row.locator('[data-testid="edit-marker-btn"]').click();
    await this.editModal.waitFor({ state: 'visible' });
    await this.page.locator('[data-testid="marker-start-ms"]').fill(String(startMs));
    await this.page.locator('[data-testid="marker-end-ms"]').fill(String(endMs));
    await this.page.locator('[data-testid="marker-submit-btn"]').click();
    await this.editModal.waitFor({ state: 'hidden' });
  }

  async deleteMarker(rowIndex: number) {
    const row = this.markerRows.nth(rowIndex);
    await row.locator('[data-testid="delete-marker-btn"]').click();
    await this.confirmModal.waitFor({ state: 'visible' });
    await this.page.locator('[data-testid="confirm-delete-yes"]').click();
    await this.confirmModal.waitFor({ state: 'hidden' });
  }

  async syncMarkers() {
    await this.syncBtn.click();
  }

  async reprocessSeries() {
    await this.reprocessBtn.click();
  }

  async expectMarkerDeleted() {
    await expect(this.markerRows.first()).toHaveCount(0);
  }
}