# Proposal

## Why

The security audit identified 37 findings across OWASP Top 10 2021 and NIST 800-53 controls, including **4 Critical** and **6 High** severity issues. Critical gaps exist in access control (missing authorization on sensitive endpoints), authentication (30-day JWT expiry, no refresh tokens, tokens in query strings), SSRF protection (user-controlled Plex URLs fetched server-side), and security logging. This change hardens the application to a production-ready security posture following clean architecture, SOLID, and clean code principles.

## What Changes

- **auth/jwt-token-management**: Shorten access token expiry (15min), add refresh token rotation with revocation, remove query-string token support, enforce strong secret validation at startup
- **auth/password-policy**: Add complexity requirements (uppercase, lowercase, digit, symbol), integrate HaveIBeenPwned breach checking, implement account lockout after 5 failed attempts
- **auth/session-management**: Secure cookies (Secure=true, SameSite=Strict, HttpOnly=true), remove query-string auth, implement proper logout with token revocation
- **api/rate-limiting**: Add rate limiting on auth endpoints (login: 5/min, setup: 3/hr, password change: 10/hr)
- **api/access-control**: Remove `AllowAnonymous` from `/api/sync/run`, `/api/sync/trace/*`, `/api/filesystem/directories`, `/api/plex/identity`; enforce auth on all state-changing endpoints
- **api/ssrf-protection**: Validate Plex URLs against allowlist, block private IP ranges (RFC1918, loopback, link-local), enforce HTTPS in production
- **security/headers**: Add CSP with nonces/hashes for SPA, HSTS, Permissions-Policy, remove XSS protection header (deprecated)
- **security/audit-logging**: Structured security event logging for failed logins, password changes, config modifications, token validation failures, SSRF blocks
- **filesystem/path-traversal**: Restrict `/api/filesystem/directories` to configured `MediaRoots` only, validate path traversal attempts
- **infra/container-hardening**: Run container as non-root user, read-only rootfs, drop capabilities

**BREAKING**: JWT token format changes (shorter expiry + refresh tokens), cookie security flags, removed query-string auth, rate limiting responses

## Capabilities

### New Capabilities
- `auth/jwt-token-management`: Access/refresh token lifecycle, validation, revocation, secret management
- `auth/password-policy`: Password complexity rules, breach detection, account lockout
- `auth/session-management`: Secure cookie handling, token storage, logout/revocation flows
- `api/rate-limiting`: Configurable rate limiting middleware with per-endpoint policies
- `api/ssrf-protection`: URL validation, private IP blocking, allowlist enforcement for outbound requests
- `security/headers`: Comprehensive security headers (CSP, HSTS, Permissions-Policy)
- `security/audit-logging`: Structured security event emission and correlation
- `filesystem/path-traversal`: Path validation against configured root directories
- `infra/container-hardening`: Non-root execution, read-only filesystem, capability dropping

### Modified Capabilities
- `api/auth`: Strengthened authentication endpoints (rate limiting, audit logging, lockout integration)
- `api/settings`: Audit logging on configuration changes
- `api/filesystem`: Path restriction to media roots
- `api/plex`: SSRF protection on Plex identity and sync endpoints

## Impact

**Code**: `JwtAuthenticationMiddleware`, `JwtTokenService`, `AuthEndpoints`, `PlexIdentityEndpoint`, `FileSystemEndpoints`, `Program.cs` (middleware pipeline), `ServiceCollectionExtensions` (DI registration), `Dockerfile`

**APIs**: `/api/auth/*` (new refresh endpoint, changed cookie behavior), `/api/sync/run` (now requires auth), `/api/sync/trace/*` (now requires auth), `/api/filesystem/directories` (restricted to media roots), `/api/plex/identity` (now requires auth + SSRF protection)

**Dependencies**: Add `AspNetCoreRateLimit` or custom rate limiting, `HaveIBeenPwned` client for breach checking

**Configuration**: New env vars for JWT secret validation, rate limit policies, CSP nonces, HSTS max-age, allowed Plex domains

**Frontend**: `useApi.ts` (handle 429 responses, refresh token flow), `auth.ts` store (refresh token storage, silent refresh)