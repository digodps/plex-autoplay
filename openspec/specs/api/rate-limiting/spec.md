# API Rate Limiting Specification

## Purpose
Enforces configurable rate limits on authentication and sensitive endpoints to prevent brute-force attacks, credential stuffing, and denial-of-service via request flooding.

## Requirements

### Requirement: Per-endpoint rate limit policies
The system SHALL enforce distinct rate limits per endpoint: login (5 requests/minute), setup (3 requests/hour), password change (10 requests/hour), and a default of 100 requests/minute for other authenticated endpoints.

#### Scenario: Login rate limit enforced
- **WHEN** a client exceeds 5 login attempts within 1 minute
- **THEN** the system returns 429 Too Many Requests with a Retry-After header

#### Scenario: Setup rate limit enforced
- **WHEN** a client exceeds 3 setup attempts within 1 hour
- **THEN** the system returns 429 Too Many Requests with a Retry-After header

#### Scenario: Password change rate limit enforced
- **WHEN** a client exceeds 10 password change attempts within 1 hour
- **THEN** the system returns 429 Too Many Requests with a Retry-After header

### Requirement: Rate limit by client identifier
The system SHALL identify clients by IP address for unauthenticated endpoints and by user ID for authenticated endpoints.

#### Scenario: Unauthenticated rate limit by IP
- **WHEN** multiple login attempts come from the same IP
- **THEN** the rate limit counter increments per IP address

#### Scenario: Authenticated rate limit by user ID
- **WHEN** multiple password change attempts come from the same authenticated user
- **THEN** the rate limit counter increments per user ID

### Requirement: Rate limit headers in responses
The system SHALL include standard rate limit headers (X-RateLimit-Limit, X-RateLimit-Remaining, X-RateLimit-Reset, Retry-After) in all responses for rate-limited endpoints.

#### Scenario: Rate limit headers present
- **WHEN** a client makes a request to a rate-limited endpoint
- **THEN** the response includes X-RateLimit-Limit, X-RateLimit-Remaining, and X-RateLimit-Reset headers

#### Scenario: Retry-After on limit exceeded
- **WHEN** a client exceeds the rate limit
- **THEN** the response includes a Retry-After header with seconds until reset

### Requirement: Rate limit bypass for health checks
The system SHALL exempt health check endpoints (/health, /api/health) from rate limiting.

#### Scenario: Health checks not rate limited
- **WHEN** a client makes repeated requests to /health
- **THEN** all requests succeed without rate limit headers
