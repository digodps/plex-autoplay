import { type Page, type Route } from '@playwright/test';
import { plexFixtures } from '../fixtures/plex-data';

export const mockHandlers = [];

export function setupPlexMocks(page: Page) {
  // Obs: NÃO mockar */identity aqui. O fluxo de teste de conexão é
  // browser -> POST /api/plex/identity (API real) -> app -> Plex. A camada
  // app->Plex é coberta pelo serviço plex-mock do docker-compose.test.yml
  // (tests/e2e/mock-plex/server.cjs). Um page.route('*/identity') sequestra
  // a chamada à API do próprio app e quebra a validação.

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
  setupSyncMocks(page);
}

export function setupSyncMocks(page: Page) {
  // POST /api/sync/run - All modes
  page.route('**/api/sync/run', async (route: Route) => {
    const request = route.request();
    const body = JSON.parse(request.postData() || '{}') as { mode: string; libraryKey?: string; seriesKey?: string; episodeRatingKey?: string };

    let response;
    switch (body.mode) {
      case 'All':
        response = {
          librariesScanned: 2,
          totalEpisodes: 10,
          episodesSucceeded: 10,
          episodesFailed: 0,
          totalMarkersFound: 20,
          totalMarkersAdded: 18,
          totalMarkersSkipped: 2,
          episodeResults: [
            { ratingKey: '1001', episodeTitle: 'S01E01', success: true, markersFound: 2, markersAdded: 2, markersSkipped: 0, errorMessage: null },
            { ratingKey: '1002', episodeTitle: 'S01E02', success: true, markersFound: 2, markersAdded: 2, markersSkipped: 0, errorMessage: null },
          ],
          duration: '00:00:05.123'
        };
        break;

      case 'Library':
        response = {
          librariesScanned: 1,
          totalEpisodes: 5,
          episodesSucceeded: 5,
          episodesFailed: 0,
          totalMarkersFound: 10,
          totalMarkersAdded: 9,
          totalMarkersSkipped: 1,
          episodeResults: [
            { ratingKey: '2001', episodeTitle: 'S01E01', success: true, markersFound: 2, markersAdded: 2, markersSkipped: 0, errorMessage: null },
          ],
          duration: '00:00:02.456'
        };
        break;

      case 'Series':
        response = {
          librariesScanned: 1,
          totalEpisodes: 3,
          episodesSucceeded: 3,
          episodesFailed: 0,
          totalMarkersFound: 6,
          totalMarkersAdded: 6,
          totalMarkersSkipped: 0,
          episodeResults: [
            { ratingKey: '3001', episodeTitle: 'S01E01', success: true, markersFound: 2, markersAdded: 2, markersSkipped: 0, errorMessage: null },
            { ratingKey: '3002', episodeTitle: 'S01E02', success: true, markersFound: 2, markersAdded: 2, markersSkipped: 0, errorMessage: null },
            { ratingKey: '3003', episodeTitle: 'S01E03', success: true, markersFound: 2, markersAdded: 2, markersSkipped: 0, errorMessage: null },
          ],
          duration: '00:00:01.789'
        };
        break;

      case 'Episode':
        response = {
          librariesScanned: 1,
          totalEpisodes: 1,
          episodesSucceeded: 1,
          episodesFailed: 0,
          totalMarkersFound: 2,
          totalMarkersAdded: 2,
          totalMarkersSkipped: 0,
          episodeResults: [
            { ratingKey: body.episodeRatingKey || '4001', episodeTitle: 'S01E01', success: true, markersFound: 2, markersAdded: 2, markersSkipped: 0, errorMessage: null },
          ],
          duration: '00:00:00.512'
        };
        break;

      default:
        await route.fulfill({ status: 400, json: { error: 'Invalid mode' } });
        return;
    }

    await route.fulfill({ json: response });
  });
}