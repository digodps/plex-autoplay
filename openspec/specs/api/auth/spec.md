# API Auth Specification

## Purpose
Defines authentication and authorization requirements for the PlexAutoplay API, including rate limiting, audit logging, and account lockout enforcement on auth endpoints.

## Requirements

### Requirement: Auth endpoints require rate limiting
The system SHALL enforce rate limits on all authentication endpoints per the rate-limiting capability.

#### Scenario: Login endpoint rate limited
- **WHEN** a client exceeds 5 login attempts per minute
- **THEN** the system returns 429 with Retry-After header

#### Scenario: Setup endpoint rate limited
- **WHEN** a client exceeds 3 setup attempts per hour
- **THEN** the system returns 429 with Retry-After header

#### Scenario: Password change endpoint rate limited
- **WHEN** a client exceeds 10 password change attempts per hour
- **THEN** the system returns 429 with Retry-After header

### Requirement: Auth endpoints emit security audit events
The system SHALL emit structured security events for all authentication outcomes per the audit-logging capability.

#### Scenario: Login failure logged
- **WHEN** a login attempt fails
- **THEN** an auth.login.failed event is logged with IP and reason

#### Scenario: Login success logged
- **WHEN** a login attempt succeeds
- **THEN** an auth.login.success event is logged

#### Scenario: Password change logged
- **WHEN** a password is changed
- **THEN** an auth.password.changed event is logged

### Requirement: Setup endpoint requires authentication after initial configuration
The system SHALL require a valid access token for the /api/auth/setup endpoint once the system is configured.

#### Scenario: Setup requires auth when configured
- **WHEN** the system is already configured and a request is made to /api/auth/setup
- **THEN** the system returns 401 if no valid token is provided

### Requirement: Account lockout enforced on login
The system SHALL enforce account lockout after 5 failed attempts per the password-policy capability.

#### Scenario: Locked account returns 429
- **WHEN** an account is locked and a login is attempted
- **THEN** the system returns 429 Too Many Requests without revealing lockout vs invalid password
