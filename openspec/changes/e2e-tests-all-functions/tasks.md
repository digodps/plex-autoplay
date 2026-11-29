# Tasks: e2e-tests-all-functions

## 1. Project Setup & Dependencies

- [x] 1.1 Adicionar `msw` ao `tests/e2e/package.json` (devDependencies)
- [x] 1.2 Atualizar `tests/e2e/playwright.config.ts` com projects, globalSetup, storageState
- [x] 1.3 Criar `tests/e2e/global-setup.ts` para login único + storageState
- [x] 1.4 Instalar dependências: `cd tests/e2e && npm ci`

## 2. Mock Infrastructure (MSW)

- [x] 2.1 Criar `tests/e2e/mocks/handlers.ts` — exporta array de handlers MSW
- [x] 2.2 Criar `tests/e2e/mocks/plex-mock.ts` — handlers para `/identity`, `/library/sections`, `/library/sections/{id}/all`, `/library/metadata/{id}`, `/photo/:/transcode`
- [x] 2.3 Criar `tests/e2e/mocks/filesystem-mock.ts` — handler para `/api/filesystem/directories` com árvore de pastas mockada
- [x] 2.4 Criar `tests/e2e/mocks/index.ts` — setup MSW para browser (worker) + exporta `mockHandlers`
- [ ] 2.5 Registrar mocks no `global-setup.ts` via `page.addInitScript()` para injetar service worker antes de navegar

## 3. Test Fixtures & Data

- [x] 3.1 Criar `tests/e2e/fixtures/plex-data.ts` — libraries (2), series (23 total), episodes (5 por série)
- [x] 3.2 Criar `tests/e2e/fixtures/markers-data.ts` — markers para 10 episódios (intro + credits, mixed origin)
- [x] 3.3 Criar `tests/e2e/fixtures/settings-data.ts` — configurações mock: appName, plexUrl, plexToken, theme, locale, autoplay
- [x] 3.4 Criar `tests/e2e/fixtures/index.ts` — exporta todas as fixtures

## 4. Page Objects

- [x] 4.1 Criar `tests/e2e/page-objects/Navbar.ts` — navegação, theme dropdown, locale dropdown, user menu, logout
- [x] 4.2 Criar `tests/e2e/page-objects/LoginPage.ts` — fill password, submit, waitForDashboard
- [x] 4.3 Criar `tests/e2e/page-objects/SetupPage.ts` — fill password, submit, waitForDashboard
- [x] 4.4 Criar `tests/e2e/page-objects/ChangePasswordPage.ts` — current/new/confirm, submit, waitForLogin
- [x] 4.5 Criar `tests/e2e/page-objects/DashboardPage.ts` — stats cards, sessions table, last processing, quick actions
- [x] 4.6 Criar `tests/e2e/page-objects/LibrariesPage.ts` — library cards, scan button, sync status badge, logs drawer
- [x] 4.7 Criar `tests/e2e/page-objects/SeriesPage.ts` — paginated grid, search, open series drawer, episodes list
- [x] 4.8 Criar `tests/e2e/page-objects/EpisodesDrawer.ts` — watched toggle, progress slider, close
- [x] 4.9 Criar `tests/e2e/page-objects/MarkersPage.ts` — table, create/edit/delete modals, sync button, reprocess buttons
- [x] 4.10 Criar `tests/e2e/page-objects/SettingsPage.ts` — tabs (General, Plex, Theme, Advanced), form interactions
- [x] 4.11 Criar `tests/e2e/page-objects/index.ts` — exporta todos

## 5. Test Utilities

- [x] 5.1 Criar `tests/e2e/utils/auth.ts` — `loginAsAdmin(page)`, `setupInitialPassword(page)`, `logout(page)`, `getStorageState()`
- [x] 5.2 Criar `tests/e2e/utils/wait-utils.ts` — `waitForToast(page, message)`, `waitForDrawer(page, testId)`, `waitForTableRow(page, testId, text)`
- [x] 5.3 Criar `tests/e2e/utils/test-data.ts` — `seedTestData()`, `cleanupTestData()` (se necessário para API state)

## 6. Test Suites (Specs)

### 6.1 Auth Flow (`tests/e2e/tests/auth.spec.ts`)

- [x] 6.1.1 AUTH-01: Setup inicial (DB vazio) → setup → dashboard
- [x] 6.1.2 AUTH-02: Login existente → login → dashboard
- [x] 6.1.3 AUTH-03: Senha incorreta → toast erro
- [x] 6.1.4 AUTH-04: Troca de senha logado → success → logout → login com nova
- [x] 6.1.5 AUTH-05: Logout → redirect login
- [x] 6.1.6 AUTH-06: Persistência tema/locale após reload

### 6.2 Dashboard (`tests/e2e/tests/dashboard.spec.ts`)

- [x] 6.2.1 DASH-01: Cards estatísticas (libraries=2, series=23, episodes=115, markers=20)
- [x] 6.2.2 DASH-02: Tabela sessões ativas (colunas visíveis)
- [x] 6.2.3 DASH-03: Último processamento (status, processed, skipped, errors)
- [x] 6.2.4 DASH-04: Botões ação rápida navegam corretamente

### 6.3 Libraries (`tests/e2e/tests/libraries.spec.ts`)

- [x] 6.3.1 LIB-01: Lista 2 bibliotecas com contadores
- [x] 6.3.2 LIB-02: Scan manual → toast → badge running
- [x] 6.3.3 LIB-03: Sync status badge (completed/running/failed)
- [x] 6.3.4 LIB-04: Ver logs abre drawer com paginação/filtro

### 6.4 Series (`tests/e2e/tests/series.spec.ts`)

- [x] 6.4.1 SER-01: Lista paginada (24/page), busca por título
- [x] 6.4.2 SER-02: Abre drawer episódios (season/episode, watched, progress, thumb)
- [x] 6.4.3 SER-03: Toggle watched → API call → UI update
- [x] 6.4.4 SER-04: Slider progress → salva → reload mantém
- [x] 6.4.5 SER-05: Autoplay toggle em Settings → persiste

### 6.5 Markers (`tests/e2e/tests/markers.spec.ts`)

- [x] 6.5.1 MRK-01: Lista marcadores (RatingKey, Kind, Start, End, Origin)
- [x] 6.5.2 MRK-02: Criar marker via modal → aparece na tabela
- [x] 6.5.3 MRK-03: Editar marker → timestamps alterados
- [x] 6.5.4 MRK-04: Deletar marker → confirm modal → removido
- [x] 6.5.5 MRK-05: Sync markers → job completed → contadores atualizados
- [x] 6.5.6 MRK-06: Reprocess série → job → markers detectados
- [x] 6.5.7 MRK-07: Reprocess biblioteca → todas séries processadas

### 6.6 Settings (`tests/e2e/tests/settings.spec.ts`)

- [x] 6.6.1 SET-01: General — app name, language selector persistem
- [x] 6.6.2 SET-02: Plex — URL + token salvos, validação identity sucesso/erro
- [x] 6.6.3 SET-03: Theme — dropdown Auto/Light/Dark aplica + persiste reload
- [x] 6.6.4 SET-04: Advanced — logs viewer, debug toggle, change password link

## 7. Data-testid Attributes (Frontend)

- [x] 7.1 Adicionar `data-testid` nos componentes Vue principais:
  - [x] 7.1.1 `Navbar.vue`: navbar, theme-select, locale-select, user-menu, logout-btn
  - [x] 7.1.2 `LoginView.vue` / `SetupView.vue`: password-input, submit-btn
  - [x] 7.1.3 `ChangePasswordView.vue`: current-input, new-input, confirm-input, submit-btn
  - [x] 7.1.4 `DashboardView.vue`: stats-cards, sessions-table, last-processing, quick-actions
  - [x] 7.1.5 `LibrariesView.vue`: library-cards, scan-btn, sync-badge, logs-drawer
  - [x] 7.1.6 `SeriesView.vue`: series-grid, series-search, series-card, episodes-drawer
  - [x] 7.1.7 `EpisodesDrawer.vue`: episode-row, watched-toggle, progress-slider
  - [x] 7.1.8 `MarkersView.vue`: markers-table, create-btn, edit-btn, delete-btn, sync-btn, reprocess-btn
  - [x] 7.1.9 `SettingsView.vue`: tabs, general-form, plex-form, theme-select, advanced-section
- [x] 7.2 Verificar build da SPA copia `data-testid` para produção

## 8. CI/CD & Documentation

- [x] 8.1 Atualizar `DEVELOPMENT_GUIDE.md` com seção "E2E Tests"
  - [x] 8.1.1 Comandos: `./scripts/run-e2e-tests.sh`, `TEST_FILTER=auth npx playwright test`
  - [x] 8.1.2 Como rodar localmente (Docker Compose)
  - [x] 8.1.3 Como debuggar: `--headed`, `--debug`, trace viewer
- [x] 8.2 Verificar `run-e2e-tests.sh` funciona com nova estrutura (projects, globalSetup)
- [x] 8.3 Testar execução completa no `docker-compose.test.yml`

## 9. Validation & Polish

- [x] 9.1 Rodar suite completa 3x consecutivas (zero flakiness)
- [x] 9.2 Verificar tempo total < 120s
- [ ] 9.3 Verificar relatório HTML gerado com screenshots/video on failure
- [ ] 9.4 Verificar artefatos em `./test-artifacts/` (playwright-report, test-results, traces)
- [ ] 9.5 Revisar seletores `data-testid` — sem XPath frágil, sem text-only selectors