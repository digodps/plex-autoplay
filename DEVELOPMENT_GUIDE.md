# Development Guide

## Prerequisites

- .NET 10 SDK
- Node.js 20+ with pnpm
- SQLite (included in .NET)

## Project Structure

```
src/
├── PlexAutoplay.Api/          # ASP.NET Core Web API (Presentation Layer)
├── PlexAutoplay.Application/  # Application Layer (Use Cases)
├── PlexAutoplay.Domain/       # Domain Layer (Entities, Interfaces)
├── PlexAutoplay.Infrastructure/ # Infrastructure Layer (Repositories, External Services)
└── frontend/                  # Vue 3 SPA (Vite + Tailwind + Pinia + Vue Router + i18n)
```

## Development Commands

### Backend (API)

```bash
# Run API (with hot reload via dotnet watch)
dotnet watch run --project src/PlexAutoplay.Api

# Build
dotnet build src/PlexAutoplay.Api

# Run tests
dotnet test
```

### Frontend (SPA)

```bash
# Install dependencies (first time)
cd src/frontend && pnpm install

# Dev server with HMR (proxies /api to http://localhost:8000)
cd src/frontend && pnpm run dev

# Type check
cd src/frontend && pnpm run build  # includes vue-tsc

# Production build
cd src/frontend && pnpm run build

# Preview production build
cd src/frontend && pnpm run preview
```

### Combined Development

**Option 1: Separate terminals (recommended)**
- Terminal 1: `dotnet watch run --project src/PlexAutoplay.Api` (API on :8000)
- Terminal 2: `cd src/frontend && pnpm run dev` (Vite on :5173, proxies /api to :8000)

**Option 2: Docker**
```bash
docker compose up --build
```

## Environment Variables

| Variable | Default | Description |
|----------|---------|-------------|
| `ASPNETCORE_ENVIRONMENT` | `Development` | Environment name |
| `ConnectionStrings__DefaultConnection` | `Data Source=plex-autoplay.db` | SQLite path |
| `JWT_SECRET` | (required in prod) | JWT signing secret |
| `CORS_ORIGINS` | `http://localhost:5173` | Allowed CORS origins (comma-separated) |
| `LOG_LEVEL` | `Information` | Serilog minimum level |

## Database

SQLite database is auto-initialized on first run:
- Schema creation: `DatabaseInitializer.InitializeAsync()`
- Seed default settings: `AppSettingsSeeder.SeedAsync()`

## SPA Build Integration

The API `.csproj` includes a `PublishRunWebpack` target that:
1. Runs `pnpm install` in `src/frontend/`
2. Runs `pnpm run build` (outputs to `dist/`)
3. Copies `dist/` to `wwwroot/` for production serving

In development, the SPA runs separately on Vite dev server (`:5173`) with API proxy.

## Testing

```bash
# Run all tests
dotnet test

# Frontend unit tests
cd src/frontend && pnpm test
```

## API Endpoints

- `GET /health` - Health check
- `POST /api/auth/login` - Login
- `POST /api/auth/setup` - Initial setup
- `PUT /api/auth/password` - Change password
- `GET /api/auth/me` - Current user
- `GET /api/auth/setup/status` - Setup status
- `GET /api/plex/libraries` - List libraries
- `POST /api/plex/libraries/{id}/scan` - Scan library
- `GET /api/plex/sync/status` - Sync status
- `GET /api/plex/sync/logs` - Sync logs
- `POST /api/plex/identity` - Test Plex connection
- `GET /api/markers` - List markers
- `POST /api/markers` - Create marker
- `PUT /api/markers/{ratingKey}/{kind}` - Update marker
- `DELETE /api/markers/{ratingKey}/{kind}` - Delete marker
- `GET /api/series` - List series
- `GET /api/series/{seriesKey}/episodes` - List episodes
- `GET /api/sessions` - Active sessions
- `GET /api/settings` - Get settings
- `PUT /api/settings` - Update settings
- `GET /api/theme` - Get theme preference
- `PUT /api/theme` - Update theme preference
- `GET /api/logs/stream` - Log stream
- `GET /api/images/{path}` - Image proxy
- `GET /api/filesystem/directories` - Browse directories

## Theming

Theme tokens are based on oMLX admin UI:
- Light/dark/auto mode with CSS custom properties
- Inter Variable font
- Lucide icons
- Rounded cards (12px), pill buttons (8px)
- Persisted to localStorage + API

## Localization

Supported languages: pt-BR, en, es
- Managed by `useLocaleStore` + `vue-i18n`
- Persisted to localStorage
- Translation files in `src/i18n/locales/`