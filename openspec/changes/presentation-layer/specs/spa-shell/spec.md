# Spec Delta

## Purpose

Shell da SPA: barra de menu superior flutuante estilo oMLX, tema claro/escuro/automático,
rotas client-side, i18n (pt-BR/en/es) e o gate de autenticação que conduz setup → login → dashboard.
A SPA é um projeto Vite/Vue 3 independente que consome a API via HTTP (`VITE_API_BASE_URL`).

## ADDED Requirements

### Requirement: Floating pill navbar
The system SHALL render a sticky, full-width top navbar with the app logo and title on the left, a floating pill navigation (centered) with exactly five sections — Painel, Bibliotecas, Séries, Marcadores, Configurações — and a theme dropdown + locale dropdown + user menu on the right, plus a hamburger menu on mobile that exposes the same sections.

#### Scenario: Desktop navigation
- **WHEN** the viewport is desktop-width
- **THEN** the pill navbar is visible, the active section is highlighted with a white active pill, and inactive sections use muted text

#### Scenario: Mobile navigation
- **WHEN** the viewport is mobile-width
- **THEN** the pill navbar collapses into a hamburger button that opens a menu listing the same five sections

### Requirement: Light/dark/auto theme
The system SHALL render light and dark themes via a `data-theme` attribute on the document, switchable from the navbar dropdown (Automático/Claro/Escuro), persisted via the theme endpoint (`/api/theme`), and respecting `prefers-color-scheme` when in Automático mode.

#### Scenario: User selects dark mode
- **WHEN** the user selects "Escuro" in the theme dropdown
- **THEN** the document renders with dark tokens and the choice is persisted

#### Scenario: Automático follows the system
- **WHEN** the user selects "Automático"
- **THEN** the theme follows the OS color scheme and updates live on change

### Requirement: SPA routing
The system SHALL use client-side routing for the five sections, with sub-routes for series details and for the Painel sub-views (Sessões, Logs) reachable via dropdowns in the Painel.

#### Scenario: Deep link to a section
- **WHEN** a browser loads a deep link (e.g. `/marcadores`)
- **THEN** the client router renders that section without a full reload

### Requirement: Auth gate
The system SHALL route unauthenticated users to the login view (or the setup wizard when the instance is not configured yet), and authenticated users into the Painel, without exposing protected views to the login screen.

#### Scenario: Not configured
- **WHEN** the instance has no admin credentials yet
- **THEN** the router redirects to the setup wizard

#### Scenario: Authenticated
- **WHEN** the user has a valid JWT
- **THEN** the router redirects to the Painel

### Requirement: i18n
The system SHALL render all user-facing text in pt-BR, en or es, with the locale selectable from the navbar and persisted across sessions.

#### Scenario: User switches language
- **WHEN** the user selects a different locale
- **THEN** all user-facing text re-renders in that locale without a reload

### Requirement: SPA consumes API via configured base URL
The system SHALL read the API base URL from `VITE_API_BASE_URL` (dev: `http://localhost:8000`, prod: configured domain) and use it for all API requests.

#### Scenario: API base URL configured
- **WHEN** the SPA makes an API request
- **THEN** it uses the configured base URL and includes the JWT in the Authorization header when authenticated