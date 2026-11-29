# Proposal

## Why

O projeto plex-autoplay já possui uma API .NET completa (`src/PlexAutoplay.Api/`) e uma SPA Vue 3 (`src/frontend/`) com todas as views implementadas (Login, Setup, Dashboard, Libraries, Series, Markers, Settings). No entanto, **não existem testes e2e cobrindo as funcionalidades reais da UI** — apenas um teste smoke de logs (`tests/e2e/tests/logs.spec.ts`).

Para garantir que a aplicação funcione ponta a ponta e evitar regressões visuais/funcionais, precisamos de uma suíte completa de testes e2e usando Playwright que:
1. Navegue na SPA real (UI real, não apenas API)
2. Mocke o servidor Plex (respostas de `/identity`, `/libraries`, `/series`, `/episodes`)
3. Mocke a varredura de diretórios/filesystem (para testes de markers sem Plex real)
4. Cubra todos os fluxos: auth, navegação, CRUD, configurações, sincronização

## What Changes

- **Nova estrutura de mocks**: servidor Plex falso (MSW ou similar) + mock de filesystem
- **Testes e2e por view/fluxo**: auth (setup/login/change-password), dashboard, libraries, series, markers, settings
- **Helpers de teste**: fixtures, page objects, seed de dados, autenticação programática
- **CI integration**: rodar no docker-compose.test.yml existente

## Capabilities

### New Capabilities
- `e2e-mock-plex`: Mock server simulando Plex API (`/identity`, `/libraries`, `/sections/{id}/all`, `/library/metadata/{id}`)
- `e2e-mock-filesystem`: Mock do endpoint `/api/filesystem/directories` para navegação de pastas
- `e2e-auth-flow`: Testes completos de setup → login → change-password → logout
- `e2e-dashboard`: Testes do painel (stats, sessões ativas, último processamento)
- `e2e-libraries`: Testes de listagem, scan manual, sync status
- `e2e-series`: Testes de catálogo paginado, busca, episódios, progresso, autoplay
- `e2e-markers`: Testes CRUD (create/read/update/delete), sync markers, reprocess
- `e2e-settings`: Testes de abas General, Plex, Theme, Advanced

### Modified Capabilities
- (nenhuma — testes novos, não alteram specs existentes)

## Impact

- **Novos arquivos**: `tests/e2e/mocks/`, `tests/e2e/fixtures/`, `tests/e2e/page-objects/`, `tests/e2e/tests/*.spec.ts`
- **Dependências**: `@playwright/test` (já existe), `msw` ou similar para mock server
- **Sistemas afetados**: apenas camada de teste; API e SPA inalteradas
- **Docs/CI**: atualizar `DEVELOPMENT_GUIDE.md` com comandos de teste e2e