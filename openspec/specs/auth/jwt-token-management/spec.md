# JWT Token Management Specification

## Purpose
Manages the complete lifecycle of JWT access and refresh tokens including generation, validation, rotation, and revocation to enforce short-lived credentials and prevent token replay attacks.

## Requirements

### Requirement: Short-lived access tokens
The system SHALL issue JWT access tokens with a maximum lifetime of 15 minutes.

#### Scenario: Access token expiry
- **WHEN** a user authenticates successfully
- **THEN** the issued access token expires within 15 minutes

### Requirement: Refresh token rotation
The system SHALL issue a refresh token alongside each access token and rotate it on every use.

#### Scenario: Refresh token rotation on use
- **WHEN** a client presents a valid refresh token to obtain a new access token
- **THEN** the system issues a new access token and a new refresh token, and invalidates the used refresh token

#### Scenario: Reused refresh token detection
- **WHEN** a client presents a refresh token that was already used (rotated)
- **THEN** the system rejects the request, revokes the entire token family, and requires re-authentication

### Requirement: Refresh token expiry
The system SHALL expire refresh tokens after 30 days of inactivity.

#### Scenario: Inactive refresh token expiry
- **WHEN** a refresh token has not been used for 30 days
- **THEN** the system rejects the token and requires re-authentication

### Requirement: Token secret validation at startup
The system SHALL validate the JWT signing secret at application startup and fail fast if the secret is missing, empty, or below 256 bits of entropy.

#### Scenario: Missing secret at startup
- **WHEN** the application starts and no JWT secret is configured
- **THEN** the application fails to start with a clear error message

#### Scenario: Weak secret at startup
- **WHEN** the application starts and the JWT secret has fewer than 256 bits of entropy
- **THEN** the application fails to start with a clear error message

### Requirement: Token validation with clock skew tolerance
The system SHALL validate token lifetime with zero clock skew tolerance.

#### Scenario: Expired token rejection
- **WHEN** a client presents an access token past its expiration time
- **THEN** the system rejects the token with a 401 Unauthorized response

### Requirement: No query-string token authentication
The system SHALL NOT accept access tokens passed via query string parameters.

#### Scenario: Query string token rejected
- **WHEN** a request includes an `access_token` query parameter
- **THEN** the system ignores the query parameter and requires the token in the Authorization header or secure cookie

### Requirement: Token revocation on password change
The system SHALL revoke all active refresh tokens for a user when their password is changed.

#### Scenario: Refresh tokens revoked on password change
- **WHEN** a user successfully changes their password
- **THEN** all existing refresh tokens for that user are invalidated
