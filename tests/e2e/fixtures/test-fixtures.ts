import { test as base, type Page } from '@playwright/test';
import { setupAllMocks } from '../mocks';

type TestFixtures = {
  page: Page;
};

export const test = base.extend<TestFixtures>({
  page: async ({ page }, use) => {
    setupAllMocks(page);
    await use(page);
  },
});

export { expect } from '@playwright/test';