# API Settings Specification

## Purpose
Defines security audit logging requirements for settings modifications in the PlexAutoplay API.

## Requirements

### Requirement: Settings changes emit security audit events
The system SHALL emit a structured security event when security-sensitive settings are modified.

#### Scenario: Plex URL change logged
- **WHEN** the Plex URL is updated via PUT /api/settings
- **THEN** a config.settings.changed event is logged with field "plex_url"

#### Scenario: Plex token change logged (token masked)
- **WHEN** the Plex token is updated via PUT /api/settings
- **THEN** a config.settings.changed event is logged with field "plex_token" and value "***MASKED***"

#### Scenario: Media roots change logged
- **WHEN** media roots are updated via PUT /api/settings
- **THEN** a config.settings.changed event is logged with field "media_roots"

#### Scenario: Sync interval change logged
- **WHEN** the sync interval is updated via PUT /api/settings
- **THEN** a config.settings.changed event is logged with field "sync_interval_minutes"
