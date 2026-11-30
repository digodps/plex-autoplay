# API Filesystem Specification

## Purpose
Defines filesystem access requirements for the PlexAutoplay API, including authentication requirements and path traversal protection.

## Requirements

### Requirement: Filesystem endpoint requires authentication
The system SHALL require a valid access token for the /api/filesystem/directories endpoint.

#### Scenario: Unauthenticated request rejected
- **WHEN** a request is made to /api/filesystem/directories without a valid token
- **THEN** the system returns 401 Unauthorized

### Requirement: Filesystem access restricted to media roots
The system SHALL enforce the path-traversal capability restrictions on all filesystem requests.

#### Scenario: Path outside media root returns 403
- **WHEN** an authenticated request targets a path outside configured MediaRoots
- **THEN** the system returns 403 Forbidden
