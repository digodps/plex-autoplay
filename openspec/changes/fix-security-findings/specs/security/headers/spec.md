# Spec Delta

## Purpose
Restricts CORS to explicitly configured origins (zero CORS by default),
tightens the CSP `connect-src` directive to same-origin only, and adds
HTTP Strict Transport Security to all responses.

## MODIFIED Requirements

### Requirement: HTTP Strict Transport Security
The system SHALL serve a Strict-Transport-Security header with
max-age=31536000 (1 year) and includeSubDomains on all responses. Preload is
not set because the application may be served over plain HTTP on a LAN.

#### Scenario: HSTS header in production
- **WHEN** a client makes a request in production
- **THEN** the response includes Strict-Transport-Security: max-age=31536000; includeSubDomains

#### Scenario: No HSTS in development
- **WHEN** a client makes a request in development over plain HTTP (localhost)
- **THEN** the HSTS header is not enforced by the browser (inert over non-secure origins, no preload) and is served for consistency with production

## ADDED Requirements

### Requirement: CORS restricted to configured origins
The system SHALL configure CORS only for the origins listed in the
`CORS_ORIGINS` environment variable (comma-separated). When the variable is
absent or empty, the system SHALL apply no CORS policy at all, so that only
same-origin requests (SPA served by the same Kestrel) are accepted and
cross-origin requests are blocked by the browser.

#### Scenario: No CORS_ORIGINS means no CORS policy
- **WHEN** the application starts without CORS_ORIGINS and a cross-origin preflight arrives
- **THEN** the response carries no Access-Control-Allow-Origin header

#### Scenario: Configured origin allowed
- **WHEN** CORS_ORIGINS lists an origin and a preflight arrives from that origin
- **THEN** the response includes Access-Control-Allow-Origin with that origin

#### Scenario: Unlisted origin blocked
- **WHEN** CORS_ORIGINS is set and a preflight arrives from an origin not in the list
- **THEN** the response carries no Access-Control-Allow-Origin header

### Requirement: CSP connect-src restricted to self
The system SHALL issue a Content-Security-Policy whose `connect-src`
directive allows only `'self'` plus the hosts listed in
`CSP_ALLOWED_CONNECT_HOSTS` (when set), instead of the global `https:` scheme.

#### Scenario: Cross-origin connections blocked by CSP
- **WHEN** the SPA attempts a fetch, XHR, or EventSource connection to a host other than the request host
- **THEN** the browser blocks the connection per the CSP connect-src directive

#### Scenario: Same-origin connections allowed
- **WHEN** the SPA fetches /api/* or opens the SSE stream on the same origin
- **THEN** the CSP allows the connection

#### Scenario: Additional connect hosts via env
- **WHEN** CSP_ALLOWED_CONNECT_HOSTS lists a host and the SPA connects to it
- **THEN** the CSP connect-src directive includes that host
