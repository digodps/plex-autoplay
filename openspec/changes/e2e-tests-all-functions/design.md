# Design: E2E Tests - All Functions

## Architecture Overview

```
tests/e2e/
├── mocks/
│   ├── plex-mock.ts          # MSW handlers para Plex API
│   ├── filesystem-mock.ts    # MSW handlers para filesystem
│   └── handlers.ts           # Exporta todos os handlers
├── fixtures/
│   ├── plex-data.ts          # Dados mock: libraries, series, episodes
│   ├── markers-data.ts       # Marcadores mock
│   └── settings-data.ts      # Configurações mock
├── page-objects/
│   ├── LoginPage.ts
│   ├── SetupPage.ts
│   ├── DashboardPage.ts
│   ├── LibrariesPage.ts
│   ├── SeriesPage.ts
│   ├── MarkersPage.ts
│   ├── SettingsPage.ts
│   └── Navbar.ts
├── utils/
│   ├── auth.ts               # Helpers de autenticação (storageState)
│   ├── test-data.ts          # Seed/cleanup de dados de teste
│   └── wait-utils.ts         # Esperas customizadas
├── tests/
│   ├── auth.spec.ts
│   ├── dashboard.spec.ts
│   ├── libraries.spec.ts
│   ├── series.spec.ts
│   ├── markers.spec.ts
│   └── settings.spec.ts
├── playwright.config.ts      # Atualizado com projects + baseURL
└── global-setup.ts           # Setup global (login once, storageState)
```

## Mock Strategy: MSW (Mock Service Worker)

**Por que MSW**: Intercepta requisições no nível de network (service worker), funciona tanto no browser real (Playwright) quanto em testes unitários. Não requer servidor separado.

### Plex Mock Handlers (`mocks/plex-mock.ts`)

```typescript
// GET /identity
http.get('*/identity', () => HttpResponse.json({
  machineIdentifier: 'mock-machine-id',
  friendlyName: 'Mock Plex Server',
  version: '1.40.0.7899',
  myPlex: true,
  myPlexMappingState: 'mapped',
  myPlexSigninState: 'signedin',
}))

// GET /library/sections
http.get('*/library/sections', () => HttpResponse.json({
  MediaContainer: {
    Directory: [
      { key: '1', title: 'TV Shows', type: 'show', agent: 'tv.plex.agents.series', updatedAt: Date.now()/1000 },
      { key: '2', title: 'Anime', type: 'show', agent: 'tv.plex.agents.anime', updatedAt: Date.now()/1000 },
    ]
  }
}))

// GET /library/sections/{id}/all
http.get('*/library/sections/:id/all', ({ params }) => {
  const series = plexFixtures.series.filter(s => s.libraryKey === params.id)
  return HttpResponse.json({ MediaContainer: { Metadata: series } })
})

// GET /library/metadata/{id} (episódios)
http.get('*/library/metadata/:id', ({ params }) => {
  const episodes = plexFixtures.episodes.filter(e => e.parentRatingKey === params.id)
  return HttpResponse.json({ MediaContainer: { Metadata: episodes } })
})

// GET /photo/:/transcode (imagens)
http.get('*/photo/:/transcode*', () => new HttpResponse(
  new Uint8Array([0xFF, 0xD8, 0xFF, 0xE0]), // JPEG header mínimo
  { headers: { 'Content-Type': 'image/jpeg' } }
))
```

### Filesystem Mock Handlers (`mocks/filesystem-mock.ts`)

```typescript
http.get('/api/filesystem/directories', ({ request }) => {
  const url = new URL(request.url)
  const path = url.searchParams.get('path') || '/'
  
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
    ],
  }
  
  const entries = mockFs[path] || []
  const parent = path !== '/' ? path.substring(0, path.lastIndexOf('/')) || '/' : null
  
  return HttpResponse.json({ path, parent, entries })
})
```

## Auth Strategy: storageState

**Fluxo**: Global setup faz login uma vez → salva `storageState.json` → testes reusam via `use: { storageState }`.

```typescript
// global-setup.ts
async function globalSetup() {
  const browser = await chromium.launch()
  const page = await browser.newPage()
  await page.goto('/setup')
  await page.fill('input[type="password"]', '@admin123')
  await page.click('button[type="submit"]')
  await page.waitForURL('**/')
  await page.context().storageState({ path: 'storageState.json' })
  await browser.close()
}

// playwright.config.ts
use: {
  storageState: 'storageState.json', // reusado por todos os testes
}
```

**Exceção**: Testes de setup/login usam `storageState: undefined` (contexto limpo).

## Page Objects Pattern

Cada view tem sua Page Object com métodos semânticos:

```typescript
// page-objects/SeriesPage.ts
export class SeriesPage {
  constructor(private page: Page) {}
  
  async goto(sectionKey: string) {
    await this.page.goto(`/series/${sectionKey}`)
    await this.page.waitForSelector('[data-testid="series-grid"]')
  }
  
  async search(query: string) {
    await this.page.fill('[data-testid="series-search"]', query)
    await this.page.waitForTimeout(300) // debounce
  }
  
  async openSeries(seriesTitle: string) {
    await this.page.click(`[data-testid="series-card"]:has-text("${seriesTitle}")`)
    await this.page.waitForSelector('[data-testid="episodes-drawer"]')
  }
  
  async getVisibleSeriesCount() {
    return this.page.locator('[data-testid="series-card"]').count()
  }
}
```

## Test Data Fixtures

```typescript
// fixtures/plex-data.ts
export const plexFixtures = {
  libraries: [
    { key: '1', title: 'TV Shows', type: 'show', agent: 'tv.plex.agents.series', seriesCount: 15 },
    { key: '2', title: 'Anime', type: 'show', agent: 'tv.plex.agents.anime', seriesCount: 8 },
  ],
  series: [
    { ratingKey: '100', title: 'Breaking Bad', libraryKey: '1', thumb: '/library/metadata/100/thumb' },
    { ratingKey: '101', title: 'The Office', libraryKey: '1', thumb: '/library/metadata/101/thumb' },
    // ... 21 mais
  ],
  episodes: [
    { ratingKey: '1000', parentRatingKey: '100', title: 'Pilot', parentIndex: 1, index: 1, thumb: '/library/metadata/1000/thumb' },
    // ... mais episódios
  ],
}

// fixtures/markers-data.ts
export const markersFixtures = [
  { ratingKey: '1000', kind: 'intro', startMs: 0, endMs: 90000, origin: 'detected' },
  { ratingKey: '1000', kind: 'credits', startMs: 2700000, endMs: 2760000, origin: 'detected' },
  // ... mais
]
```

## Updated playwright.config.ts

```typescript
export default defineConfig({
  testDir: './tests',
  fullyParallel: true,
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 2 : 0,
  workers: process.env.CI ? 2 : 4,
  reporter: [['html', { outputFolder: 'playwright-report' }]],
  globalSetup: require.resolve('./global-setup'),
  use: {
    baseURL: process.env.PLAYWRIGHT_BASE_URL || 'http://plex-autoplay.dns.podman:80',
    trace: 'on-first-retry',
    screenshot: 'only-on-failure',
    video: 'retain-on-failure',
    storageState: 'storageState.json',
  },
  projects: [
    { name: 'setup', testMatch: /global-setup\.ts/ },
    { name: 'auth', testMatch: /auth\.spec\.ts/, use: { storageState: undefined } },
    { name: 'dashboard', testMatch: /dashboard\.spec\.ts/ },
    { name: 'libraries', testMatch: /libraries\.spec\.ts/ },
    { name: 'series', testMatch: /series\.spec\.ts/ },
    { name: 'markers', testMatch: /markers\.spec\.ts/ },
    { name: 'settings', testMatch: /settings\.spec\.ts/ },
  ],
  webServer: {
    command: 'echo "App should already be running"',
    url: 'http://plex-autoplay.dns.podman:80',
    reuseExistingServer: !process.env.CI,
    timeout: 120000,
  },
})
```

## Docker Integration

O `run-e2e-tests.sh` já suporta tudo. Apenas garantir que:
1. MSW handlers sejam registrados no `global-setup.ts` via `page.addInitScript()`
2. `npm ci` instale `msw` no `package.json` do e2e

```json
// tests/e2e/package.json - adicionar
"devDependencies": {
  "msw": "^2.3.0"
}
```

## Test Execution Flow

```
docker-compose.test.yml up
    │
    ▼
run-e2e-tests.sh
    │
    ├─► Aguarda app responder (porta 80)
    │
    ├─► cd tests/e2e && npm ci (instala msw + playwright)
    │
    ├─► npx playwright test --global-setup
    │       │
    │       ├─► global-setup.ts: login → storageState.json
    │       └─► Registra MSW handlers via page.addInitScript()
    │
    ├─► Roda projetos em paralelo (auth, dashboard, libraries, ...)
    │
    └─► Captura artefatos em ./test-artifacts/
```

## Error Handling & Flakiness Prevention

| Problema | Solução |
|----------|---------|
| Race condition API/UI | `waitForResponse` + `waitForSelector` em page objects |
| Timing de animações | `waitForTimeout(100)` após clicks que abrem modals/drawers |
| Estado sujo entre testes | `test.afterEach` limpa localStorage/sessionStorage exceto auth |
| Mock não intercepta | Verificar `page.addInitScript` carrega MSW antes de navegar |
| Flaky network | `retries: 2` no CI, `trace: on-first-retry` para debug |

## Data-testid Attributes

Requer adicionar `data-testid` nos componentes Vue para seletores estáveis:

```vue
<!-- SeriesView.vue -->
<div data-testid="series-grid" class="grid">
  <SeriesCard v-for="s" :key="s.ratingKey" :series="s" data-testid="series-card" />
</div>
<input data-testid="series-search" placeholder="Buscar séries..." />
<div data-testid="episodes-drawer" v-if="selectedSeries">...</div>
```

## CI/CD Integration

No GitHub Actions / pipeline:
```yaml
- name: Run E2E Tests
  run: ./scripts/run-e2e-tests.sh
  env:
    PLAYWRIGHT_BASE_URL: http://plex-autoplay-test:80
    CI: true
```