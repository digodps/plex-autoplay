import { test, expect } from '../fixtures/test-fixtures';

test('logs page test', async ({ page }) => {
  // Go directly to logs page - if not authenticated, will redirect to login
  await page.goto('/logs');

  // If redirected to login, fill password
  if (page.url().includes('/login') || page.url().includes('/setup')) {
    await page.fill('input[type="password"]', '@Admin123');
    await page.click('button[type="submit"]');
  }

  // Wait for navigation to logs page
  await page.waitForURL('**/logs');

  // Wait for the page to fully render (Vue component mounted)
  await page.waitForTimeout(3000);

  // Check if logs table or empty state is visible
  const logsHeading = page.locator('h1:has-text("Logs")');
  await expect(logsHeading).toBeVisible();

  // Check if filters are visible (using Portuguese placeholders since page lang is pt-BR)
  await expect(page.locator('input[placeholder*="Filtrar por ID do Job"]')).toBeVisible();
  await expect(page.locator('input[placeholder*="Buscar na mensagem"]')).toBeVisible();
});