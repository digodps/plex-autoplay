# Session Management Specification

## Purpose
Manages secure session handling through hardened cookies, token storage, and explicit logout/revocation flows to prevent session hijacking and token theft.

## Requirements

### Requirement: Secure cookie attributes
The system SHALL set the authentication cookie with Secure=true, HttpOnly=true, SameSite=Strict, and a maximum age matching the access token lifetime (15 minutes).

#### Scenario: Cookie has secure attributes
- **WHEN** a user successfully authenticates
- **THEN** the response sets a cookie with Secure, HttpOnly, SameSite=Strict, and Max-Age=900

#### Scenario: Cookie rejected over HTTP
- **WHEN** a request is made over plain HTTP (non-HTTPS)
- **THEN** the browser does not send the Secure cookie (enforced by browser)

### Requirement: Token storage in HttpOnly cookie only
The system SHALL store the access token exclusively in an HttpOnly cookie and NOT in localStorage, sessionStorage, or JavaScript-accessible cookies.

#### Scenario: No token in localStorage
- **WHEN** a user authenticates
- **THEN** localStorage and sessionStorage do not contain the access token

### Requirement: Explicit logout with server-side revocation
The system SHALL provide a logout endpoint that invalidates the user's refresh token on the server and clears the authentication cookie.

#### Scenario: Logout revokes refresh token
- **WHEN** a user calls the logout endpoint
- **THEN** the user's refresh token is revoked server-side and the auth cookie is cleared

#### Scenario: Post-logout requests rejected
- **WHEN** a request is made with a cookie from a logged-out session
- **THEN** the system rejects the request with 401 Unauthorized

### Requirement: Silent token refresh before expiry
The system SHALL support silent token refresh via a dedicated endpoint that uses the HttpOnly refresh token cookie to obtain a new access token without user interaction.

#### Scenario: Silent refresh succeeds
- **WHEN** the access token is near expiry and the client calls the refresh endpoint with a valid refresh token cookie
- **THEN** the system returns a new access token (in HttpOnly cookie) and rotates the refresh token

#### Scenario: Silent refresh fails gracefully
- **WHEN** the refresh token is invalid, expired, or revoked
- **THEN** the system returns 401 and the client redirects to the login page

### Requirement: Concurrent session limit (single admin)
The system SHALL maintain a single active session for the admin user; a new login invalidates any existing refresh token.

#### Scenario: New login invalidates previous session
- **WHEN** the admin user logs in from a second device/browser
- **THEN** the previous refresh token is revoked and the prior session loses access on next token refresh
