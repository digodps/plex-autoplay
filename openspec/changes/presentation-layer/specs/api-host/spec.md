# Spec Delta

## Purpose

API .NET que expõe a API REST do plex-autoplay: middleware de JWT, endpoints mapeando os use cases existentes, inicialização do banco e seeder de configuração. A SPA é servida separadamente (Vite dev server em dev, nginx/CDN em prod).

## ADDED Requirements

### Requirement: API serves REST endpoints
The system SHALL expose the REST endpoints documented in the README, mapped to the existing use cases, including: auth (login/setup/change-password), Plex (libraries/scan/sync status/logs/SSE), markers CRUD, series (catalog/episodes), sessions, images proxy, settings, theme, and logs.

#### Scenario: Authenticated request to an API endpoint
- **WHEN** a client sends an `Authorization: Bearer <jwt>` header to a protected route
- **THEN** the handler runs and returns the response for the resource

#### Scenario: Unauthenticated request to a protected route
- **WHEN** a client requests a protected route without a valid JWT
- **THEN** the API responds with 401 and does not invoke the handler

### Requirement: API initializes storage and settings at startup
The system SHALL initialize the SQLite schema and seed default settings before serving traffic, including generating a JWT secret on first start.

#### Scenario: First start
- **WHEN** the API starts with no existing database
- **THEN** the schema is created and default settings (including a generated JWT secret) are persisted before the first request is served

### Requirement: API applies a correlation ID to requests
The system SHALL assign a correlation ID to each incoming request (or propagate an incoming one) so logs and errors can be traced.

#### Scenario: Request without correlation ID
- **WHEN** a request arrives without a correlation header
- **THEN** the API assigns a unique ID and includes it in response headers and logs

### Requirement: API configures CORS for SPA origin
The system SHALL configure CORS to allow requests from the SPA origin (dev: `http://localhost:5173`, prod: configured domain).

#### Scenario: CORS allows SPA origin
- **WHEN** the SPA makes a request to the API from its origin
- **THEN** the API responds with appropriate CORS headers allowing the request