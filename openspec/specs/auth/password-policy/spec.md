# Password Policy Specification

## Purpose
Enforces strong password requirements, detects compromised credentials via breach databases, and implements account lockout to prevent credential stuffing and brute-force attacks.

## Requirements

### Requirement: Password complexity enforcement
The system SHALL require passwords to meet minimum complexity: at least 8 characters, maximum 128 characters, containing at least one uppercase letter, one lowercase letter, one digit, and one special character.

#### Scenario: Valid complex password accepted
- **WHEN** a user sets a password meeting all complexity requirements
- **THEN** the system accepts the password

#### Scenario: Missing uppercase rejected
- **WHEN** a user sets a password missing an uppercase letter
- **THEN** the system rejects the password with a specific error message

#### Scenario: Missing lowercase rejected
- **WHEN** a user sets a password missing a lowercase letter
- **THEN** the system rejects the password with a specific error message

#### Scenario: Missing digit rejected
- **WHEN** a user sets a password missing a digit
- **THEN** the system rejects the password with a specific error message

#### Scenario: Missing special character rejected
- **WHEN** a user sets a password missing a special character
- **THEN** the system rejects the password with a specific error message

#### Scenario: Too short rejected
- **WHEN** a user sets a password shorter than 8 characters
- **THEN** the system rejects the password with a specific error message

#### Scenario: Too long rejected
- **WHEN** a user sets a password longer than 128 characters
- **THEN** the system rejects the password with a specific error message

### Requirement: Breached password detection
The system SHALL check passwords against the HaveIBeenPwned API (k-anonymity model) and reject passwords found in known breaches.

#### Scenario: Breached password rejected
- **WHEN** a user sets a password that exists in the HaveIBeenPwned database
- **THEN** the system rejects the password with a message indicating it has been compromised

#### Scenario: Breach check failure handled gracefully
- **WHEN** the HaveIBeenPwned API is unavailable
- **THEN** the system logs a warning and allows the password (fail-open for availability) while recording the event for retry

### Requirement: Account lockout after failed attempts
The system SHALL lock an account for 15 minutes after 5 consecutive failed login attempts.

#### Scenario: Lockout after 5 failures
- **WHEN** a user fails to authenticate 5 times consecutively
- **THEN** the system locks the account for 15 minutes and returns a 429 Too Many Requests response

#### Scenario: Lockout resets on successful login
- **WHEN** a locked account successfully authenticates after the lockout period
- **THEN** the failed attempt counter resets to zero

#### Scenario: Lockout does not reveal account existence
- **WHEN** a login attempt is made for a non-existent user
- **THEN** the system returns the same response as a valid user with wrong password (no enumeration)

### Requirement: Password history prevention
The system SHALL prevent reuse of the last 5 passwords.

#### Scenario: Recent password reuse rejected
- **WHEN** a user attempts to set a password matching one of their last 5 passwords
- **THEN** the system rejects the password with a message to choose a different one
