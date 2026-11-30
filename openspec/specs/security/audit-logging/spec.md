# Security Audit Logging Specification

## Purpose
Emits structured, correlated security events for authentication failures, configuration changes, token validation failures, and SSRF attempts to enable detection, investigation, and compliance.

## Requirements

### Requirement: Structured security event format
The system SHALL log security events in structured JSON format with fields: timestamp (ISO8601), event_type, user_id (or "anonymous"), ip_address, correlation_id, outcome (success/failure), and details (sanitized).

#### Scenario: Security event has required fields
- **WHEN** any security-relevant event occurs
- **THEN** the log entry contains timestamp, event_type, user_id, ip_address, correlation_id, outcome, and details

### Requirement: Failed authentication logging
The system SHALL log a security event for every failed login attempt including the username/identifier (if provided), IP address, and failure reason.

#### Scenario: Failed login logged
- **WHEN** a login attempt fails (wrong password, account locked, user not found)
- **THEN** a security event with event_type="auth.login.failed" is logged with sanitized details

#### Scenario: Successful login logged
- **WHEN** a login attempt succeeds
- **THEN** a security event with event_type="auth.login.success" is logged

### Requirement: Password change logging
The system SHALL log a security event for every password change (setup, reset, change) including the user ID and whether it was a self-service or admin action.

#### Scenario: Password change logged
- **WHEN** a user changes their password
- **THEN** a security event with event_type="auth.password.changed" is logged

### Requirement: Configuration change logging
The system SHALL log a security event for any modification to security-sensitive settings (Plex URL, Plex token, media roots, sync interval, JWT secret).

#### Scenario: Settings change logged
- **WHEN** an authenticated user updates settings via PUT /api/settings
- **THEN** a security event with event_type="config.settings.changed" is logged with changed fields (Plex token masked)

### Requirement: Token validation failure logging
The system SHALL log a security event for every JWT validation failure (expired, invalid signature, wrong issuer/audience, malformed).

#### Scenario: Token validation failure logged
- **WHEN** a request presents an invalid or expired token
- **THEN** a security event with event_type="auth.token.validation_failed" is logged with failure reason

### Requirement: SSRF attempt logging
The system SHALL log a security event when a Plex URL is rejected due to allowlist mismatch or private IP resolution.

#### Scenario: SSRF blocked logged
- **WHEN** a Plex URL validation fails allowlist check or resolves to private IP
- **THEN** a security event with event_type="security.ssrf.blocked" is logged with the rejected URL (sanitized) and resolved IP

### Requirement: Rate limit exceeded logging
The system SHALL log a security event when a client exceeds rate limits on authentication endpoints.

#### Scenario: Rate limit exceeded logged
- **WHEN** a client receives a 429 response on an auth endpoint
- **THEN** a security event with event_type="security.rate_limit.exceeded" is logged with endpoint, client identifier, and limit

### Requirement: Correlation ID propagation
The system SHALL generate a correlation ID per request and include it in all security event logs for that request.

#### Scenario: Correlation ID in all logs
- **WHEN** a request is processed
- **THEN** all security events from that request share the same correlation_id
