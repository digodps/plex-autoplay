# Security Headers Specification

## Purpose
Applies comprehensive security headers including Content Security Policy with nonces, HTTP Strict Transport Security, and Permissions Policy to mitigate XSS, clickjacking, and feature misuse.

## Requirements

### Requirement: Content Security Policy with nonces
The system SHALL serve a Content-Security-Policy header with script-src and style-src directives using per-request nonces for the SPA, restricting sources to self and approved CDN domains.

#### Scenario: CSP header present with nonce
- **WHEN** a client requests the SPA HTML
- **THEN** the response includes a Content-Security-Policy header with script-src 'nonce-<value>' 'strict-dynamic' and style-src 'nonce-<value>'

#### Scenario: Inline scripts blocked without nonce
- **WHEN** a response contains inline scripts without matching nonce
- **THEN** the browser blocks execution per CSP

#### Scenario: CSP report-only in development
- **WHEN** the application runs in development
- **THEN** the system uses Content-Security-Policy-Report-Only to avoid breaking hot module replacement

### Requirement: HTTP Strict Transport Security
The system SHALL serve a Strict-Transport-Security header with max-age=31536000 (1 year), includeSubDomains, and preload in production.

#### Scenario: HSTS header in production
- **WHEN** a client makes an HTTPS request in production
- **THEN** the response includes Strict-Transport-Security: max-age=31536000; includeSubDomains; preload

#### Scenario: No HSTS in development
- **WHEN** a client makes a request in development
- **THEN** the response does not include the HSTS header

### Requirement: Permissions Policy
The system SHALL serve a Permissions-Policy header restricting access to camera, microphone, geolocation, payment, and other sensitive browser features.

#### Scenario: Permissions-Policy header present
- **WHEN** a client makes any request
- **THEN** the response includes Permissions-Policy: camera=(), microphone=(), geolocation=(), payment=(), usb=(), magnetometer=(), gyroscope=(), accelerometer=()

### Requirement: Removed deprecated headers
The system SHALL NOT serve the deprecated X-XSS-Protection or X-Frame-Options headers (replaced by CSP frame-ancestors).

#### Scenario: No X-XSS-Protection header
- **WHEN** a client makes any request
- **THEN** the response does not include X-XSS-Protection

#### Scenario: frame-ancestors in CSP
- **WHEN** a client requests the SPA
- **THEN** the CSP includes frame-ancestors 'none'

### Requirement: Referrer Policy
The system SHALL serve a Referrer-Policy header with strict-origin-when-cross-origin.

#### Scenario: Referrer-Policy header present
- **WHEN** a client makes any request
- **THEN** the response includes Referrer-Policy: strict-origin-when-cross-origin
