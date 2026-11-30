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

## Security Hardening (v2.0)

The application implements comprehensive security hardening addressing 37 OWASP Top 10 / NIST findings (4 Critical, 6 High) through 13 capabilities:

### Authentication & Token Management
- **Short-lived JWT access tokens** (15 minutes) with automatic rotation
- **Refresh token rotation** on every use with **theft detection** (reused token → revokes entire token family)
- **Secure cookies**: HttpOnly, Secure, SameSite=Strict, 15-min max-age
- **Token storage**: HttpOnly cookies only (no localStorage/sessionStorage)
- **Explicit logout** with server-side refresh token revocation
- **Single concurrent session** for admin (new login invalidates previous)

### Password Security
- **Complexity enforcement**: 8-128 chars, uppercase, lowercase, digit, special character
- **Breached password detection** via HaveIBeenPwned API (k-anonymity model)
- **Account lockout**: 5 failed attempts → 15-minute lockout (per IP + user)
- **Password history**: Prevents reuse of last 5 passwords
- **PBKDF2-SHA256** hashing with 210,000 iterations + random salt

### Rate Limiting
- Sliding window algorithm with per-endpoint policies:
  - Login: 5 req/min
  - Setup: 3 req/hr
  - Password change: 10 req/hr
  - Default: 100 req/min
- Standard headers: `X-RateLimit-Limit`, `X-RateLimit-Remaining`, `X-RateLimit-Reset`, `Retry-After`

### SSRF Protection
- **Plex URL allowlist** (`PLEX_ALLOWED_HOSTS` env var, defaults deny-all)
- **Private IP blocking**: RFC1918, loopback, link-local, multicast
- **DNS re-resolution** on each request (rebinding protection)
- **HTTPS enforcement** in production
- **Request limits**: 10s timeout, 1MB max response size

### Security Headers
- **Content-Security-Policy** with per-request nonce (32 bytes) + `strict-dynamic`
- **HSTS** (1 year, includeSubDomains, preload) in production
- **Permissions-Policy**: camera=(), microphone=(), geolocation=(), payment=(), etc.
- **Referrer-Policy**: strict-origin-when-cross-origin
- **Deprecated headers removed**: X-XSS-Protection, X-Frame-Options (replaced by CSP)

### Audit Logging
Structured JSON security events with correlation IDs for:
- `auth.login.failed` / `auth.login.success`
- `auth.password.changed`
- `auth.token.validation_failed`
- `security.ssrf.blocked`
- `security.rate_limit.exceeded`
- `config.settings.changed` (sensitive fields masked)

### Filesystem Protection
- Path normalization + symlink resolution before validation
- Media root prefix enforcement (escape attempts → 403)
- Symlink outside media root → blocked

### Container Hardening
- **Non-root user**: UID 1001 (appuser)
- **Read-only rootfs** (writable: /data, /tmp only)
- **Capabilities**: ALL dropped (`cap_drop: ALL`)
- **no-new-privileges**: true
- **Health check** runs as non-root user

### Environment Variables (Security)

| Variable | Default | Description |
|----------|---------|-------------|
| `JWT_SECRET` | *(required)* | 256-bit signing secret (fails fast if missing/weak) |
| `PLEX_ALLOWED_HOSTS` | *(empty=deny-all)* | Comma-separated allowlist (e.g., `*.plex.direct,192.168.1.100`) |
| `CSP_REPORT_ONLY` | `false` | Use CSP Report-Only mode (dev) |
| `RATE_LIMIT_LOGIN` | `5/min` | Login rate limit |
| `RATE_LIMIT_SETUP` | `3/hr` | Setup rate limit |

### Running Security Tests

```bash
# Backend security unit tests
dotnet test tests/PlexAutoplay.Tests

# Frontend unit tests
cd src/PlexAutoplay.Web && pnpm test

# Container security validation
docker exec <container> touch /test_readonly  # Should fail (read-only)
docker exec <container> id                     # Should show uid=1001
docker inspect <container> --format '{{.HostConfig.SecurityOpt}}'  # no-new-privileges:true
docker inspect <container> --format '{{.HostConfig.CapDrop}}'      # [ALL]
```

### Security Headers Verification

```bash
# Quick check
curl -I http://localhost:8080/health

# Expected headers:
# Content-Security-Policy: default-src 'self'; script-src 'nonce-...' 'strict-dynamic'...
# X-Frame-Options: DENY
# X-Content-Type-Options: nosniff
# Referrer-Policy: strict-origin-when-cross-origin
# Permissions-Policy: camera=(), microphone=(), geolocation=()...
# X-RateLimit-Limit: 100
# X-Correlation-ID: <uuid>
```