export type AppSettings = {
  appName: string;
  language: 'pt-BR' | 'en' | 'es';
  plexUrl: string;
  plexToken: string;
  theme: 'light' | 'dark' | 'auto';
  autoplay: boolean;
  librarySyncEnabled: boolean;
};

export const defaultSettings: AppSettings = {
  appName: 'Plex Autoplay',
  language: 'pt-BR',
  plexUrl: 'http://mock-plex:32400',
  plexToken: 'mock-token-123',
  theme: 'auto',
  autoplay: true,
  librarySyncEnabled: false,
};