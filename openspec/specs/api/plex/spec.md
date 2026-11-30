# API Plex Integration Specification

## Purpose
Defines Plex integration API requirements including authentication, SSRF protection, and sync/trace endpoint security.

## Requirements

### Requirement: Plex identity endpoint requires authentication
The system SHALL require a valid access token for the /api/plex/identity endpoint.

#### Scenario: Unauthenticated request rejected
- **WHEN** a request is made to /api/plex/identity without a valid token
- **THEN** the system returns 401 Unauthorized

### Requirement: Plex identity endpoint enforces SSRF protection
The system SHALL apply the ssrf-protection capability validations to the Plex identity endpoint.

#### Scenario: Disallowed host rejected
- **WHEN** a request provides a Plex URL not in PLEX_ALLOWED_HOSTS
- **THEN** the system returns 400 Bad Request and logs security.ssrf.blocked

#### Scenario: Private IP blocked
- **WHEN** a request provides a Plex URL resolving to a private IP
- **THEN** the system returns 400 Bad Request and logs security.ssrf.blocked

### Requirement: Sync endpoint requires authentication
The system SHALL require a valid access token for the /api/sync/run endpoint.

#### Scenario: Unauthenticated sync request rejected
- **WHEN** a request is made to /api/sync/run without a valid token
- **THEN** the system returns 401 Unauthorized

### Requirement: Trace endpoints require authentication
The system SHALL require a valid access token for all /api/sync/trace/* endpoints.

#### Scenario: Unauthenticated trace request rejected
- **WHEN** a request is made to /api/sync/trace/* without a valid token
- **THEN** the system returns 401 Unauthorized
