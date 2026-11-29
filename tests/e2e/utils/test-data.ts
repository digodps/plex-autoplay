import { type APIRequestContext } from '@playwright/test';

export async function seedTestData(request: APIRequestContext) {
  // Seeds test data via API if needed
  // Currently using mock data, API seeding optional
}

export async function cleanupTestData(request: APIRequestContext) {
  // Clean up test data after tests if needed
  // Currently using mock data, API cleanup optional
}