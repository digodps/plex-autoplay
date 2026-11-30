# Container Hardening Specification

## Purpose
Hardens the container runtime by running as a non-root user, using a read-only root filesystem, and dropping all unnecessary Linux capabilities.

## Requirements

### Requirement: Non-root user execution
The system SHALL run the application as a dedicated non-root user (UID 1001) inside the container.

#### Scenario: Process runs as non-root
- **WHEN** the container starts
- **THEN** the dotnet process runs with UID 1001 and GID 1001

#### Scenario: No root privileges
- **WHEN** the application attempts an operation requiring root (e.g., binding to port <1024)
- **THEN** the operation fails (application uses port 8080 internally, mapped to 80 by orchestration)

### Requirement: Read-only root filesystem
The system SHALL mount the container's root filesystem as read-only, with writable volumes only for /data (SQLite) and /tmp.

#### Scenario: Root filesystem read-only
- **WHEN** the container runs
- **THEN** attempts to write to /app, /etc, /usr, or other root paths fail with permission denied

#### Scenario: Writable volumes for data and temp
- **WHEN** the application writes to /data/app.db or /tmp
- **THEN** the writes succeed

### Requirement: Dropped Linux capabilities
The system SHALL drop all Linux capabilities except those explicitly required (none for this application).

#### Scenario: No capabilities
- **WHEN** the container runs
- **THEN** the process has no effective capabilities (CAP_DAC_OVERRIDE, CAP_NET_BIND_SERVICE, etc. all dropped)

### Requirement: Non-root user owns application files
The system SHALL ensure the non-root user owns the published application files in /app.

#### Scenario: App files owned by app user
- **WHEN** the container image is built
- **THEN** the /app directory and contents are owned by UID 1001

### Requirement: Health check runs as non-root
The system SHALL configure the container health check to run as the non-root user.

#### Scenario: Health check as non-root
- **WHEN** the container health check executes
- **THEN** it runs with UID 1001
