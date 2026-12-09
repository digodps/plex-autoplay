# Spec Delta

## Purpose
Extends the security audit log with an event for CSRF origin rejections, so
operators can detect cross-site request forgery attempts in the same event
stream as other security events.

## ADDED Requirements

### Requirement: CSRF origin rejection logging
The system SHALL log a structured security event named
`security.csrf.origin_rejected` whenever the origin verification middleware
rejects a state-changing request, following the standard security event
format (event name, outcome, user when known, client IP, correlation ID).

#### Scenario: Rejected origin produces security event
- **WHEN** a state-changing request is rejected for a foreign or malformed Origin
- **THEN** a security event `security.csrf.origin_rejected` is logged with the client IP and correlation ID

#### Scenario: Accepted request produces no rejection event
- **WHEN** a state-changing request passes the origin check
- **THEN** no `security.csrf.origin_rejected` event is logged
