import { http, HttpResponse } from 'msw';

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

export const filesystemMockHandlers = [
  http.get('/api/filesystem/directories', ({ request }) => {
    const url = new URL(request.url);
    const path = url.searchParams.get('path') || '/';

    const entries = mockFs[path] || [];
    const parent = path !== '/' ? path.substring(0, path.lastIndexOf('/')) || '/' : null;

    return HttpResponse.json({ path, parent, entries });
  }),
];