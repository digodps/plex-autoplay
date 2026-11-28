# Design Document: presentation-layer

## Architecture Overview

Two separate projects: a .NET minimal API (`src/PlexAutoplay.Api/`) and a Vue 3 SPA (`src/frontend/`). The API references Application, Domain, Infrastructure layers and exposes REST endpoints. The SPA consumes the API via HTTP, served independently (Vite dev server in dev, static files in prod).

```
src/
├── PlexAutoplay.Api/                 # NEW - API project
│   ├── PlexAutoplay.Api.csproj
│   ├── Program.cs                    # DI, middleware, endpoints
│   ├── Middleware/
│   │   ├── JwtAuthenticationMiddleware.cs
│   │   └── CorrelationIdMiddleware.cs
│   ├── Endpoints/
│   │   ├── AuthEndpoints.cs          # login, setup, change-password, me
│   │   ├── PlexEndpoints.cs          # libraries, scan, sync, logs SSE
│   │   ├── MarkerEndpoints.cs        # CRUD markers
│   │   ├── SeriesEndpoints.cs        # catalog, episodes
│   │   ├── SessionEndpoints.cs       # active sessions
│   │   ├── SettingsEndpoints.cs      # app settings CRUD
│   │   ├── ThemeEndpoints.cs         # theme preference
│   │   └── LogEndpoints.cs           # log streaming
│   └── Configuration/
│       └── JwtOptions.cs
├── frontend/                         # NEW - Vue 3 SPA (Vite)
│   ├── package.json
│   ├── vite.config.ts
│   ├── tailwind.config.js
│   ├── index.html
│   ├── src/
│   │   ├── main.ts
│   │   ├── App.vue
│   │   ├── router/
│   │   ├── stores/
│   │   ├── components/
│   │   ├── views/
│   │   ├── layouts/
│   │   ├── composables/
│   │   ├── services/
│   │   ├── i18n/
│   │   └── assets/
│   └── dist/                         # Vite output (built for prod)
└── (existing layers unchanged)
```

## Technology Stack

| Layer | Choice | Rationale |
|-------|--------|-----------|
| API Host | ASP.NET Core 9 minimal API | Native, performant, DI built-in |
| Auth | JWT Bearer + custom middleware | Stateless, matches existing Infrastructure JWT service |
| SPA Build | Vite 5 + Vue 3 | Fast HMR, tree-shaking, modern tooling |
| State | Pinia | Vue-native, TypeScript-first, devtools |
| Router | Vue Router 4 | SPA navigation, lazy-loaded views |
| i18n | vue-i18n 10 | Composition API, locale messages in JSON |
| CSS | Tailwind CSS 3 + CSS custom properties | Matches oMLX tokens exactly via `theme.css` |
| Icons | lucide-vue-next | Same icon family as oMLX, tree-shakeable |
| Font | @fontsource-variable/inter | Self-hosted Inter Variable, matches oMLX |
| Testing | Vitest + Vue Test Utils (optional) | Fast, Vite-native |

## Key Design Decisions

### 1. Separate API and SPA Projects
- API: `src/PlexAutoplay.Api/` — minimal API, JWT middleware, endpoints, DB init
- SPA: `src/frontend/` — Vite + Vue 3, consumes API via `VITE_API_BASE_URL`
- Dev: Vite proxy `/api` → `http://localhost:8000`; Prod: nginx/CDN serves SPA, API on separate port/container
- Docker: multi-stage build can combine or keep separate

### 2. JWT Authentication
- `JwtAuthenticationMiddleware` validates `Authorization: Bearer <token>`
- Extracts claims → sets `HttpContext.User`
- 401 on invalid/missing token for protected routes
- Public routes: `/api/auth/**`, `/api/setup/**`, `/health`

### 3. Theme System (oMLX parity)
- CSS custom properties in `src/frontend/src/assets/css/theme.css` (copied from oMLX)
- `data-theme="light|dark|auto"` on `<html>` element
- Theme persisted via `/api/theme` endpoint → SQLite
- `prefers-color-scheme` respected when `auto`

### 4. SPA Shell (oMLX visual parity)
- Fixed top navbar (floating pill style): logo left, centered pill nav (5 sections), theme dropdown + user menu right
- Mobile: hamburger → drawer with same 5 sections
- Active route highlighted via white pill, inactive = muted text
- Routes: `/` (Dashboard), `/libraries`, `/series`, `/markers`, `/settings`
- Auth gate: unauthenticated → `/login` (or `/setup` if unconfigured)

### 5. Internationalization
- Locales: `pt-BR`, `en`, `es`
- Messages in `src/frontend/src/i18n/locales/*.json`
- Navbar locale selector persists choice to localStorage + `/api/theme`

### 6. API Endpoint Mapping
Each use case in Application layer gets a minimal API endpoint group:
- `POST /api/auth/login` → `LoginUseCase`
- `POST /api/auth/setup` → `SetupUseCase`
- `POST /api/auth/change-password` → `ChangePasswordUseCase`
- `GET /api/auth/me` → current user
- `GET /api/plex/libraries` → `GetLibrariesUseCase`
- `POST /api/plex/libraries/{id}/scan` → `ScanLibraryUseCase`
- `GET /api/plex/sync/status` → `GetSyncStatusUseCase`
- `GET /api/plex/sync/logs` (SSE) → `GetSyncLogsUseCase`
- `GET/POST/PUT/DELETE /api/markers` → Marker CRUD use cases
- `GET /api/series` (paginated, search) → `GetSeriesUseCase`
- `GET /api/series/{id}/episodes` → `GetEpisodesUseCase`
- `GET /api/sessions` → `GetSessionsUseCase`
- `GET /api/images/proxy` → `ProxyImageUseCase`
- `GET/PUT /api/settings` → Settings use cases
- `GET/PUT /api/theme` → Theme preference
- `GET /api/logs/stream` (SSE) → Log streaming

### 7. Correlation ID Middleware
- Reads `X-Correlation-ID` header or generates `Guid.NewGuid()`
- Adds to `HttpContext.Items`, response header, Serilog enrichment

### 8. Database Initialization
- `Program.cs` runs `DbInitializer.InitializeAsync()` on startup
- Creates schema (SQLite), seeds default settings, generates JWT secret if missing

## File Structure (Vue SPA)

```
src/frontend/src/
├── main.ts                      # App bootstrap, router, pinia, i18n, theme init
├── App.vue                      # Root: <RouterView> inside DefaultLayout
├── router/
│   └── index.ts                 # Routes + auth guard + lazy-loaded views
├── stores/
│   ├── auth.ts                  # JWT, user, login/logout/setup actions
│   ├── theme.ts                 # light/dark/auto, persistence, sync with API
│   └── locale.ts                # current locale, persistence
├── components/
│   ├── Icon.vue                 # lucide-vue-next wrapper
│   ├── Navbar.vue               # Floating pill navbar (desktop + mobile)
│   ├── ThemeSelect.vue          # Dropdown: Auto/Light/Dark
│   ├── LocaleSelect.vue         # Dropdown: pt-BR/en/es
│   ├── UserMenu.vue             # Avatar, change-password, logout
│   ├── Card.vue                 # Rounded card (oMLX style)
│   ├── Table.vue                # Sortable, paginated table
│   └── Modal.vue                # Confirm dialogs, forms
├── layouts/
│   └── DefaultLayout.vue        # Navbar + <RouterView> with pt-14 offset
├── views/
│   ├── LoginView.vue
│   ├── SetupView.vue
│   ├── ChangePasswordView.vue
│   ├── DashboardView.vue        # Stats cards, recent sessions, quick actions
│   ├── LibrariesView.vue        # List, scan button, sync status
│   ├── SeriesView.vue           # Paginated catalog, search, episode detail
│   ├── MarkersView.vue          # CRUD table, create/edit modal
│   └── SettingsView.vue         # Tabs: General, Plex, Theme, Advanced
├── composables/
│   ├── useApi.ts                # Typed fetch wrapper with auth header
│   ├── useToast.ts              # Notification system
│   └── useConfirm.ts            # Modal confirmation
├── services/
│   └── api.ts                   # Endpoint constants, request/response types
├── i18n/
│   ├── index.ts                 # createI18n instance
│   └── locales/
│       ├── pt-BR.json
│       ├── en.json
│       └── es.json
└── assets/
    ├── css/
    │   ├── theme.css            # oMLX CSS custom properties
    │   └── main.css             # @tailwind base/components/utilities
    └── fonts/                   # (Inter via @fontsource-variable)
```

## Vite Configuration

```ts
// vite.config.ts
export default defineConfig({
  plugins: [vue()],
  resolve: { alias: { '@': '/src' } },
  build: {
    outDir: 'dist',
    emptyOutDir: true,
    manifest: true,
    rollupOptions: {
      output: { manualChunks: { vendor: ['vue', 'vue-router', 'pinia', 'vue-i18n'] } }
    }
  },
  server: { proxy: { '/api': 'http://localhost:8000' } }  // dev only
})
```

## Tailwind Configuration

```js
// tailwind.config.js
module.exports = {
  content: ['./index.html', './src/**/*.{vue,js,ts,jsx,tsx}'],
  darkMode: 'selector',  // driven by data-theme on <html>
  theme: {
    extend: {
      colors: {
        bg: { primary: 'var(--color-bg-primary)', secondary: 'var(--color-bg-secondary)', tertiary: 'var(--color-bg-tertiary)' },
        text: { primary: 'var(--color-text-primary)', secondary: 'var(--color-text-secondary)', muted: 'var(--color-text-muted)' },
        border: 'var(--color-border)',
        accent: 'var(--color-accent)',
        'accent-hover': 'var(--color-accent-hover)',
      },
      fontFamily: { sans: ['var(--font-sans)', 'system-ui', 'sans-serif'] },
      borderRadius: { card: 'var(--radius-card)', button: 'var(--radius-button)' },
      boxShadow: { card: 'var(--shadow-card)', dropdown: 'var(--shadow-dropdown)' },
    },
  },
}
```

## Security Considerations

- JWT secret generated at first startup, stored in SQLite (not in code)
- `HttpOnly; Secure; SameSite=Strict` cookies not used (SPA uses Bearer token in memory)
- CORS configured for SPA origin (dev: localhost:5173; prod: configured domain)
- Rate limiting on auth endpoints
- Input validation via FluentValidation in Application layer
- CSP headers via `NetEscapades.AspNetCore.SecurityHeaders` in API

## Deployment

- `Dockerfile` multi-stage: build stage (Node 20 + .NET SDK) → publish stage (ASP.NET runtime + optional SPA in wwwroot)
- `docker-compose.yml` runs API container; SPA can be separate nginx container or built into API image
- Environment variables: `ASPNETCORE_ENVIRONMENT`, `ConnectionStrings__Default`, `Plex__Url`, `Plex__Token`, `VITE_API_BASE_URL`

## Testing Strategy

- Backend: xUnit + WebApplicationFactory for integration tests (auth, endpoints)
- Frontend: Vitest + Vue Test Utils for component logic (stores, composables)
- E2E: Playwright (optional, separate CI job) for critical flows (login → dashboard → CRUD)