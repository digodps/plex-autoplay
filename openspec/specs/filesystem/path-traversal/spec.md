# Path Traversal Protection Specification

## Purpose
Restricts filesystem directory listing to only the configured media root directories to prevent path traversal and unauthorized filesystem access.

## Requirements

### Requirement: Media root restriction
The system SHALL only allow directory listing for paths that are subdirectories of configured `MediaRoots`.

#### Scenario: Allowed path under media root
- **WHEN** a request lists a directory that is within a configured MediaRoot
- **THEN** the system returns the directory listing

#### Scenario: Path outside media root rejected
- **WHEN** a request lists a directory outside all configured MediaRoots
- **THEN** the system returns 403 Forbidden

#### Scenario: Path traversal attempt blocked
- **WHEN** a request includes path traversal sequences (../, ..\) attempting to escape MediaRoots
- **THEN** the system normalizes the path, detects the escape attempt, and returns 403 Forbidden

### Requirement: Path normalization before validation
The system SHALL resolve symlinks and normalize the requested path to its canonical form before checking against MediaRoots.

#### Scenario: Symlink outside media root blocked
- **WHEN** a directory within MediaRoot is a symlink pointing outside MediaRoots
- **THEN** the system resolves the symlink and blocks access if the target is outside MediaRoots

### Requirement: Media roots required for filesystem access
The system SHALL return 409 Conflict if no MediaRoots are configured when accessing the filesystem endpoint.

#### Scenario: No media roots configured
- **WHEN** a request is made to /api/filesystem/directories and no MediaRoots exist
- **THEN** the system returns 409 with a message to configure media roots first

### Requirement: Maximum entries limit retained
The system SHALL maintain the existing 2000-entry limit per directory listing.

#### Scenario: Large directory truncated
- **WHEN** a directory contains more than 2000 subdirectories
- **THEN** the system returns only the first 2000 entries sorted alphabetically
