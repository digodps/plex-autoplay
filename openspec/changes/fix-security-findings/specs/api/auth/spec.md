# Spec Delta

## Purpose
Removes the static `SETUP_TOKEN` backdoor: initial-configuration access is
governed exclusively by the one-time `PASSWORD_RESET` signal and the
configured credentials, with no alternate environment-variable credential.

## ADDED Requirements

### Requirement: No static setup token backdoor
The system SHALL NOT provide an authentication or authorization path based on
a static `SETUP_TOKEN` environment variable. No code path SHALL read such a
variable and no endpoint SHALL accept a static token as credentials for the
setup or any other flow.

#### Scenario: SETUP_TOKEN has no effect
- **WHEN** the application starts with a `SETUP_TOKEN` environment variable defined
- **THEN** no code path reads the variable and no endpoint accepts its value as credentials

#### Scenario: Setup access governed by PASSWORD_RESET only
- **WHEN** the initial configuration flow is required
- **THEN** it is available only through the one-time `PASSWORD_RESET` signal, which is consumed after the new password is set
