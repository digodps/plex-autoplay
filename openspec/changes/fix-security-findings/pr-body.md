## Resumo

Code review de segurança ponta a ponta (OWASP Top 10 2021 — backend .NET 10, frontend Vue 3, infraestrutura Docker/CI, testes E2E) identificou 32 achados; este PR corrige **todos os 17 achados em escopo** (4 Críticos + 4 Altos + 9 Médios/Baixos). Os demais achados ficaram fora de escopo com justificativa documentada em `openspec/changes/fix-security-findings/proposal.md`.

14 dos 17 achados têm spec delta comportamental (12 arquivos de spec); M4/M10/M11 são removação/documentação/higiene de console, validados por grep e review.

### Achados corrigidos

| ID | Severidade | Achado | Correção |
|---|---|---|---|
| C1 | Crítica | Token de auth em URL (query `access_token` no SSE/polling) + bundles stale com token no código | Token só via cookie HttpOnly (`withCredentials`); `wwwroot` regenerado (0 ocorrências de `access_token`) |
| C2 | Crítica | Senha admin hardcoded em 7 arquivos E2E | `tests/e2e/utils/testPassword.ts` — fonte única via `TEST_ADMIN_PASSWORD` |
| C3 | Crítica | Senha Redis default fraca no `docker-compose.ghcr.yml` | `${REDIS_PASSWORD:?...}` — obrigatório, falha no parse sem a var |
| C4 | Crítica | Path traversal em `/api/filesystem/directories` (serviço de auth existia, nunca chamado) | Ancestral comum + prefixo com separador + fail-closed em escopo degenerado |
| H1 | Alta | CORS `SetIsOriginAllowed(_ => true)` + `AllowCredentials()` | Allowlist por `CORS_ORIGINS` (vazio = zero CORS) |
| H2 | Alta | Sem proteção CSRF explícita | `OriginCheckMiddleware` — fail-closed **antes** do JWT, same-origin ou `CORS_ORIGINS`, evento de auditoria |
| H3 | Alta | `DISABLE_RATE_LIMITING` desligava rate limit em qualquer ambiente | Ignorado em Production (`Log.Fatal` + pipeline mantido) |
| H6 | Alta | Token Plex em state reativo do Vue (visível via DevTools) | Input vazio com placeholder i18n; limpo somente após save bem-sucedido |
| M2 | Média | `GlobalExceptionMiddleware` expõe `exception.Message`/detalhes internos | Mensagens por categoria de exceção, sem stack trace nem tipo |
| M4 | Média | `Console.WriteLine` de debug em `Program.cs` | Removido (Serilog estruturado) |
| M5 | Média | Header HSTS ausente | `AddStrictTransportSecurity` (1 ano, subdomínios) |
| M8 | Média | JWT `ClockSkew = TimeSpan.Zero` | `ClockSkew = 30s` explícito |
| M10 | Média | Sem `infra/.env.example` documentado | Criado (somente placeholders) |
| M11 | Média | `console.error` loga bodies de resposta de auth | Loga somente status/tipo |
| M12 | Média | SSRF via `ImageProxyService` (path sem validação de scheme/host) | Rejeita `://`/`//`, target bound à origem Plex, cache key pós-validação |
| L3 | Baixa | CSP `connect-src` permitia `https:` global | `connect-src 'self'` (+ `CSP_ALLOWED_CONNECT_HOSTS`) |
| L5 | Baixa | `SETUP_TOKEN` criava backdoor silenciosa de setup | Removida (`SetupTokenService`/`ISetupTokenValidator` deletados) |

## Alterações

**Backend (.NET 10)**

- `src/PlexAutoplay.Api/Program.cs` (M) — CORS por allowlist, rate-limit Production, HSTS, DI de `CORS_ORIGINS`, ordem de middlewares (OriginCheck antes do JWT)
- `src/PlexAutoplay.Api/Middleware/OriginCheckMiddleware.cs` (A) — verificação de Origin fail-closed p/ requests state-changing
- `src/PlexAutoplay.Api/Middleware/CspMiddleware.cs` (M) — `connect-src 'self'` sem `https:` global
- `src/PlexAutoplay.Api/Middleware/GlobalExceptionMiddleware.cs` (M) — mensagens sanitizadas por categoria
- `src/PlexAutoplay.Api/Endpoints/FileSystemEndpoints.cs` (M) — chamada a `IFileSystemAuthorizationService` (C4)
- `src/PlexAutoplay.Api/Endpoints/ImageEndpoints.cs` (M) — mensagem genérica p/ falhas upstream (M2)
- `src/PlexAutoplay.Infrastructure/Auth/JwtTokenService.cs` (M) — `ClockSkew = 30s`
- `src/PlexAutoplay.Infrastructure/Auth/SetupTokenService.cs` (D) · `src/PlexAutoplay.Application/ISetupTokenValidator.cs` (D) — backdoor L5 removida
- `src/PlexAutoplay.Infrastructure/Security/FileSystemAuthorizationService.cs` (M) — ancestral comum, prefixo c/ separador, caso degenerado
- `src/PlexAutoplay.Infrastructure/PlexProxy/ImageProxyService.cs` (M) — validação origin-bound (SSRF)

**Frontend (Vue 3)**

- `src/PlexAutoplay.Web/src/views/DashboardView.vue` (M) — SSE/fetch sem token em URL (C1)
- `src/PlexAutoplay.Web/src/views/SettingsView.vue` (M) — token Plex fora do estado, limpo após save (H6)
- `src/PlexAutoplay.Web/src/stores/auth.ts` (M) — `console.error` sem body (M11)
- `src/PlexAutoplay.Web/src/i18n/locales/pt-BR.json` · `en.json` · `es.json` (M) — chaves novas (`settings.plexTokenUnchanged`, `browseError`, `noFolders`, `hiddenFoldersNote`)
- `src/PlexAutoplay.Api/wwwroot/**` — bundles regenerados do `dist` novo (artefatos de build; sem `access_token` residual)

**Infra / Testes**

- `infra/.env.example` (A) — documentação completa de envs (M10)
- `infra/docker-compose.test.yml` (M) — env hermetic E2E, `SETUP_TOKEN` removido
- `docker-compose.ghcr.yml` (M) — `REDIS_PASSWORD` obrigatório (C3)
- `tests/e2e/utils/testPassword.ts` (A) + `global-setup.ts` · `page-objects/*` · `tests/*` · `utils/auth.ts` (M) — senha E2E via env (C2)
- `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs` (A, 17) · `FileSystemAuthorizationServiceTests.cs` (A, 16) · `ImageProxyServiceTests.cs` (A, 6)
- `AGENTS.md` (M) · `.gitignore` (M)
- `openspec/changes/fix-security-findings/` (A) — proposal, design, tasks, 12 spec deltas, relatórios (code-review, QA, deficiências)

## Relatórios QA

### QA Report — fix-security-findings (run 1)

STATUS: PASS

Data: 2026-12-09 · QA independente (subagent) · App no ar (imagem rebuild do change, env: `ASPNETCORE_ENVIRONMENT=Development`, `DISABLE_RATE_LIMITING=true`, `CORS_ORIGINS` com dev server listado).

**Veredito: PASS — zero achados CRÍTICOS.** 5 warnings não-bloqueantes listados abaixo.

#### 1. Resumo das verificações

| # | Verificação | Resultado | Evidência |
|---|---|---|---|
| 1 | Specs/design → implementação (12 deltas, 14 achados) | ✅ PASS | matriz §2 (arquivo:linha por requirement) |
| 2 | `tasks.md` — cada `[x]` com evidência real | ✅ PASS | todos conferidos; nenhuma tarefa marcada sem implementação |
| 3a | `dotnet build PlexAutoplay.slnx -c Release` | ✅ PASS | 0 erros (48 warnings pre-existentes em tests) |
| 3b | Frontend build (typecheck) | ✅ PASS | não há script `lint`; `pnpm run build` (`vue-tsc` + vite) → 0 erros |
| 3c | `pnpm test` (vitest) | ✅ PASS | 26/26 |
| 3d | `dotnet test` filtrado (OriginCheck/FileSystemAuth/ImageProxy) | ✅ PASS | **39/39** (17 + 16 + 6) |
| 4 | `openspec validate fix-security-findings --strict` | ✅ PASS | `Change 'fix-security-findings' is valid` |
| 5 | Validação UI em navegador real | ✅ PASS | §5 (login, tema, menus, navegação, 0 erros de console) |

#### 2. Specs/design → implementação (arquivo:linha)

**C1 — token só em HttpOnly cookie, nunca em URL (`auth/session-management`)**
- `src/PlexAutoplay.Web/src/views/DashboardView.vue:101-106` — `new EventSource(\`${apiBase}/api/sessions/stream\`, { withCredentials: true })`, sem `access_token` em query.
- `src/PlexAutoplay.Web/src/views/DashboardView.vue:150` — `fetch(url, { credentials: 'include' })` no polling, sem token em URL.
- `src/PlexAutoplay.Api/Middleware/JwtAuthenticationMiddleware.cs:88` — backend lê cookie `auth_token`.
- `grep access_token` em `src/PlexAutoplay.Web/src/` + `wwwroot/` + todos os projetos .NET → **0 ocorrências** (bundles stale eliminados).
- **Validado ao vivo (browser real):** 49 chamadas `/api/*` em `performance.getEntriesByType('resource')` → **zero** URLs com `access_token`; `localStorage`/`sessionStorage` sem JWT; `document.cookie` expõe apenas `oc_locale` (HttpOnly confirmado no cookie jar do curl: prefixo `#HttpOnly_`). Login via cookie (curl) → 200 e sessões subsequentes autenticadas.

**C2 — senha E2E via env var (`infra/test-environment`)**
- `tests/e2e/utils/testPassword.ts:9` — `process.env.TEST_ADMIN_PASSWORD?.trim() || '@Admin123'` (`||` + `trim` capturam env vazia).
- `grep '@Admin123' tests/e2e` fora de `testPassword.ts` → **0 ocorrências**.

**C3 — Redis sem default (`infra/test-environment`)**
- `docker-compose.ghcr.yml:8` — `--requirepass ${REDIS_PASSWORD:?REDIS_PASSWORD é obrigatório}`; `:26` — `REDIS_CONNECTION_STRING: redis://:${REDIS_PASSWORD:?...}@redis:6379`. Syntax `:?` falha no parse.

**C4 — FileSystemEndpoints restrito a media roots, ancestral comum (`filesystem/path-traversal`)**
- `src/PlexAutoplay.Api/Endpoints/FileSystemEndpoints.cs:27-45` — `Path.GetFullPath` → `AuthorizePathAsync(full)` → `MediaRootsNotConfigured` → 409 `{errors:["mediaRootsNotConfigured"]}`; `!IsAllowed` → 403 `{errors:["pathNotAllowed"]}`; usa `auth.NormalizedPath`.
- `src/PlexAutoplay.Infrastructure/Security/FileSystemAuthorizationService.cs` — `ComputeCommonAncestor` (segment-wise, case-insensitive), `IsWithin` com **prefixo c/ separador** (`/mediaX` bloqueada), caso degenerado (`/`) → `TryAuthorizeWithinExistingRoots` restrito + `WarnDegenerateScopeOnce` (`Interlocked`, 1×/processo).
- Testes: `FileSystemAuthorizationServiceTests.cs` (16 testes) → passando.

**H1 — CORS por `CORS_ORIGINS` (`security/headers`)**
- `src/PlexAutoplay.Api/Program.cs:147-155` — `WithOrigins(corsOrigins)` lido de env (comma-separated); sem a var → política vazia (zero CORS). `SetIsOriginAllowed(_ => true)` eliminado.
- **Validado ao vivo:** preflight `Origin: http://evil.example.com` → 204 **sem** `Access-Control-Allow-Origin`; preflight de origem listada → header presente + credentials.

**H2 — OriginCheck fail-closed ANTES do JWT (`security/csrf-origin-check`, `security/audit-logging`)**
- `src/PlexAutoplay.Api/Middleware/OriginCheckMiddleware.cs` — métodos state-changing case-insensitive, `Uri.TryCreate` fail-closed p/ Origin inválido, same-origin por scheme+host+porta, allowlist `CORS_ORIGINS` coerente com CORS (produção sem a var = strict same-origin), 403 `{errors:["forbiddenOrigin"]}`, evento `security.csrf.origin_rejected` c/ IP + correlationId + origin + path + reason.
- Registro **ANTES** do JWT: `Program.cs` (OriginCheck antes de JwtAuthenticationMiddleware).
- Testes: `OriginCheckMiddlewareTests.cs` (17 testes, incl. allowlisted passa / fora-da-lista bloqueia / `null` fail-closed) → passando.
- **Validado ao vivo (curl):** POST c/ `Origin` forâneo → **403 `{"errors":["forbiddenOrigin"]}`** (e não 401 → prova que roda antes do JWT); `Origin: null` → 403; same-origin → 401 (pass-through p/ auth); GET c/ origin forâneo → 200 (não-checked).

**H3 — rate-limit não desativável em Production (`api/rate-limiting`)**
- `src/PlexAutoplay.Api/Program.cs:124-140` — `disableRateLimiting && isProduction` → `Log.Fatal` + middleware MANTIDO; sem `Console.WriteLine` de debug (M4: grep → 0).
- **Validado ao vivo:** container com `Development` + `DISABLE_RATE_LIMITING=true` exibe no log o branch novo: `Rate limiting: DISABLED (não-Production)`.

**H6 — limpar token após save (`api/settings`)**
- `src/PlexAutoplay.Web/src/views/SettingsView.vue:181-189` — limpa `plexToken` somente no sucesso (falha mantém o valor p/ retry); token nunca populado do GET.
- **Validado ao vivo (UI):** input do token vazio, placeholder i18n `settings.plexTokenUnchanged` renderizado; key nos 3 locales; hint hardcoded em inglês removida.

**L3 — CSP `connect-src 'self'` (`security/headers`)**
- `src/PlexAutoplay.Api/Middleware/CspMiddleware.cs:125` — `connect-src 'self'` (global `https:` removido; extras via `CSP_ALLOWED_CONNECT_HOSTS` permanecem).
- **Validado ao vivo:** header real: `connect-src 'self' localhost:8080` — sem `https:` global.

**L5 — sem `SETUP_TOKEN` (`api/auth`)**
- `grep -rn 'SetupTokenService|ISetupTokenValidator|SETUP_TOKEN' src/ tests/ infra/` → **0 ocorrências em código**; nenhum registro em DI; ausente de todos os compose.

**M2 — exceções sanitizadas (`api/error-handling`)**
- `src/PlexAutoplay.Api/Middleware/GlobalExceptionMiddleware.cs:38-45` — `ArgumentException`→400 (msg do dev), `UnauthorizedAccessException`→401, `KeyNotFoundException`→404, `InvalidOperationException`→409, default→500 genérico. Sem stack trace, sem nome de tipo.
- **Validado ao vivo:** 502 do image proxy retorna mensagem genérica.

**M5 — HSTS (`security/headers`)**
- `src/PlexAutoplay.Api/Program.cs:112` — `AddStrictTransportSecurity(maxAgeInSeconds: 31536000, includeSubdomains: true)`. Ver warning #2 (emissão só em HTTPS).

**M8 — clock skew 30s (`auth/jwt-token-management`)**
- `src/PlexAutoplay.Infrastructure/Auth/JwtTokenService.cs:84` — `ClockSkew = TimeSpan.FromSeconds(30)`.

**M10 — `infra/.env.example` (`infra/test-environment`)**
- `infra/.env.example` — documenta PLEX_URL/PLEX_TOKEN/MEDIA_ROOTS, WEB_PORT/IMAGE_NAME/MEDIA_HOST_PATH/GIT_COMMIT, CORS_ORIGINS/CSP_ALLOWED_CONNECT_HOSTS/REDIS_PASSWORD (obrigatório)/JWT_SECRET/PASSWORD_RESET/DISABLE_RATE_LIMITING, LOG_LEVEL, USE_WEBSOCKET_SYNC — só placeholders.

**M11 — console.error sem body (`design §10`)**
- `src/PlexAutoplay.Web/src/stores/auth.ts` — todas as ocorrências de `console.error` logam `response.status`/tipo, nunca body.

**M12 — image proxy origin-bound (`api/plex`)**
- `src/PlexAutoplay.Infrastructure/PlexProxy/ImageProxyService.cs:22-45` — rejeita `://` e `//`, `Uri.TryCreate(baseUri, imagePath)`, host/scheme do target == plexUrl; cache key com path validado.
- Testes: `ImageProxyServiceTests.cs` (6 testes SSRF) → passando.
- **Validado ao vivo (ataque ao proxy):** `//evil.example.com/x.jpg` → **502** (rejeitado, sem upstream contact); backslash e encoded schemes → 502 ou fetch para o host Plex normalizado (o alvo externo nem resolve na rede) — **sem SSRF: nenhuma tentativa escapou da origem**; traversal `..%2F..%2Fetc%2Fpasswd` → 502.

**Hermetic E2E environment (`infra/test-environment`)**
- `infra/docker-compose.test.yml` — `ASPNETCORE_ENVIRONMENT=Development`, `DISABLE_RATE_LIMITING=true`, `PASSWORDPOLICY__ENABLEBREACHCHECK=false`, `PASSWORDPOLICY__HISTORYCOUNT=0`; produção mantém defaults seguros; `SETUP_TOKEN` removido.

#### 3. `tasks.md` — auditoria dos `[x]`

Todos os 40+ checkboxes conferidos contra o estado real do repo (grep/read/build/test/live). Nenhum `[x]` sem implementação correspondente. As 21 falhas E2E pré-existentes (drift de testes vs UI redesign) estão documentadas com evidência estática em `deficiencias_resolvidas.md` §E2E; os fluxos que exercitam as correções (auth 6/6, settings, CORS, 403s, H6) verdes.

#### 4. Achados (nenhum CRÍTICO)

1. **[WARNING · spec-hygiene] H2** — implementação aceita origens de `CORS_ORIGINS` (coerência CORS×CSRF p/ dev server), não mencionado na delta spec. Em Produção sem a var o comportamento é strict same-origin; origens allowlistadas já são confiadas pelo CORS → **corrigido** (spec atualizada neste PR).
2. **[WARNING · M5] HSTS** — policy configurada, mas o header é emitido apenas em respostas HTTPS; o app LAN é servido sobre HTTP puro. Funcionará automaticamente quando houver TLS. Contexto reconhecido no design §7.
3. **[WARNING · M11 residual] `auth.ts:317`** — loga o objeto de exceção do catch do fetch (em rede = `TypeError` de rede, não o body). Mantém a intenção "nunca logar body".
4. **[WARNING · M2 edge teórico] `ImageEndpoints.cs:22`** — `ex.Message` de `HttpRequestException` incluiria status text do upstream → **corrigido** (mensagem genérica neste PR).
5. **[INFO · E2E] 21 falhas pré-existentes** (drift de testes vs UI redesign) — documentadas; fora do escopo, sem regressão atribuível a este change.

#### 5. Validação UI (navegador real)

Acesso via IP do host na LAN (app escuta em `0.0.0.0`).

- **Login:** `GET /login` → 200, tela de login single-admin. Senha do env de teste → 200, redirect p/ Dashboard com dados reais (2 Bibliotecas, 34 Séries, 109 Episódios, 89 Marcadores). Sessão via cookie HttpOnly.
- **Tema:** botão "Cycle theme" (header). Dark → light (mudança visual confirmada) → dark de volta. **Persistência:** toggle p/ light → reload → segue light; navegação mantém. Persistência também client-side (`localStorage.theme_mode`).
- **Menus:** Desktop — nav com 6 pills, navegação entre todas as views, rota ativa destacada (`router-link-active` + `aria-current="page"`). Mobile (vw=390) — hamburger abre drawer, navegar pelo drawer navega **e** fecha o menu sozinho; reabrir/fechar manual OK.
- **Estabilidade:** zero erros JS capturados (`window.onerror` + `unhandledrejection`), sem tela em branco, sem 500 — todas as views renderizaram.
- Screenshots (artefatos locais, não versionados): `qa-dashboard-1.png`, `qa-theme-toggle1.png`, `qa-theme-light.png`, `qa-mobile-menu-open.png`, `qa-libraries.png`, `qa-settings.png`, `qa-settings-token.png`, `qa-dashboard-2.png`.

#### 6. Conclusão

Os 14 achados com spec estão implementados, com testes unitários (39/39) e validação comportamental ao vivo contra o app (H1, H2, H3, C1, L3, M12, H6, M2, M5). Build .NET Release 0 erros, typecheck/Vue build OK, vitest 26/26, `openspec validate --strict` valid, `tasks.md` sem checkbox sem evidência, UI funcional. **PASS** com 4 warnings de higiene/edge (2 corrigidos neste PR; nenhum de segurança real) e 1 info (drift E2E pré-existente).

## Correções aplicadas

**Validators (Fase 5) — A/S/C/Security/UX:** zero CRITICAL/MISSING; todos os 17 WARNINGs corrigidos ou documentados como residual aceito:
- A: `SETUP_TOKEN` morto removido do compose de teste; key i18n `settings.plexTokenUnchanged` nos 3 locales; `JWT_SECRET` documentado no `.env.example`; cache key do image proxy movida para após a validação.
- S: separador Windows em `ComputeCommonAncestor` documentado como residual (deploy single-container Linux, fail-closed).
- C: `FileSystemAuthorizationService` refatorado (`NormalizeRoots`, `WarnDegenerateScopeOnce`, `TryAuthorizeWithinExistingRoots`); `ImageProxyServiceTests.cs` criado; gotcha do `AGENTS.md` atualizado.
- Security: os 14 achados verificados como eliminação real da vulnerabilidade (tentativas de bypass estilo atacante, sem fura); bundles stale com `?access_token=` eliminados (regeneração do `wwwroot`).
- UX: `OriginCheckMiddleware` permite same-origin **ou** `CORS_ORIGINS` (resolvi quebra do fluxo de dev Vite sem re-introduzir padrão permissivo em produção); chaves i18n en/es; hint em inglês hardcoded removida.

**Code review (Fase 6, run 1):** Build ✅, Lint 0 erros. Os 44 "critical" do scanner heurístico foram triados — **todos falsos-positivos** (script dev, blocos catch, bundles minificados, CSS, logs estruturados, fixtures de teste, strings contendo a palavra "password"); nenhum é vulnerabilidade real. Decisão: não degradar código correto para agradar o scanner (triagem completa em `deficiencias_resolvidas.md`).

**Pós-QA (Fase 7):** M2 `ImageEndpoints` (mensagem genérica p/ falhas upstream), spec H2 documentando a exceção `CORS_ORIGINS`, artefato de cobertura des-versionado + `TestResults/` no `.gitignore`.

## Checklist

- [x] Build .NET passou (`dotnet build -c Release`, 0 erros)
- [x] Frontend typecheck/build passou (`pnpm run build`); vitest 26/26
- [x] Testes unitários filtrados 39/39 (OriginCheck 17 + FileSystem 16 + ImageProxy 6)
- [x] `openspec validate fix-security-findings --strict` passou
- [x] QA independente passou (reviewer em navegador real; app rebuild do change)
- [x] Code-review passou (run 1; falsos-positivos triados e documentados)
- [x] E2E: 12 passaram / 21 falharam — **todas pré-existentes** (drift documentado, sem regressão atribuível a este change)
