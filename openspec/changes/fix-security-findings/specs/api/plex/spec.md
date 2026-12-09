# Spec Delta

## Purpose
Makes the Plex image proxy origin-bound: target URLs are built through URI
composition instead of string concatenation and any path that could escape
the configured Plex origin is rejected before the upstream is contacted.

## ADDED Requirements

### Requirement: Image proxy URL construction is origin-bound
The system SHALL build image proxy target URLs by composing the configured
Plex URL with the requested path using URI construction (normalization and
validation), and SHALL reject image paths that contain an explicit scheme
(`://`), that start with `//`, or that resolve to a host or scheme different
from the configured Plex URL — all before contacting the upstream server.

#### Scenario: Path with scheme rejected
- **WHEN** an image request path contains `://` or starts with `//`
- **THEN** the system returns 400 without contacting the upstream

#### Scenario: Cross-origin escape rejected
- **WHEN** the resolved image URL has a different host or scheme than the configured Plex URL
- **THEN** the system returns 400 without contacting the upstream

#### Scenario: Same-origin image proxied
- **WHEN** an image request path resolves to the configured Plex host
- **THEN** the system fetches the image from the upstream and returns its bytes
