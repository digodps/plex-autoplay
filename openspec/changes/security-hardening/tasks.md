# Tasks

## 1. Project Setup & Shared Infrastructure

- [ ] 1.1 Create Application layer interfaces for new capabilities and verify compilation
  - Create `IRefreshTokenService`, `IRefreshTokenRepository`, `IRateLimitPolicyProvider`, `IPlexUrlValidator`, `ISecurityEventLogger`, `IFileSystemAuthorizationService`, `IFailedLoginTracker`, `IHaveIBeenPwnedClient` in `src/PlexAutoplay.Application/`
  - Verify: `dotnet build` succeeds

- [ ] 1.2 Add Infrastructure layer implementations and register in DI
  - Create `RefreshTokenService`, `SqliteRefreshTokenRepository`, `RateLimitPolicyProvider`, `PlexUrlValidator`, `SerilogSecurityEventLogger`, `FileSystemAuthorizationService`, `InMemoryFailedLoginTracker`, `HaveIBeenPwnedClient` in `src/PlexAutoplay.Infrastructure/`
  - Register in `ServiceCollectionExtensions.AddApplicationServices()`
  - Verify: `dotnet build` succeeds, all services resolvable

- [ ] 1.3 Add database migration for refresh tokens table
  - Add migration to `DatabaseInitializer.Migrations` for `RefreshToken` table with columns: `TokenHash` (PK), `UserId`, `ExpiresAt`, `CreatedAt`, `RevokedAt`, `ReplacedByTokenHash`, `FamilyId`
  - Add indexes on `UserId`, `ExpiresAt`, `FamilyId`
  - Verify: `dotnet run` initializes schema without error, table queryable

- [ ] 1.4 Add configuration classes and bind to appsettings/env
  - Create `RefreshTokenOptions`, `RateLimitOptions`, `PlexUrlValidatorOptions`, `CspOptions`, `PasswordPolicyOptions` in `src/PlexAutoplay.Api/Configuration/`
  - Bind in `Program.cs` via `builder.Configuration.GetSection()`
  - Verify: configuration loads correctly in debug, defaults applied

## 2. JWT Token Management (auth/jwt-token-management)

- [ ] 2.1 Implement RefreshToken entity and repository
  - `RefreshToken` record in `Domain/Entities/`
  - `IRefreshTokenRepository` with `CreateAsync`, `GetByHashAsync`, `RevokeAsync`, `RevokeFamilyAsync`, `CleanupExpiredAsync`
  - `SqliteRefreshTokenRepository` using Dapper with parameterized queries
  - Verify: unit tests for CRUD operations pass

- [ ] 2.2 Implement RefreshTokenService with rotation and theft detection
  - `GenerateRefreshTokenAsync(userId)` → returns plain token, stores hash
  - `RotateAsync(presentedTokenHash)` → validates, revokes old, creates new, returns new plain token
  - `DetectTheftAsync(presentedTokenHash)` → checks if token was revoked with replacement → revokes family
  - `RevokeAllForUserAsync(userId)` → called on password change
  - Verify: unit tests cover rotation, theft detection, family revocation

- [ ] 2.3 Update JwtTokenService for 15-min access tokens
  - Change `GenerateToken()` expiry from 30 days to 15 minutes
  - Add `ValidateSecretAtStartup()` called from `Program.cs` before `builder.Build()`
  - Throw `InvalidOperationException` if secret missing or < 32 bytes
  - Verify: integration test - token expires in 15 min, startup fails with weak secret

- [ ] 2.4 Remove query-string token support from middleware
  - Delete lines 115-121 in `JwtAuthenticationMiddleware.cs` (query token handling)
  - Keep header and cookie validation
  - Verify: integration test - query param `?access_token=` returns 401

- [ ] 2.5 Add /api/auth/refresh endpoint
  - New endpoint in `AuthEndpoints.cs`: `POST /api/auth/refresh`
  - Reads refresh token from cookie, calls `RefreshTokenService.RotateAsync()`
  - Sets new access token cookie (15 min) and new refresh token cookie (30 days)
  - Returns 200 with `{ success: true }` or 401 if invalid/expired/theft
  - Verify: integration test - refresh rotates tokens, theft detection revokes family

## 3. Password Policy (auth/password-policy)

- [ ] 3.1 Extend PasswordPolicy with complexity rules
  - Update `PasswordPolicy.IsValid()` to check: length 8-128, uppercase, lowercase, digit, special char
  - Return `ValidationResult` with specific error messages
  - Verify: unit tests for each rule pass/fail correctly

- [ ] 3.2 Implement HaveIBeenPwnedClient with k-anonymity
  - `HaveIBeenPwnedClient.CheckAsync(password)` → SHA-1, send first 5 chars, compare suffixes
  - Timeout 5s, fail-open (return `false` = not breached) on any error with warning log
  - Cache results for 24h in `IMemoryCache` to reduce API calls
  - Verify: unit test with mock HTTP returns breached/not breached, fail-open on error

- [ ] 3.3 Implement FailedLoginTracker for account lockout
  - `InMemoryFailedLoginTracker.RecordFailure(username, ip)` → increments counter keyed by `username|ip`
  - `IsLocked(username, ip)` → true if ≥5 failures in 15 min
  - `Reset(username, ip)` → called on successful login
  - Sliding window cleanup via background timer
  - Verify: unit tests - lockout after 5, reset on success, no enumeration (same response for invalid user)

- [ ] 3.4 Integrate password policy into auth endpoints
  - `AuthEndpoints`: call `PasswordPolicy.Validate()` before hashing on setup/change
  - Call `HaveIBeenPwnedClient.CheckAsync()` on new password (async, non-blocking)
  - Call `FailedLoginTracker` on login failure/success
  - Return 400 with specific errors for complexity, 400 for breached, 429 for lockout
  - Verify: integration tests - complexity enforced, breached rejected, lockout returns 429

- [ ] 3.5 Add password history (last 5)
  - Add `PasswordHistory` table migration (UserId, PasswordHash, CreatedAt)
  - On password change, check against last 5 hashes using `Pbkdf2PasswordHasher.Verify()`
  - Store new hash in history
  - Verify: integration test - reuse of recent password rejected

## 4. Session Management (auth/session-management)

- [ ] 4.1 Harden authentication cookie attributes
  - Update `AuthEndpoints.Login()` cookie options: `Secure=true`, `HttpOnly=true`, `SameSite=SameSiteMode.Strict`, `MaxAge=15min`
  - Add separate refresh token cookie: `Secure=true`, `HttpOnly=true`, `SameSite=SameSiteMode.Strict`, `MaxAge=30days`
  - Verify: integration test - cookies have correct attributes (inspect Set-Cookie headers)

- [ ] 4.2 Remove token from localStorage in frontend
  - Update `src/PlexAutoplay.Web/src/stores/auth.ts`: remove `localStorage.setItem('auth_token')`
  - Token only in HttpOnly cookie (access) and refresh cookie
  - Update `useApi.ts` to not read token from localStorage
  - Verify: manual test - login, check DevTools Application tab → no auth_token in localStorage

- [ ] 4.3 Implement logout with server-side revocation
  - New endpoint `POST /api/auth/logout` in `AuthEndpoints.cs`
  - Calls `RefreshTokenService.RevokeAllForUserAsync("admin")`
  - Clears both cookies with `Delete` (matching path, secure, samesite)
  - Verify: integration test - logout revokes refresh tokens, subsequent requests with old cookie return 401

- [ ] 4.4 Enforce single concurrent session for admin
  - In `RefreshTokenService.RotateAsync()`, revoke all other tokens for same user before creating new
  - Or: on new login, call `RevokeAllForUserAsync()` before issuing tokens
  - Verify: integration test - login from second browser invalidates first session on refresh

## 5. Rate Limiting (api/rate-limiting)

- [ ] 5.1 Implement RateLimitingMiddleware with sliding window
  - `RateLimitingMiddleware` using `System.Threading.RateLimiting.SlidingWindowRateLimiter`
  - Policy configuration via `RateLimitOptions.Policies` (Dictionary<string, RateLimitPolicy>)
  - Key resolver: authenticated → user ID, unauthenticated → IP address
  - Exclude health endpoints (`/health`, `/api/health`)
  - Verify: unit test - middleware returns 429 after limit, headers present

- [ ] 5.2 Configure default rate limit policies
  - Login: 5/min, Setup: 3/hr, Password change: 10/hr, Default: 100/min
  - Policies defined in `appsettings.json` under `RateLimit:` section
  - Environment variable override support
  - Verify: integration test - each endpoint enforces its limit

- [ ] 5.3 Add rate limit headers to responses
  - `X-RateLimit-Limit`, `X-RateLimit-Remaining`, `X-RateLimit-Reset`, `Retry-After` (on 429)
  - Headers added in middleware after limit check
  - Verify: integration test - headers present and accurate

- [ ] 5.4 Handle 429 in frontend
  - Update `useApi.ts`: on 429, parse `Retry-After`, show toast with countdown, auto-retry once
  - Add `useToast` notification for rate limit
  - Verify: manual test - exceed login limit, see toast with timer, auto-retry works

## 6. SSRF Protection (api/ssrf-protection)

- [ ] 6.1 Implement PlexUrlValidator with allowlist and IP validation
  - `PlexUrlValidator.ValidateAsync(url)` → parse, check allowlist, resolve DNS, validate IP ranges
  - Allowlist from `PLEX_ALLOWED_HOSTS` env (comma-separated, wildcard support)
  - Block RFC1918, loopback, link-local, multicast ranges
  - Re-resolve DNS on each call (prevent rebinding)
  - Timeout 5s for DNS + connection
  - Verify: unit tests - allowlist match, private IP blocked, rebinding detected

- [ ] 6.2 Integrate SSRF protection into Plex endpoints
  - `PlexIdentityEndpoint`: call `PlexUrlValidator.ValidateAsync()` before `plexClient.GetIdentityAsync()`
  - `PlexEndpoints` (sync): validate Plex URL from settings before sync
  - On validation failure: return 400, log `security.ssrf.blocked` event
  - Verify: integration test - disallowed host returns 400, private IP returns 400

- [ ] 6.3 Enforce HTTPS in production for Plex URLs
  - In `PlexUrlValidator`: if `ASPNETCORE_ENVIRONMENT=Production` and URL scheme is HTTP → reject
  - In development: allow HTTP with warning log
  - Verify: integration test - HTTP rejected in prod, allowed in dev

- [ ] 6.4 Add request timeout and size limits to Plex HttpClient
  - Configure `PlexApiClient` HttpClient: `Timeout = 10s`, `MaxResponseContentBufferSize = 1MB`
  - Verify: integration test - slow response times out, large response truncated

## 7. Security Headers (security/headers)

- [ ] 7.1 Implement CspMiddleware with nonce generation
  - `CspMiddleware` generates `nonce-{base64(32 random bytes)}` per request
  - Stores in `HttpContext.Items["CspNonce"]`
  - Sets `Content-Security-Policy` (prod) or `Content-Security-Policy-Report-Only` (dev)
  - Policy: `default-src 'self'; script-src 'nonce-{nonce}' 'strict-dynamic'; style-src 'nonce-{nonce}'; img-src 'self' data: https:; font-src 'self'; connect-src 'self' https:; frame-ancestors 'none'; base-uri 'self'; form-action 'self'`
  - Verify: integration test - CSP header present with nonce, Report-Only in dev

- [ ] 7.2 Inject CSP nonce into SPA index.html
  - Option A: Vite plugin `vite-plugin-csp-nonce` to inject `<meta name="csp-nonce" content="...">`
  - Option B: Custom middleware rewrites `index.html` response injecting nonce meta tag
  - Update `useApi.ts` and Vue components to read nonce from meta tag for dynamic scripts
  - Verify: manual test - dev tools shows meta tag with matching nonce, no CSP violations

- [ ] 7.3 Add HSTS, Permissions-Policy, Referrer-Policy headers
  - HSTS: `Strict-Transport-Security: max-age=31536000; includeSubDomains; preload` (prod only)
  - Permissions-Policy: `camera=(), microphone=(), geolocation=(), payment=(), usb=(), magnetometer=(), gyroscope=(), accelerometer=()`
  - Referrer-Policy: `strict-origin-when-cross-origin`
  - Remove `X-XSS-Protection` (deprecated)
  - Use `NetEscapades.AspNetCore.SecurityHeaders` for HSTS/Permissions/Referrer
  - Verify: integration test - headers present in prod, HSTS absent in dev

## 8. Audit Logging (security/audit-logging)

- [ ] 8.1 Define SecurityEvent record and ISecurityEventLogger
  - `SecurityEvent` record in `Application/Events/`: EventType, UserId, IpAddress, CorrelationId, Outcome, Details, Timestamp
  - `ISecurityEventLogger.LogAsync(SecurityEvent)` interface
  - Verify: compiles

- [ ] 8.2 Implement SerilogSecurityEventLogger
  - Uses `Log.ForContext("SecurityEvent", event, destructureObjects: true)`
  - Enriches with correlation ID from `CorrelationIdMiddleware`
  - Structured JSON output
  - Verify: unit test - log output contains all fields as JSON

- [ ] 8.3 Emit security events from auth endpoints
  - Login success: `auth.login.success`
  - Login failure: `auth.login.failed` (reason: invalid_password, locked, not_configured)
  - Password change: `auth.password.changed`
  - Token validation failure: `auth.token.validation_failed` (reason: expired, invalid_signature, invalid_issuer, malformed)
  - Verify: integration test - events logged with correct fields

- [ ] 8.4 Emit security events from settings, SSRF, rate limiting
  - Settings change: `config.settings.changed` (changed fields, Plex token masked)
  - SSRF blocked: `security.ssrf.blocked` (rejected URL, resolved IP)
  - Rate limit exceeded: `security.rate_limit.exceeded` (endpoint, client ID, limit)
  - Verify: integration test - events logged for each scenario

- [ ] 8.5 Ensure correlation ID propagation
  - Verify `CorrelationIdMiddleware` runs early
  - All security events include `CorrelationId` from `HttpContext.Items`
  - Verify: integration test - same correlation ID across all logs for a request

## 9. Filesystem Path Traversal (filesystem/path-traversal)

- [ ] 9.1 Implement FileSystemAuthorizationService
  - `AuthorizePath(requestedPath)` → normalize (`Path.GetFullPath`), resolve symlinks, check prefix against MediaRoots
  - Returns `AuthorizationResult` (Allowed/Denied/NotConfigured)
  - MediaRoots from `IAppSettingsStore.GetAsync()`
  - Verify: unit tests - allowed path, denied path, traversal attempt, symlink escape, no MediaRoots

- [ ] 9.2 Integrate authorization into FileSystemEndpoints
  - Call `FileSystemAuthorizationService.AuthorizePath()` before directory listing
  - Return 403 for denied, 409 for not configured
  - Keep existing 2000-entry limit
  - Remove `AllowAnonymous` attribute (now requires auth)
  - Verify: integration test - auth required, path outside roots returns 403, traversal returns 403

## 10. Container Hardening (infra/container-hardening)

- [ ] 10.1 Update Dockerfile for non-root user
  - Add `RUN groupadd -g 1000 appgroup && useradd -u 1000 -g appgroup -m appuser`
  - `RUN chown -R appuser:appgroup /app`
  - `USER appuser`
  - Verify: `docker build` succeeds, `docker run --rm <image> whoami` returns `appuser`

- [ ] 10.2 Configure read-only rootfs and tmpfs
  - Update `docker-compose.ghcr.yml`:
    - `read_only: true`
    - `tmpfs: - /tmp`
    - `security_opt: - no-new-privileges:true`
    - Volumes: `/data:/data` (rw), `/mnt/media:/mnt/media` (ro if possible)
  - Verify: `docker run --read-only --tmpfs /tmp --security-opt no-new-privileges:true <image> touch /test` fails, `touch /data/test` succeeds

- [ ] 10.3 Verify health check runs as non-root
  - Health check in Dockerfile/Compose uses `curl -f http://localhost:80/health`
  - Runs as appuser (no special config needed)
  - Verify: `docker inspect` shows health check runs, container healthy

## 11. Frontend Integration

- [ ] 11.1 Update useApi.ts for silent refresh on 401
  - Intercept 401 (non-login endpoints), call `POST /api/auth/refresh`, retry original request once
  - Prevent concurrent refresh calls with `isRefreshing` flag
  - On refresh failure (401), logout and redirect to login
  - Verify: manual test - wait for token expiry, make API call → silent refresh → retry succeeds

- [ ] 11.2 Handle 429 with exponential backoff UI
  - Parse `Retry-After` header, show toast with countdown
  - Auto-retry after countdown
  - Max 3 retries then show error
  - Verify: manual test - trigger rate limit, see toast, auto-retry works

- [ ] 11.3 Inject CSP nonce meta tag
  - Use `vite-plugin-csp-nonce` or custom index.html transform
  - `<meta name="csp-nonce" content="<%= cspNonce %>">`
  - Verify: dev tools - meta tag present with nonce matching CSP header

- [ ] 11.4 Update auth store for cookie-only tokens
  - Remove `localStorage` token persistence
  - `checkAuth()` calls `/api/auth/me` (cookie sent automatically)
  - `logout()` calls `/api/auth/logout` endpoint
  - Verify: manual test - login, refresh page → still authenticated, logout → redirected to login

## 12. Integration Testing & Verification

- [ ] 12.1 End-to-end authentication flow
  - Setup → Login → Access protected endpoints → Token expiry → Silent refresh → Logout → Verify revoked
  - Verify: automated test script or manual checklist passes

- [ ] 12.2 Rate limiting integration
  - Exceed limits on login, setup, password change, default endpoints
  - Verify 429 with headers, frontend toast, auto-retry
  - Verify: automated test passes

- [ ] 12.3 SSRF protection integration
  - Test allowlist, private IP, rebinding, HTTPS enforcement
  - Verify security events logged
  - Verify: automated test passes

- [ ] 12.4 Security headers validation
  - Scan with `securityheaders.com` or `observatory.mozilla.org`
  - Verify CSP, HSTS, Permissions-Policy, Referrer-Policy scores
  - Verify: manual scan passes

- [ ] 12.5 Container security validation
  - Run `docker run --read-only --security-opt no-new-privileges:true` 
  - Verify no root processes, capabilities dropped
  - Verify: `docker exec <container> capsh --print` shows empty capability set

- [ ] 12.6 Regression testing
  - Run existing test suite (`dotnet test`, `pnpm test`)
  - Verify no breaking changes to non-security behavior
  - Verify: all tests pass

## Workflow follow-up

- Archive the change after implementation complete and all tests pass
- Verify archived specs copied to main `openspec/specs/`
- Update project documentation (README, DEVELOPMENT_GUIDE) with new security features