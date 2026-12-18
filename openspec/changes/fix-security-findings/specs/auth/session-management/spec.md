# Spec Delta

## Purpose
Closes the remaining path where the access token leaves the HttpOnly cookie:
client-constructed request URLs (SSE stream and job polling) no longer carry
the token as a query parameter — the browser sends the HttpOnly
`auth_token` cookie automatically.

## MODIFIED Requirements

### Requirement: Token storage in HttpOnly cookie only
The system SHALL store the access token exclusively in an HttpOnly cookie and
SHALL NOT expose it in URL query parameters, localStorage, sessionStorage, or
any JavaScript-accessible storage — including client-constructed request
URLs: the SPA authenticates API calls, the SSE stream, and job polling via
the cookie (with `withCredentials`/`credentials: 'include'` as insurance for
cross-origin deployments).

#### Scenario: No token in localStorage
- **WHEN** a user authenticates
- **THEN** localStorage and sessionStorage do not contain the access token

#### Scenario: No token in request URLs
- **WHEN** the SPA issues an authenticated request (API call, SSE stream, or job polling)
- **THEN** the request URL contains no `access_token` query parameter and the browser sends the HttpOnly `auth_token` cookie

#### Scenario: SSE stream authenticated via cookie
- **WHEN** the SPA opens the sessions SSE stream
- **THEN** the EventSource is created with `withCredentials: true` and no token in the URL
