# Spec Delta

## Purpose
Makes the rate limiting kill-switch environment-gated: the production
environment always enforces rate limiting regardless of
`DISABLE_RATE_LIMITING`, so the flag can only be used for development and
test environments.

## ADDED Requirements

### Requirement: Rate limiting cannot be disabled in production
The system SHALL enforce rate limiting in the Production environment
unconditionally. The `DISABLE_RATE_LIMITING=true` environment variable SHALL
be honored only in non-Production environments. When the variable is set to
`true` in Production, the system SHALL keep the rate limiting middleware in
the pipeline and log a fatal diagnostic explaining that the variable is
ignored.

#### Scenario: DISABLE_RATE_LIMITING honored outside Production
- **WHEN** the app starts with ASPNETCORE_ENVIRONMENT=Development and DISABLE_RATE_LIMITING=true
- **THEN** the rate limiting middleware is not added to the pipeline and a warning is logged

#### Scenario: DISABLE_RATE_LIMITING ignored in Production
- **WHEN** the app starts with ASPNETCORE_ENVIRONMENT=Production and DISABLE_RATE_LIMITING=true
- **THEN** the rate limiting middleware remains in the pipeline and a fatal diagnostic is logged

#### Scenario: Rate limiting enabled by default
- **WHEN** the app starts in Production without DISABLE_RATE_LIMITING
- **THEN** the rate limiting middleware is in the pipeline
