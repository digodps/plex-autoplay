# Spec Delta

## Purpose
Stops leaking internal implementation details to clients through
unhandled-exception responses: only developer-authored validation messages are
surfaced, all other exception types produce generic messages.

## ADDED Requirements

### Requirement: Sanitized exception responses
The system SHALL map unhandled exceptions to status codes with sanitized
messages: only developer-authored validation text is surfaced, and all other
exception types produce fixed generic messages. In no case SHALL a response
include a stack trace, an exception type name, or an internal message.

#### Scenario: Validation error message preserved
- **WHEN** a request triggers an `ArgumentException` with a message written by the developer
- **THEN** the response is 400 with that message

#### Scenario: Conflict error is generic
- **WHEN** a request triggers an `InvalidOperationException`
- **THEN** the response is 409 with the generic message "Operation conflict"

#### Scenario: Unauthorized mapping
- **WHEN** a request triggers an `UnauthorizedAccessException`
- **THEN** the response is 401 with the generic message "Unauthorized"

#### Scenario: Not-found mapping
- **WHEN** a request triggers a `KeyNotFoundException`
- **THEN** the response is 404 with the generic message "Resource not found"

#### Scenario: Unexpected errors do not leak internals
- **WHEN** a request triggers an unhandled exception of any other type
- **THEN** the response is 500 with the generic message "An internal server error occurred" and no stack trace or type name
