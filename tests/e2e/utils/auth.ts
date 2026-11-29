import { type Page } from '@playwright/test';
import { LoginPage } from '../page-objects/LoginPage';
import { SetupPage } from '../page-objects/SetupPage';

export async function loginAsAdmin(page: Page, password: string = '@admin123') {
  const loginPage = new LoginPage(page);
  await loginPage.goto();
  
  // If already logged in, the login page will redirect to dashboard
  // Wait to see if we get redirected
  try {
    await page.waitForURL('**/', { timeout: 3000 });
    return; // Already logged in, redirected to dashboard
  } catch {
    // Not logged in, proceed with login
  }
  
  await loginPage.login(password);
}

export async function setupInitialPassword(page: Page, password: string = '@admin123') {
  const setupPage = new SetupPage(page);
  await setupPage.goto();
  await setupPage.setup(password);
}

export async function logout(page: Page) {
  const { Navbar } = await import('../page-objects/Navbar');
  const navbar = new Navbar(page);
  await navbar.logout();
}

export async function getStorageState(page: Page): Promise<string> {
  return JSON.stringify(await page.context().storageState());
}