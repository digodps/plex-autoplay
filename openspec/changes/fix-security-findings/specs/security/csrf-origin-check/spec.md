# Spec Delta

## Purpose
Adds a first-line CSRF defense: state-changing HTTP requests carrying an
`Origin` header that does not match the request's own origin are rejected
before authentication runs, protecting the single-admin application from
cross-site request forgery against cookie-authenticated endpoints.

## ADDED Requirements

### Requirement: Origin verification on state-changing requests
The system SHALL verify the `Origin` header on state-changing requests
(POST/PUT/PATCH/DELETE, case-insensitive) before authentication and reject
requests whose Origin is neither same-origin nor listed in `CORS_ORIGINS`,
responding 403 with body `{ "errors": ["forbiddenOrigin"] }`. With an empty
`CORS_ORIGINS` the check is strict same-origin only.

#### Scenario: Foreign origin on POST rejected
- **WHEN** a POST request to /api/* arrives with an `Origin` header from a different host
- **THEN** the system returns 403 with body `{ "errors": ["forbiddenOrigin"] }` before authentication runs

#### Scenario: Same-origin request passes through
- **WHEN** a POST request arrives with an `Origin` header equal to the request's own scheme+host+port
- **THEN** the request proceeds through the normal pipeline

#### Scenario: Allowlisted cross-origin passes through
- **WHEN** a state-changing request arrives with an `Origin` listed in `CORS_ORIGINS` (e.g. the Vite dev server)
- **THEN** the request proceeds through the normal pipeline (the origin is already trusted by the CORS policy)

#### Scenario: Request without Origin passes through
- **WHEN** a state-changing request arrives without an `Origin` header (non-browser client)
- **THEN** the request proceeds through the normal pipeline

#### Scenario: Non-state-changing methods not checked
- **WHEN** a GET request arrives with a foreign `Origin` header
- **THEN** the request proceeds through the normal pipeline

#### Scenario: Uppercase method handled
- **WHEN** a request arrives with method `POST` as delivered by Kestrel (uppercase)
- **THEN** the origin check still applies (case-insensitive method comparison)

### Requirement: Malformed Origin fails closed
The system SHALL treat unparseable or null-valued `Origin` headers on
state-changing requests as forbidden (fail-closed, 403) rather than as a
server error.

#### Scenario: Malformed origin rejected
- **WHEN** a POST request arrives with an `Origin` header that is not a valid URI
- **THEN** the system returns 403 with body `{ "errors": ["forbiddenOrigin"] }`

#### Scenario: Literal null origin rejected
- **WHEN** a POST request arrives with `Origin: null`
- **THEN** the system returns 403 with body `{ "errors": ["forbiddenOrigin"] }`
