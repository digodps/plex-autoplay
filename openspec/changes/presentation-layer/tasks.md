# Tasks: presentation-layer

## 1. API Project Setup (src/PlexAutoplay.Api/)

- [x] 1.1 Create `src/PlexAutoplay.Api/PlexAutoplay.Api.csproj` with references to Application, Domain, Infrastructure, and NuGet packages (Microsoft.AspNetCore.Authentication.JwtBearer, Serilog.AspNetCore, OpenTelemetry.Exporter.Console, NetEscapades.AspNetCore.SecurityHeaders)
- [x] 1.2 Create `src/PlexAutoplay.Api/Program.cs` with DI configuration, middleware pipeline (SecurityHeaders → CorrelationId → CORS → Routing → JwtAuth → Endpoints), SQLite initialization, and settings seeding
- [x] 1.3 Create `src/PlexAutoplay.Api/Middleware/CorrelationIdMiddleware.cs` - reads/propagates `X-Correlation-ID`, enriches Serilog
- [x] 1.4 Create `src/PlexAutoplay.Api/Middleware/JwtAuthenticationMiddleware.cs` - validates Bearer token, sets `HttpContext.User`, returns 401 for protected routes
- [x] 1.5 Create `src/PlexAutoplay.Api/Configuration/JwtOptions.cs` - binds `Jwt:` section from configuration
- [x] 1.6 Create `src/PlexAutoplay.Api/Endpoints/AuthEndpoints.cs` - POST `/api/auth/login`, POST `/api/auth/setup`, POST `/api/auth/change-password`, GET `/api/auth/me`
- [x] 1.7 Create `src/PlexAutoplay.Api/Endpoints/PlexEndpoints.cs` - GET `/api/plex/libraries`, POST `/api/plex/libraries/{id}/scan`, GET `/api/plex/sync/status`, GET `/api/plex/sync/logs` (SSE)
- [x] 1.8 Create `src/PlexAutoplay.Api/Endpoints/MarkerEndpoints.cs` - GET/POST/PUT/DELETE `/api/markers` (CRUD)
- [x] 1.9 Create `src/PlexAutoplay.Api/Endpoints/SeriesEndpoints.cs` - GET `/api/series` (paginated, search), GET `/api/series/{id}/episodes`
- [x] 1.10 Create `src/PlexAutoplay.Api/Endpoints/SessionEndpoints.cs` - GET `/api/sessions`
- [x] 1.11 Create `src/PlexAutoplay.Api/Endpoints/SettingsEndpoints.cs` - GET/PUT `/api/settings`
- [x] 1.12 Create `src/PlexAutoplay.Api/Endpoints/ThemeEndpoints.cs` - GET/PUT `/api/theme`
- [x] 1.13 Create `src/PlexAutoplay.Api/Endpoints/LogEndpoints.cs` - GET `/api/logs/stream` (SSE)
- [x] 1.14 Create `src/PlexAutoplay.Api/Endpoints/ImageEndpoints.cs` - GET `/api/images/proxy`

## 2. Vue 3 SPA Project Setup (src/frontend/)

- [x] 2.1 Initialize Vite + Vue 3 + TypeScript project in `src/frontend/` with `pnpm create vite@latest . -- --template vue-ts`
- [x] 2.2 Install dependencies: `vue-router@4`, `pinia`, `vue-i18n@10`, `lucide-vue-next`, `@fontsource-variable/inter`, `tailwindcss@3`, `postcss`, `autoprefixer`, `vitest`, `@vue/test-utils`, `jsdom`
- [x] 2.3 Configure `vite.config.ts` with `@` alias, `outDir: 'dist'`, `manifest: true`, dev proxy to `http://localhost:8000`
- [x] 2.4 Configure `tailwind.config.js` with content paths, `darkMode: 'selector'`, CSS custom property color mapping from `theme.css`
- [x] 2.5 Copy oMLX `theme.css` to `src/assets/css/theme.css` (CSS custom properties for colors, fonts, radii, shadows)
- [x] 2.6 Create `src/assets/css/main.css` with `@tailwind base; @tailwind components; @tailwind utilities;` and import in `main.ts`
- [x] 2.7 Configure `postcss.config.js` with tailwindcss and autoprefixer
- [x] 2.8 Create `src/main.ts` - bootstrap Vue, Router, Pinia, i18n, theme initialization (read localStorage/API, set `data-theme` on `<html>`), Inter font import
- [x] 2.9 Create `src/App.vue` - root component with `<RouterView />` inside `DefaultLayout`
- [x] 2.10 Create `src/router/index.ts` - routes with lazy-loaded views, auth guard (redirect to `/login` or `/setup`), public routes: `/login`, `/setup`

## 3. SPA Shell & Core Components

- [x] 3.1 Create `src/stores/auth.ts` - JWT token (memory), user, login/logout/setup actions, `useApi` composable integration
- [x] 3.2 Create `src/stores/theme.ts` - `theme: 'light'|'dark'|'auto'`, persistence (localStorage + API sync), `applyTheme()` sets `data-theme` on `<html>`
- [x] 3.3 Create `src/stores/locale.ts` - `locale: 'pt-BR'|'en'|'es'`, persistence, i18n integration
- [x] 3.4 Create `src/components/Icon.vue` - wrapper for `lucide-vue-next` with tree-shaking (dynamic import)
- [x] 3.5 Create `src/components/Navbar.vue` - floating pill navbar: logo left, centered pill (5 sections), theme dropdown + locale dropdown + user menu right, mobile hamburger → drawer
- [x] 3.6 Create `src/components/ThemeSelect.vue` - dropdown: Automático/Claro/Escuro, calls theme store
- [x] 3.7 Create `src/components/LocaleSelect.vue` - dropdown: pt-BR/en/es, calls locale store
- [x] 3.8 Create `src/components/UserMenu.vue` - avatar, change-password link, logout button
- [x] 3.9 Create `src/components/Card.vue` - rounded card with oMLX shadow/border tokens
- [x] 3.10 Create `src/components/Table.vue` - sortable, paginated, slot-based columns
- [x] 3.11 Create `src/components/Modal.vue` - accessible dialog for confirm/forms
- [x] 3.12 Create `src/layouts/DefaultLayout.vue` - Navbar + `<RouterView />` with `pt-14` offset
- [x] 3.13 Create `src/composables/useApi.ts` - typed fetch wrapper, auto-attaches Bearer token, handles 401 → logout
- [x] 3.14 Create `src/composables/useToast.ts` - notification system (success/error/info)
- [x] 3.15 Create `src/composables/useConfirm.ts` - modal confirmation helper
- [x] 3.16 Create `src/services/api.ts` - endpoint constants, request/response TypeScript interfaces
- [x] 3.17 Create `src/i18n/index.ts` - `createI18n` instance, load locale messages
- [x] 3.18 Create `src/i18n/locales/pt-BR.json`, `en.json`, `es.json` - all user-facing strings

## 4. SPA Views (Pages)

- [x] 4.1 Create `src/views/LoginView.vue` - email/password form, validation, calls `/api/auth/login`, redirects to `/`
- [x] 4.2 Create `src/views/SetupView.vue` - first-admin wizard (email, password, Plex URL/token), calls `/api/auth/setup`
- [x] 4.3 Create `src/views/ChangePasswordView.vue` - current/new password, calls `/api/auth/change-password`
- [x] 4.4 Create `src/views/DashboardView.vue` - stats cards (libraries, series, markers, active sessions), recent sessions table, quick action buttons
- [x] 4.5 Create `src/views/LibrariesView.vue` - library list with scan button, sync status badge, last scan timestamp, manual sync trigger
- [x] 4.6 Create `src/views/SeriesView.vue` - paginated catalog, search/filter, click → episode detail drawer/modal
- [x] 4.7 Create `src/views/MarkersView.vue` - CRUD table (type, episode, timestamp, label), create/edit modal, delete confirmation
- [x] 4.8 Create `src/views/SettingsView.vue` - tabs: General (app name, language), Plex (URL, token, library sync), Theme (auto/light/dark), Advanced (logs, debug)

## 5. Integration & Build

- [x] 5.1 Add `Vite` build step to `PlexAutoplay.Api.csproj` (Target `BeforeBuild` runs `pnpm --dir ../../frontend install && pnpm --dir ../../frontend run build` and copies `dist/` to `wwwroot/`)
- [x] 5.2 Verify `wwwroot/` is served by `Program.cs` static files + fallback (for production single-container deployment)
- [x] 5.3 Test auth flow: setup → login → dashboard → protected API calls
- [x] 5.4 Test theme persistence: change theme → reload → theme restored
- [x] 5.5 Test locale persistence: change language → reload → language restored
- [x] 5.6 Test mobile navbar: hamburger opens drawer, navigation works
- [x] 5.7 Test deep links: refresh `/series/123` → SPA loads correct view
- [x] 5.8 Update `README.md` and `DEVELOPMENT_GUIDE.md` with new folder structure, dev commands (`pnpm --dir src/frontend dev`), build process

## 6. Docker & CI

- [x] 6.1 Update `Dockerfile` to multi-stage: build stage (Node 20 + .NET SDK) → publish stage (ASP.NET runtime) with `wwwroot/` copied from SPA build
- [x] 6.2 Verify `docker-compose.yml` builds and runs single container serving API + SPA (or separate containers for API and SPA)
- [x] 6.3 Add healthcheck endpoint `/health` in `Program.cs`