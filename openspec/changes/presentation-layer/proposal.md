# Proposal

## Why

A camada de apresentação do plex-autoplay foi perdida: o commit `a4e433f` removeu
o projeto Web (`Program.cs`, endpoints, middleware, csproj) e o commit `8c60dfc`
removeu o frontend Vue (`vue/plex-frontend/`). O Application layer (use cases, DTOs),
o Domain (entidades, portas) e a Infrastructure (repos SQLite, JWT, ffprobe, proxy Plex)
permanecem intactos — só falta a superfície que entrega isso ao usuário: uma **API .NET**
e uma **SPA Vue 3** separadas.

A referência visual é a página de administração do oMLX (barra de menu superior
flutuante + conteúdo em SPA, claro/escuro, Inter, cards arredondados), adaptada ao
domínio do plex-autoplay (Bibliotecas, Séries, Marcadores, Configurações).

## What Changes

- **Nova API .NET** (`src/PlexAutoplay.Api/`): `Program.cs`, `PlexAutoplay.Api.csproj`,
  middleware de JWT, endpoints minimal-API mapeando os use cases existentes
  (auth/setup/change-password, plex libraries/scan/sync, markers CRUD, series,
  sessions, images proxy, settings, theme, logs/SSE), inicialização do banco e seeder de configuração.
- **Nova SPA Vue 3** (`src/frontend/`): shell com navbar flutuante estilo
  oMLX (Painel | Bibliotecas | Séries | Marcadores | Configurações), tema claro/escuro/automático
  via dropdown, rotas SPA, auth gate (setup → login → dashboard), i18n pt-BR/en/es,
  e as views: Painel (dashboard + dropdowns Sessões/Logs), Bibliotecas, Séries
  (catálogo paginado + busca), Marcadores (CRUD), Configurações.
- **Stack**: Vue 3 + Vite + Pinia + Vue Router + Tailwind + vue-i18n (mesma stack do
  frontend anterior). SPA servida independentemente (dev server Vite em dev, arquivos estáticos em prod).
- **Auth**: JWT via `Authorization` header (sem CSRF token).
- **Sem breaking changes**: nenhum endpoint ou spec existente é alterado; a API e a SPA
  nascem novas (a pasta `src/PlexAutoplay.Api/` existe mas está vazia; `src/frontend/` tem apenas diretórios vazios).
- **BREAKING**: nenhum.

## Capabilities

### New Capabilities
- `api-host`: API .NET que expõe REST endpoints mapeando use cases (Program.cs, DI, middleware JWT, endpoints, inicialização do banco).
- `spa-shell`: Shell da SPA — navbar flutuante estilo oMLX, tema claro/escuro/automático, rotas, i18n, gate de autenticação (setup → login → dashboard).
- `spa-views`: Views principais — Painel (dashboard + dropdowns Sessões/Logs), Bibliotecas, Séries (catálogo paginado + busca), Marcadores (CRUD), Configurações.
- `user-auth`: Fluxo de autenticação — login, setup wizard (primeiro acesso), change-password (SPA views + endpoints da API).

### Modified Capabilities
- (nenhuma — nenhum spec existente é alterado)

## Impact

- **Novos arquivos**: `src/PlexAutoplay.Api/Program.cs`, `PlexAutoplay.Api.csproj`, `Middleware/`, `Endpoints/`, `Configuration/`, `src/frontend/` (SPA Vue completa).
- **Dependências novas (API)**: ASP.NET Core minimal API, Serilog, OpenTelemetry (já presentes na Infrastructure).
- **Dependências novas (SPA)**: Vue 3, Vite, Pinia, Vue Router, Tailwind, vue-i18n, Vitest (opcional). Ícones via lib `lucide-vue-next` (mesma família do oMLX) — importar só os ícones usados (tree-shaking, sem bundle de sprite).
- **Sistemas afetados**: API e SPA são projetos separados; SQLite (`/data/app.db`) e API Plex continuam como hoje. Em produção, a SPA pode ser servida por nginx/CDN ou incorporada no container da API via multi-stage build.
- **Docs/CI**: `README.md`/`DEVELOPMENT_GUIDE.md` precisam ser atualizados para o novo layout de pastas (API e SPA separados).