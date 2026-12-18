# Spec Delta

## Purpose
Introduces a bounded clock skew tolerance (30 seconds) in JWT validation so
that minor clock drift between client and server does not reject effectively
valid tokens, while expired tokens beyond the window are still rejected.

## MODIFIED Requirements

### Requirement: Token validation with clock skew tolerance
The system SHALL validate token lifetime with a 30-second clock skew
tolerance.

#### Scenario: Expired token rejection
- **WHEN** a client presents an access token that expired more than 30 seconds ago
- **THEN** the system rejects the token with a 401 Unauthorized response

#### Scenario: Skew within window tolerated
- **WHEN** a client presents an access token whose expiration is in the past but within the 30-second skew window (clock drift)
- **THEN** the system accepts the token
