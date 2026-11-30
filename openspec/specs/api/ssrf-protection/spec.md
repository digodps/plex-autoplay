# SSRF Protection Specification

## Purpose
Prevents Server-Side Request Forgery by validating all user-supplied URLs against an allowlist, blocking private IP ranges, and enforcing HTTPS for production Plex connections.

## Requirements

### Requirement: Plex URL allowlist validation
The system SHALL only allow Plex URLs that match a configured allowlist of domains/IPs (set via environment variable `PLEX_ALLOWED_HOSTS`).

#### Scenario: Allowed host accepted
- **WHEN** a user provides a Plex URL matching an entry in `PLEX_ALLOWED_HOSTS`
- **THEN** the system proceeds with the connection

#### Scenario: Disallowed host rejected
- **WHEN** a user provides a Plex URL not in `PLEX_ALLOWED_HOSTS`
- **THEN** the system rejects the request with a 400 Bad Request and logs a security event

#### Scenario: Empty allowlist defaults to deny-all
- **WHEN** `PLEX_ALLOWED_HOSTS` is not configured
- **THEN** the system rejects all Plex URL validation requests with a configuration error

### Requirement: Private IP range blocking
The system SHALL resolve the Plex URL's hostname and block connections to private IP ranges (RFC1918: 10.0.0.0/8, 172.16.0.0/12, 192.168.0.0/16), loopback (127.0.0.0/8), link-local (169.254.0.0/16), and multicast (224.0.0.0/4).

#### Scenario: Private IP blocked
- **WHEN** a Plex URL resolves to a private IP address
- **THEN** the system blocks the connection and logs a security event

#### Scenario: Loopback IP blocked
- **WHEN** a Plex URL resolves to 127.0.0.1 or ::1
- **THEN** the system blocks the connection and logs a security event

#### Scenario: DNS rebinding protection
- **WHEN** a Plex URL resolves to a public IP on first lookup but a private IP on subsequent lookup
- **THEN** the system re-validates the IP on each request and blocks if it changes to a private range

### Requirement: HTTPS enforcement in production
The system SHALL require HTTPS for all Plex URLs when the application runs in production mode (ASPNETCORE_ENVIRONMENT=Production).

#### Scenario: HTTP rejected in production
- **WHEN** a user provides an HTTP Plex URL in production
- **THEN** the system rejects the request with a 400 Bad Request

#### Scenario: HTTP allowed in development
- **WHEN** a user provides an HTTP Plex URL in development
- **THEN** the system allows the connection (with warning log)

### Requirement: Request timeout and size limits
The system SHALL enforce a 10-second timeout and 1MB response size limit on all outbound Plex requests.

#### Scenario: Timeout enforced
- **WHEN** a Plex request exceeds 10 seconds
- **THEN** the system cancels the request and returns a gateway timeout error

#### Scenario: Response size limit enforced
- **WHEN** a Plex response exceeds 1MB
- **THEN** the system truncates/closes the connection and returns an error
