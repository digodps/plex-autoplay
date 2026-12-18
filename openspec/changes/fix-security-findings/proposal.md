# Proposal: Correções de Segurança (OWASP Top 10)

## Problem

Code review de segurança ponta a ponta (OWASP Top 10 2021) identificou 32 achados em
backend (.NET 10), frontend (Vue 3), infraestrutura (Docker/CI) e testes E2E.
Este change corrige os achados de severidade **Crítica** e **Alta**, mais correções
de baixo risco de severidade Média/Baixa.

### Achados críticos

| ID | Achado | OWASP |
|---|---|---|
| C1 | Token de auth vazado em URL (query param `access_token`) em SSE e polling do dashboard | B02 Cryptographic Failures |
| C2 | Senha admin `@Admin123` hardcoded em 7 arquivos de teste E2E | B02 / A07 |
| C3 | Senha Redis default fraca (`plexautoplay_secure_pass`) no `docker-compose.ghcr.yml` | B02 |
| C4 | Path traversal no endpoint `/api/filesystem/directories` — qualquer caminho absoluto listado; `IFileSystemAuthorizationService` existe mas nunca é chamado | A01 Broken Access Control |

### Achados altos

| ID | Achado | OWASP |
|---|---|---|
| H1 | CORS com `SetIsOriginAllowed(_ => true)` + `AllowCredentials()` — qualquer origem faz requisições autenticadas. O env `CORS_ORIGINS` já existe no compose mas não é lido pelo backend | A01 |
| H2 | Sem proteção CSRF explícita em endpoints state-changing (mitigado parcialmente por SameSite, mas sem verificação de Origin) | A01 |
| H3 | `DISABLE_RATE_LIMITING=true` desliga todo rate limiting em qualquer ambiente, incluindo Production | A04 Insecure Design |
| H6 | Token Plex armazenado em state reativo do Vue (visível via Vue DevTools) | B02 |

### Achados médios/baixos incluídos

| ID | Achado | OWASP |
|---|---|---|
| M2 | `GlobalExceptionMiddleware` expõe `exception.Message` de `InvalidOperationException` | A05 |
| M4 | `Console.WriteLine` de debug em `Program.cs` vaza estado de segurança | A05 / A09 |
| M5 | Header HSTS ausente | B02 |
| M8 | JWT `ClockSkew = TimeSpan.Zero` — clock drift causa 401 | A07 |
| M10 | Sem `infra/.env.example` documentado | A05 |
| M11 | `console.error` loga bodies de resposta de auth (possíveis senhas/tokens) | A09 |
| M12 | `ImageProxyService` concatena `imagePath` da URL sem validação de scheme/path | A10 SSRF |
| L3 | CSP `connect-src` permite `https:` global | A03 |
| L5 | `SETUP_TOKEN` env var cria backdoor silencioso de setup | A07 |

### Fora de escopo (documentado, com justificativa)

| ID | Justificativa |
|---|---|
| H4 (login rate limit 5/min) | Mantido: `MaxFailedAttempts: 5` + `LockoutMinutes: 15` do `PasswordPolicy` já cobre lockout; 5/min é intencionalmente restritivo para brute force |
| H5 (PlexUrlValidator allow-all por padrão) | Decisão de design documentada na classe: self-hosted LAN precisa aceitar hosts da LAN sem allowlist. Proteção SSRF já existe via `AllowPrivateNetworks` + DNS check. Mudar o default quebra o caso de uso principal |
| H7 (E2E executor como root) | Infra de teste isolada; risco baixo |
| M1 (telemetry expõe logs completos) | App single-admin; filtro de nível é feature, não correção |
| M3 (race condition refresh token) | SQLite single-connection; exposição baixa |
| M6 (breach check) | Requer rede (HIBP); mudança de comportamento para produção |
| M7 (idle timeout) | Feature de UX, não correção de segurança |
| M9 (SQLite PRAGMA synchronous=FULL) | Trade-off de performance |
| L1, L2, L4, L6, L7, L8 | Headers legacy / baixo risco |

## Solution

### 1. C1 — Token sai da URL (frontend)

O backend já autentica via cookie `auth_token` (HttpOnly, setado no login) — o
`JwtAuthenticationMiddleware` aceita o cookie quando não há header `Authorization`.

- **SSE** (`DashboardView.vue`): `new EventSource(url, { withCredentials: true })`
  sem query param — o cookie HttpOnly é enviado automaticamente (padrão já usado
  pelo `useTelemetrySse.ts`).
- **Polling** (`DashboardView.vue`): `fetch(url)` sem query param — same-origin,
  cookie enviado por default (`credentials: 'same-origin'`).

### 2. C2 — Senha de teste via env var (E2E)

- Novo módulo `tests/e2e/utils/testPassword.ts` exporta `TEST_PASSWORD = process.env.TEST_ADMIN_PASSWORD ?? '<fallback>'`.
- Todos os 7 arquivos usam o export. Fallback mantém compatibilidade com
  `PASSWORD_RESET=true` (documentado em AGENTS.md).

### 3. C3 — Redis sem senha default (infra)

- `docker-compose.ghcr.yml`: remove `${REDIS_PASSWORD:-plexautoplay_secure_pass}`
  → exige `${REDIS_PASSWORD}` (sem default). Health check usa a mesma var.

### 4. C4 — FileSystemEndpoint restrito a media roots (backend)

- `FileSystemEndpoints.cs` injeta `IFileSystemAuthorizationService` e chama
  `AuthorizePathAsync()` antes de listar. Path fora dos media roots → 403.

### 5. H1 — CORS restrito por origem (backend)

- `Program.cs` lê `CORS_ORIGINS` (env, já presente no compose) em vez de
  `SetIsOriginAllowed(_ => true)`. Sem a var → apenas same-origin (sem CORS).
  `AllowCredentials()` mantido apenas quando há origens configuradas.

### 6. H2 — Verificação de Origin em requests state-changing (backend)

- Novo middleware `OriginCheckMiddleware`: para `POST/PUT/DELETE/PATCH` em
  `/api/*`, exige header `Origin` que seja same-origin (Host == Origin) quando
  presente. Request sem `Origin` (non-browser, ex.: curl, E2E) é permitido.
  Com `Origin` foraneia → 403.
  - Justificativa: SameSite=Lax/Strict já mitiga CSRF em navegadores modernos;
    o middleware adiciona defesa explícita e barato sem exigir tokens
    anti-forgery (app single-admin, SPA same-origin).

### 7. H3 — `DISABLE_RATE_LIMITING` só fora de Production (backend)

- `Program.cs`: se `DISABLE_RATE_LIMITING=true` e `ASPNETCORE_ENVIRONMENT=Production`
  → loga `Log.Fatal` e ignora a var (rate limiting fica ativo).
- Remove `Console.WriteLine` de debug (M4).

### 8. H6 — Plex token: não persistir em memória após save (frontend)

- `SettingsView.vue`: o campo precisa permanecer reativo (input binding),
  mas após `saveSettings()` com sucesso → `settings.value.plexToken = ''` —
  o token já foi persistido no backend; não fica retido em estado nem no
  input. (Corrigir: a alternativa "let não reativo" inviabilizaria o
  binding do input — ver design §5.)

### 9. M2 — Sanitização de exception messages (backend)

- `GlobalExceptionMiddleware`: `InvalidOperationException` → mensagem genérica
  `"Operation conflict"`. `ArgumentException` mantém a mensagem (é validação
  de input, segura por construção — o message é escrito pelo dev).

### 10. M5 — HSTS (backend)

- `Program.cs`: security headers adicionam
  `Strict-Transport-Security: max-age=31536000; includeSubDomains`
  (aplicado só em HTTPS; em HTTP puro o header não faz efeito mas é inofensivo).

### 11. M8 — JWT clock skew 30s (backend)

- `JwtTokenService.ValidateToken`: `ClockSkew = TimeSpan.FromSeconds(30)`.

### 12. M10 — `infra/.env.example` (infra)

- Arquivo novo documentando todas as vars: `PLEX_URL`, `PLEX_TOKEN`,
  `MEDIA_ROOTS`, `WEB_PORT`, `CORS_ORIGINS`, `CSP_ALLOWED_CONNECT_HOSTS`,
  `REDIS_PASSWORD`, `LOG_LEVEL`, `PASSWORD_RESET`, `USE_WEBSOCKET_SYNC`,
  `JWT_SECRET`.

### 13. M11 — `console.error` sem body de auth (frontend)

- `auth.ts` e `useApi.ts`: `console.error` loga status code, nunca body.

### 14. M12 — ImageProxyService URL segura (backend)

- Valida que `imagePath` não contém scheme (`://`) nem começa com `//`.
- Constrói URL com `new Uri(baseUri, path)` em vez de concatenação.
- Rejeita paths que resolvam para host diferente do `plexUrl`.

### 15. L3 — CSP connect-src restrito (backend)

- `CspMiddleware`: `connect-src 'self'` + hosts permitidos (request host
  já é adicionado dinamicamente) em vez de `https:` global.

### 16. L5 — Remover `SETUP_TOKEN` (dead code / backdoor) (backend)

- `SetupTokenService`/`ISetupTokenValidator` são dead code (não registrados
  em DI, sem consumidores — verificado). Remover ambos os arquivos elimina o
  backdoor silencioso. Pré-condição: re-verificar com grep antes de remover
  (ver design §13).

## Impact

- **Backend**: `Program.cs`, `FileSystemEndpoints.cs`, `GlobalExceptionMiddleware.cs`,
  `JwtTokenService.cs`, `CspMiddleware.cs`, `ImageProxyService.cs`,
  novo `OriginCheckMiddleware.cs` + testes; **removidos**
  `SetupTokenService.cs` e `ISetupTokenValidator.cs`.
- **Frontend**: `DashboardView.vue`, `SettingsView.vue`, `auth.ts`, `useApi.ts`.
- **E2E**: novo `utils/testPassword.ts`, 7 arquivos atualizados.
- **Infra**: `docker-compose.ghcr.yml`, novo `infra/.env.example`.
- **Sem breaking change de contrato** — rotas, DTOs e métodos HTTP mantidos.
  Mudanças de superfície: novos 403 (Origin foraneia em state-changing),
  mensagem genérica para `InvalidOperationException` (409), novos headers
  (HSTS, CORS restrito).
- **Breaking config**: `docker-compose.ghcr.yml` agora exige `REDIS_PASSWORD`
  (fail no parse do compose se ausente — documentado em `.env.example`).
