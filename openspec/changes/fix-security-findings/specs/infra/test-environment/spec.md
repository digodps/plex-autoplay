# Spec Delta

## Purpose
Makes the test environment deterministic and fail-fast: the E2E admin test
password comes from the environment, the Redis password is required at compose
parse time, all environment variables are documented in a template, and the
E2E compose disables only the protections that structurally conflict with the
suite — production defaults are untouched.

## ADDED Requirements

### Requirement: E2E admin password via environment variable
The E2E suite SHALL read the admin test password from the
`TEST_ADMIN_PASSWORD` environment variable, with a single documented fallback
that matches the password the app is initialized with (`PASSWORD_RESET=true`
reopens setup). All suite files SHALL import the value from one shared module
instead of duplicating the literal.

#### Scenario: Fallback password used
- **WHEN** the suite runs without TEST_ADMIN_PASSWORD
- **THEN** the suite uses the documented fallback `@Admin123`

#### Scenario: Environment override
- **WHEN** the suite runs with TEST_ADMIN_PASSWORD set
- **THEN** setup, login, and password-change flows use that value

### Requirement: Redis password required at compose parse time
The production compose file SHALL reference the Redis password using the
`${REDIS_PASSWORD:?...}` syntax so that a missing variable fails at compose
parse time with a clear error instead of producing a silently empty password.

#### Scenario: Missing REDIS_PASSWORD fails fast
- **WHEN** `docker compose config` is run without REDIS_PASSWORD
- **THEN** compose fails with an error stating REDIS_PASSWORD is required

#### Scenario: Redis configured with password
- **WHEN** REDIS_PASSWORD is set
- **THEN** redis-server starts with `--requirepass` and the application connects using the same password

### Requirement: Documented environment template
The infrastructure SHALL provide `infra/.env.example` listing every
environment variable consumed by the compose files and the application, with
placeholders only (no real values).

#### Scenario: Example covers all variables
- **WHEN** an operator configures the environment from scratch
- **THEN** `infra/.env.example` documents every variable (bootstrap, CORS, CSP connect hosts, Redis, logging, setup signal)

### Requirement: Hermetic E2E environment
The E2E test compose SHALL declare a non-Production environment and disable
only the protections that structurally conflict with the suite — rate
limiting, the HaveIBeenPwned breach check, and the password-history
constraint — while `docker-compose.yml` (production) keeps its secure
defaults.

#### Scenario: Rate limiting disabled only in the test compose
- **WHEN** the test compose starts the app
- **THEN** ASPNETCORE_ENVIRONMENT=Development and DISABLE_RATE_LIMITING=true are set so the suite is deterministic

#### Scenario: Breach check and history disabled only in the test compose
- **WHEN** the test compose starts the app
- **THEN** PASSWORDPOLICY__ENABLEBREACHCHECK=false and PASSWORDPOLICY__HISTORYCOUNT=0 are set, because the suite restores a test password that is breached on HIBP and that would hit the "last 5" history constraint

#### Scenario: Production compose untouched
- **WHEN** the production compose starts the app
- **THEN** rate limiting, the breach check, and the password history keep their secure defaults
