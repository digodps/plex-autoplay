# AGENTS.md — Plex Autoplay

## Structure

- **Backend**: Clean Architecture (.NET 10) — `src/PlexAutoplay.{Api,Application,Domain,Infrastructure}`
- **Frontend**: `src/PlexAutoplay.Web/` — Vue 3 + Vite + Tailwind + Pinia (i18n pt-BR/en/es)
- **E2E**: `tests/e2e/` — Playwright with Plex mock
- **Docker**: `infra/docker-compose.yml` (production) · `infra/docker-compose.test.yml` (E2E)
- **Single container**: Kestrel + Vue SPA + SQLite + ffmpeg

## Commands

| Task | Command |
|---|---|
| Start (dev) | `./scripts/start.sh` |
| Start (detached) | `./scripts/start.sh --detach` |
| Start (rebuild) | `./scripts/start.sh --build` |
| Stop | `./scripts/stop.sh` |
| Logs | `./scripts/logs.sh --no-follow --tail 20` |
| Build + deploy | `./scripts/build.sh` |
| Publish image (GHCR) | `./scripts/publish-image.sh` |
| .NET build | `dotnet build` |
| .NET test | `dotnet test` |
| .NET API dev | `dotnet watch run --project src/PlexAutoplay.Api` |
| Frontend dev | `cd src/PlexAutoplay.Web && pnpm install && pnpm run dev` |
| Frontend build + typecheck | `cd src/PlexAutoplay.Web && pnpm run build` |
| Frontend unit test | `cd src/PlexAutoplay.Web && pnpm test` (vitest) |
| E2E tests | `cd tests/e2e && npx playwright test` |
| E2E headed | `cd tests/e2e && npx playwright test --headed` |
| Pre-commit | `pre-commit run --all-files` |

## Gotchas

- **`.env` is bootstrap-only**: `PLEX_URL`, `PLEX_TOKEN`, `MEDIA_ROOTS` seed into SQLite on first start; afterward, SQLite is the source of truth.
- **`DEVELOPMENT_GUIDE.md` references `src/frontend/` — this path no longer exists**. The Vue project lives at `src/PlexAutoplay.Web/`.
- **E2E tests run sequentially** (`fullyParallel: false`, `workers: 1`). They require the app running on `localhost:8080` and a Plex mock service.
- **E2E admin password via `TEST_ADMIN_PASSWORD`** — `tests/e2e/utils/testPassword.ts` reads the env var (fallback `@Admin123`, single source for all specs). The app must start with `PASSWORD_RESET=true` (or the env var set) for the setup to succeed.
- **Media paths are container-internal** (e.g. `/media/series`). The `docker-compose.yml` bind-mounts `${MEDIA_HOST_PATH:-/Volumes/Dados/Medias}:/media:ro`.
- **Always use `./scripts/start.sh`** for starting the Docker stack — do not run `docker compose` directly.
- **Always use `./scripts/publish-image.sh`** for publishing images to GHCR — do not run `docker build` / `docker push` manually.
- **No `opencode.json`** — only OpenSpec config at `opencode/openspec/config.yaml` (schema: `spec-driven`).

## Conventions

- **Commit format** enforced by `.githooks/commit-msg`: `type(🎯scope): title` + blank line + body. Types: `feat`, `fix`, `docs`, `chore`, `style`, `refactor`, `test`, `perf`, `ci`, `build`, `revert`.
- **CSharp**: `dotnet-format` (pre-commit `--verify-no-changes`)
- **JS/Vue**: ESLint + Prettier (pre-commit: eslint `--fix`, prettier `--write`). Prettier: `printWidth: 100`, `semi: true`, `trailingComma: all`.
- **YAML/Actions**: actionlint pre-commit
- **ESLint boundary rules** (`eslint-plugin-boundaries`) enforce Vue layer separation: views → composables/stores; components → lib only; composables → stores; stores → api; lib → pure. No cross-boundary imports allowed.
