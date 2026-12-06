import { http, HttpResponse } from 'msw';
import { plexFixtures } from '../fixtures/plex-data';

export const plexMockHandlers = [
  // GET /identity
  http.get('*/identity', () => {
    return HttpResponse.json({
      machineIdentifier: 'mock-machine-id',
      friendlyName: 'Mock Plex Server',
      version: '1.40.0.7899',
      myPlex: true,
      myPlexMappingState: 'mapped',
      myPlexSigninState: 'signedin',
    });
  }),

  // GET /library/sections
  http.get('*/library/sections', () => {
    return HttpResponse.json({
      MediaContainer: {
        LibrarySection: plexFixtures.libraries.map((lib) => ({
          key: lib.key,
          title: lib.title,
          type: lib.type,
          agent: lib.agent,
          updatedAt: Math.floor(Date.now() / 1000),
        })),
      },
    });
  }),

  // GET /library/sections/{id}/all
  http.get('*/library/sections/:id/all', ({ params }) => {
    const series = plexFixtures.series.filter((s) => s.libraryKey === params.id);
    return HttpResponse.json({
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
    });
  }),

  // GET /library/metadata/{id} (episódios de uma série)
  http.get('*/library/metadata/:id', ({ params }) => {
    const episodes = plexFixtures.episodes.filter((e) => e.parentRatingKey === params.id);
    return HttpResponse.json({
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
    });
  }),

  // GET /photo/:/transcode (imagens - retorna placeholder JPEG mínimo)
  http.get('*/photo/:/transcode*', () => {
    const jpegHeader = new Uint8Array([0xff, 0xd8, 0xff, 0xe0, 0x00, 0x10, 0x4a, 0x46, 0x49, 0x46, 0x00]);
    return new HttpResponse(jpegHeader, {
      headers: { 'Content-Type': 'image/jpeg' },
    });
  }),
];