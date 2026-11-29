import { type Page, type Route } from '@playwright/test';
import { plexFixtures } from '../fixtures/plex-data';

export const mockHandlers = [];

export function setupPlexMocks(page: Page) {
  // GET /identity
  page.route('*/identity', async (route: Route) => {
    await route.fulfill({
      json: {
        machineIdentifier: 'mock-machine-id',
        friendlyName: 'Mock Plex Server',
        version: '1.40.0.7899',
        myPlex: true,
        myPlexMappingState: 'mapped',
        myPlexSigninState: 'signedin',
      },
    });
  });

  // GET /library/sections
  page.route('*/library/sections', async (route: Route) => {
    await route.fulfill({
      json: {
        MediaContainer: {
          Directory: plexFixtures.libraries.map((lib) => ({
            key: lib.key,
            title: lib.title,
            type: lib.type,
            agent: lib.agent,
            updatedAt: Math.floor(Date.now() / 1000),
          })),
        },
      },
    });
  });

  // GET /library/sections/{id}/all
  page.route('*/library/sections/*/all', async (route: Route) => {
    const url = route.request().url();
    const match = url.match(/\/library\/sections\/([^/]+)\/all/);
    const sectionKey = match?.[1];
    const series = sectionKey ? plexFixtures.series.filter((s) => s.libraryKey === sectionKey) : [];
    await route.fulfill({
      json: {
        MediaContainer: {
          Metadata: series.map((s) => ({
            ratingKey: s.ratingKey,
            key: s.ratingKey,
            title: s.title,
            summary: s.summary,
            thumb: s.thumb,
            type: 'show',
            Genre: s.genre ? [{ tag: s.genre }] : [],
          })),
        },
      },
    });
  });

  // GET /library/metadata/{id} (episódios)
  page.route('*/library/metadata/*', async (route: Route) => {
    const url = route.request().url();
    const match = url.match(/\/library\/metadata\/([^/?]+)/);
    const ratingKey = match?.[1];
    const episodes = ratingKey ? plexFixtures.episodes.filter((e) => e.parentRatingKey === ratingKey) : [];
    await route.fulfill({
      json: {
        MediaContainer: {
          Metadata: episodes.map((e) => ({
            ratingKey: e.ratingKey,
            key: e.ratingKey,
            title: e.title,
            parentIndex: e.parentIndex,
            index: e.index,
            thumb: e.thumb,
            type: 'episode',
          })),
        },
      },
    });
  });

  // GET /photo/:/transcode (imagens)
  page.route('*/photo/:/transcode*', async (route: Route) => {
    const jpegHeader = new Uint8Array([0xff, 0xd8, 0xff, 0xe0, 0x00, 0x10, 0x4a, 0x46, 0x49, 0x46, 0x00]);
    await route.fulfill({
      body: jpegHeader,
      contentType: 'image/jpeg',
    });
  });
}

export function setupFilesystemMocks(page: Page) {
  const mockFs: Record<string, { name: string; path: string }[]> = {
    '/': [
      { name: 'media', path: '/media' },
      { name: 'tv', path: '/tv' },
      { name: 'movies', path: '/movies' },
    ],
    '/media': [
      { name: 'tv', path: '/media/tv' },
      { name: 'movies', path: '/media/movies' },
    ],
    '/media/tv': [
      { name: 'Breaking Bad', path: '/media/tv/Breaking Bad' },
      { name: 'The Office', path: '/media/tv/The Office' },
      { name: 'Anime', path: '/media/tv/Anime' },
    ],
    '/media/tv/Breaking Bad': [
      { name: 'Season 1', path: '/media/tv/Breaking Bad/Season 1' },
      { name: 'Season 2', path: '/media/tv/Breaking Bad/Season 2' },
    ],
    '/media/tv/The Office': [
      { name: 'Season 1', path: '/media/tv/The Office/Season 1' },
      { name: 'Season 2', path: '/media/tv/The Office/Season 2' },
    ],
  };

  page.route('/api/filesystem/directories', async (route: Route) => {
    const url = new URL(route.request().url());
    const path = url.searchParams.get('path') || '/';
    const entries = mockFs[path] || [];
    const parent = path !== '/' ? path.substring(0, path.lastIndexOf('/')) || '/' : null;
    await route.fulfill({
      json: { path, parent, entries },
    });
  });
}

export function setupAllMocks(page: Page) {
  setupPlexMocks(page);
  setupFilesystemMocks(page);
}