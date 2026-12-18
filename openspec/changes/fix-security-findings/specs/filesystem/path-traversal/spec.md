# Spec Delta

## Purpose
Adjusts the directory-listing scope so the media-root picker can discover and
add new roots: the browse base is the deepest common ancestor of the
configured media roots, with strict restriction (existing roots only) when the
roots are disjoint.

## MODIFIED Requirements

### Requirement: Media root restriction
The system SHALL allow directory listing for paths at or under the browse
base — the deepest common ancestor (segment-wise, case-insensitive) of the
configured `MediaRoots` — using a separator-aware prefix match
(`path == base` or `path` starts with `base + "/"`). When the media roots
share no common ancestor other than `/`, the system SHALL restrict listing to
the configured media roots themselves (strict behavior) and log a warning that
the picker is limited to existing roots.

#### Scenario: Allowed path under media root
- **WHEN** a request lists a directory that is within a configured MediaRoot or under its common-ancestor browse base
- **THEN** the system returns the directory listing

#### Scenario: Sibling of a root listable under the common ancestor
- **WHEN** media roots are /media/Animes and /media/Filmes and a request lists /media
- **THEN** the system returns the directory listing, enabling discovery of new sibling roots

#### Scenario: Prefix sibling rejected
- **WHEN** the browse base is /media and a request lists /mediaX
- **THEN** the system returns 403 Forbidden (separator-aware prefix match, not raw string prefix)

#### Scenario: Disjoint roots restricted to existing roots
- **WHEN** media roots are /mnt/a and /opt/b (no common ancestor other than /) and a request lists /
- **THEN** the system returns 403 Forbidden and logs a warning that the picker is limited to existing roots

#### Scenario: Path outside media root rejected
- **WHEN** a request lists a directory outside the browse base (e.g. /etc or /app)
- **THEN** the system returns 403 Forbidden

#### Scenario: Path traversal attempt blocked
- **WHEN** a request includes path traversal sequences (../ or ..\) attempting to escape the browse base
- **THEN** the system normalizes the path (Path.GetFullPath) before the check and returns 403 Forbidden
