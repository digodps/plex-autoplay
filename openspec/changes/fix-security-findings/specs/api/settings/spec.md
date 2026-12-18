# Spec Delta

## Purpose
Stops retaining the Plex token in client memory after a successful settings
save: the token persists only in the backend, reducing the window in which a
compromised client state could leak it.

## ADDED Requirements

### Requirement: Plex token not retained in client state after save
The client SHALL clear the Plex token from the reactive settings state and
from the token input immediately after a successful settings save; an empty
token field SHALL mean "keep the current token" on subsequent saves.

#### Scenario: Token cleared after successful save
- **WHEN** the operator saves settings including a new Plex token and the save succeeds
- **THEN** the reactive state and the token input no longer hold the token value

#### Scenario: Token retained on failed save
- **WHEN** the settings save fails validation
- **THEN** the token value remains in the input so the operator can correct and retry without re-typing

#### Scenario: Empty token keeps current
- **WHEN** the operator saves settings with an empty token field
- **THEN** the backend keeps the previously stored token
