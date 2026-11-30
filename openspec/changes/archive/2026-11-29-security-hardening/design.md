# Design

## Context

See proposal.md for the security audit findings and motivation. Current state: .NET 10 ASP.NET Core API with custom JWT middleware, SQLite persistence, Vue 3 SPA frontend. Key existing components:
- `JwtAuthenticationMiddleware`: Custom middleware handling token validation from header, cookie, and query string
- `JwtTokenService`: Generates/validates HS256 JWTs with 30-day expiry
- `Pbkdf2PasswordHasher`: 210k iterations, versioned format
- `AuthEndpoints`: Login, setup, password change endpoints
- `Program.cs`: Middleware pipeline with security headers (CSP partial), CORS, static files, auth middleware

## Goals / Non-Goals

**Goals:**
- Implement all 13 capabilities from proposal with clean architecture (separation of concerns, dependency inversion)
- Follow SOLID: each capability in its own module with clear interfaces
- Zero breaking changes to public API contracts beyond explicitly declared ones
- Maintain single-admin model (no multi-user RBAC in this change)
- All new code covered by unit/integration tests

**Non-Goals:**
- Multi-user support or role-based access control
- External identity providers (OIDC, SAML)
- Hardware security module (HSM) integration
- Database encryption at rest (SQLite file-level)
- Distributed rate limiting (Redis) - in-memory sufficient for single-instance

## Decisions

### 1. JWT Token Architecture: Access + Refresh Tokens with Rotation
**Decision**: Short-lived (15min) access tokens in HttpOnly cookie + rotating refresh tokens (30-day sliding expiry) in separate HttpOnly cookie.

**Rationale**: 
- Access token in memory (via cookie) limits exposure window
- Refresh token rotation detects token theft (reused token = revoke family)
- HttpOnly + Secure + SameSite=Strict prevents XSS theft
- Separate cookies allow independent expiry/rotation

**Alternatives considered**:
- Single long-lived token: Rejected (30-day window too large)
- Refresh token in localStorage: Rejected (XSS accessible)
- No rotation (static refresh): Rejected (no theft detection)

**Implementation**:
- New `RefreshTokenService` implementing `IRefreshTokenService` (Application layer)
- `RefreshToken` entity: `TokenHash`, `UserId`, `ExpiresAt`, `CreatedAt`, `RevokedAt`, `ReplacedByTokenHash`
- Store in SQLite via new `IRefreshTokenRepository` (Infrastructure)
- Rotation: on refresh, hash new token, store with `ReplacedByTokenHash` linking to old, mark old revoked
- Theft detection: if presented token hash matches a `RevokedAt` record with `ReplacedByTokenHash` set → revoke entire family (all tokens with same original ancestor)

### 2. Rate Limiting: In-Memory Sliding Window with Per-Endpoint Policies
**Decision**: Custom `RateLimitingMiddleware` using `System.Threading.RateLimiting` (built-in .NET 9+) with policy per endpoint.

**Rationale**:
- No external dependency (Redis) for single-instance deployment
- `SlidingWindowRateLimiter` provides smooth limiting
- Policies configured via `RateLimitOptions` bound to configuration

**Implementation**:
- `RateLimitOptions`: `Policies` dictionary mapping endpoint pattern → `RateLimitPolicy` (PermitLimit, Window, QueueLimit)
- `RateLimitingMiddleware` early in pipeline (before auth)
- Key resolver: `HttpContext.User?.Identity?.Name` (authenticated) else `HttpContext.Connection.RemoteIpAddress`
- Returns standard headers: `X-RateLimit-Limit`, `X-RateLimit-Remaining`, `X-RateLimit-Reset`, `Retry-After`
- Health endpoints excluded via `AllowAnonymous` + policy bypass

### 3. SSRF Protection: Allowlist + DNS Resolution + IP Validation
**Decision**: Validate at request time: parse URL → check allowlist → resolve DNS → validate IP ranges → enforce HTTPS in production.

**Rationale**:
- Allowlist prevents arbitrary domain access
- DNS resolution at request time prevents DNS rebinding (re-resolve on each request)
- IP validation blocks private ranges even if allowlist bypassed
- Timeout/size limits prevent resource exhaustion

**Implementation**:
- `PlexUrlValidator` service (Application) with `ValidateAsync(string url)` returning `ValidationResult`
- `IPAddressRange` utility for CIDR matching (RFC1918, loopback, link-local, multicast)
- `HttpClient` configured with `PooledConnectionLifetime` and `HttpRequestMessage.VersionPolicy = RequestVersionOrHigher`
- Allowlist from `PLEX_ALLOWED_HOSTS` env var (comma-separated, supports wildcards `*.plex.direct`)
- In development: allow HTTP, log warning; in production: require HTTPS

### 4. Security Headers: CSP with Nonces via Middleware
**Decision**: Custom `CspMiddleware` generating per-request nonces, injecting into `Content-Security-Policy` header and making nonce available to SPA via `<meta name="csp-nonce">`.

**Rationale**:
- Nonce-based CSP allows inline scripts/styles for Vite HMR in dev
- `strict-dynamic` allows trusted scripts to load dependencies
- Middleware approach keeps CSP logic out of controllers

**Implementation**:
- `CspMiddleware` after `UseStaticFiles`, before `UseRouting`
- Generates `nonce-{base64(32 random bytes)}` per request
- Policy: `default-src 'self'; script-src 'nonce-{nonce}' 'strict-dynamic'; style-src 'nonce-{nonce}'; img-src 'self' data: https:; font-src 'self'; connect-src 'self' https:; frame-ancestors 'none'; base-uri 'self'; form-action 'self'`
- In development: use `Content-Security-Policy-Report-Only` with same policy
- Exposes nonce via `HttpContext.Items["CspNonce"]` for Razor/Pages or meta tag injection

### 5. Audit Logging: Structured Events via Serilog Enrichers
**Decision**: Serilog `LogContext` enrichment with `SecurityEvent` property, written to structured JSON sink.

**Rationale**:
- Leverages existing Serilog infrastructure
- Correlation ID already in `CorrelationIdMiddleware`
- Structured JSON enables SIEM ingestion

**Implementation**:
- `SecurityEvent` record: `EventType`, `UserId`, `IpAddress`, `CorrelationId`, `Outcome`, `Details` (Dictionary<string, object?>)
- `ISecurityEventLogger` interface (Application) with `LogAsync(SecurityEvent)`
- `SerilogSecurityEventLogger` implementation using `Log.ForContext("SecurityEvent", event, true)`
- Enricher adds `SecurityEvent` as JSON property
- Event types: `auth.login.success`, `auth.login.failed`, `auth.password.changed`, `auth.token.validation_failed`, `config.settings.changed`, `security.ssrf.blocked`, `security.rate_limit.exceeded`

### 6. Password Policy: Complexity + HIBP + Lockout
**Decision**: Extend `PasswordPolicy` with complexity rules, integrate `HaveIBeenPwnedClient` for breach checking, add `FailedLoginTracker` for lockout.

**Rationale**:
- Complexity: NIST 800-63B recommends length over complexity, but we keep both for defense in depth
- HIBP k-anonymity: send first 5 chars of SHA-1, compare locally
- Lockout: in-memory tracker keyed by username+IP (prevents enumeration)

**Implementation**:
- `PasswordPolicy.Validate(string password)` returns `ValidationResult` with errors
- `HaveIBeenPwnedClient`: `HttpClient` with `User-Agent: plex-autoplay-security`, timeout 5s, fail-open
- `FailedLoginTracker`: `ConcurrentDictionary<string, FailedAttempt>` with sliding window cleanup
- Lockout: 5 attempts in 15 min → 15 min lockout, keyed by `username|ip`

### 7. Filesystem Path Restriction: Media Root Validation
**Decision**: Normalize requested path, resolve symlinks, check prefix against configured MediaRoots.

**Rationale**:
- `Path.GetFullPath` resolves `..` and symlinks
- Prefix check ensures containment
- MediaRoots from `IAppSettingsStore` (already cached)

**Implementation**:
- `FileSystemAuthorizationService` with `AuthorizePath(string requestedPath)` returning `AuthorizationResult`
- Called from `FileSystemEndpoints` before directory listing
- Returns 403 if unauthorized, 409 if no MediaRoots configured

### 8. Container Hardening: Multi-stage Dockerfile with Non-root User
**Decision**: Update Dockerfile to create `appuser` (UID 1000), chown `/app`, use `USER appuser`, add `security_opt: no-new-privileges:true` in compose.

**Rationale**:
- Multi-stage build already separates build/runtime
- Non-root prevents container escape via kernel exploits
- Read-only rootfs prevents persistence/modification
- Dropping all capabilities removes attack surface

**Implementation**:
```dockerfile
# In final stage:
RUN groupadd -g 1000 appgroup && useradd -u 1000 -g appgroup -m appuser
RUN chown -R appuser:appgroup /app
USER appuser
# security_opt in docker-compose:
security_opt:
  - no-new-privileges:true
read_only: true
tmpfs:
  - /tmp
volumes:
  - /data:/data  # SQLite writable
```

### 9. Frontend Integration: Refresh Token Flow + Rate Limit Handling
**Decision**: Update `useApi.ts` to intercept 401, call refresh endpoint silently, retry once; handle 429 with exponential backoff UI.

**Rationale**:
- Silent refresh maintains UX without login redirect
- Single retry prevents refresh loops
- 429 handling shows user-friendly message with retry timer

**Implementation**:
- `useApi.ts`: on 401 (non-login), call `POST /api/auth/refresh` (with refresh cookie), retry original request
- On 429: parse `Retry-After`, show toast with countdown, auto-retry
- `auth.ts` store: add `refreshToken` (not stored, cookie-only), `isRefreshing` flag
- New `/api/auth/refresh` endpoint (no body, uses refresh cookie)

## Risks / Trade-offs

| Risk | Mitigation |
|------|------------|
| Refresh token theft before rotation | Short access token (15min) limits damage; rotation detects theft on next use |
| In-memory rate limiting doesn't scale | Document as single-instance limitation; Redis integration tracked as future work |
| HIBP API failure blocks password changes | Fail-open with warning log; retry queue for background check |
| CSP nonces break Vite HMR in dev | Use `Report-Only` in dev; test CSP in staging before prod |
| DNS rebinding despite re-resolution | Short DNS TTL + re-resolve per request; allowlist is primary defense |
| Lockout enables DoS via username enumeration | Same response for invalid user/wrong password; lockout keyed by username+IP |
| Container read-only breaks file uploads | No file uploads in app; only SQLite writes to mounted `/data` |
| Breaking change: clients need refresh support | Versioned API (`/api/v2/auth/*`) not needed - cookie-based, transparent to SPA |

## Migration Plan

1. **Phase 1 (Backend Core)**: JWT refresh tokens, rate limiting, SSRF, audit logging, password policy, filesystem auth
2. **Phase 2 (Headers & Container)**: CSP nonces, HSTS, Permissions-Policy, Dockerfile hardening
3. **Phase 3 (Frontend)**: Refresh flow, 429 handling, nonce meta tag injection
4. **Phase 4 (Testing & Deploy)**: Integration tests, staging deploy, canary to production

**Rollback**: Each phase is independently deployable. Feature flags for: `EnableRefreshTokens`, `EnableRateLimiting`, `EnableCspNonces`. Disable via env var if issues.

## Open Questions

1. **HIBP API key**: Use free tier (rate limited) or paid? → Decide at implementation, free tier sufficient for low volume
2. **CSP nonce injection in Vue**: Vite plugin or manual index.html transform? → Evaluate `vite-plugin-csp-nonce` at implementation
3. **Rate limit storage for multi-instance future**: Design `IRateLimitStore` interface now, implement in-memory, swap later
4. **Correlation ID format**: Keep current GUID or use W3C traceparent? → Keep current for compatibility