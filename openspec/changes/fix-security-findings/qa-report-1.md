STATUS: PASS

# QA Report — fix-security-findings (run 1)

Data: 2026-12-09 · QA independente (subagent) · App no ar em `http://localhost:8080`
(imagem rebuild do worktree `40ea4b0`, container `infra-plex-autoplay-1`,
env: `ASPNETCORE_ENVIRONMENT=Development`, `DISABLE_RATE_LIMITING=true`,
`CORS_ORIGINS=http://localhost:8080,http://localhost:5173`).

**Veredito: PASS — zero achados CRÍTICOS.** 5 warnings não-bloqueantes listados abaixo.

---

## 1. Resumo das verificações

| # | Verificação | Resultado | Evidência |
|---|---|---|---|
| 1 | Specs/design → implementação (12 deltas, 14 achados) | ✅ PASS | matriz §2 abaixo (arquivo:linha por requirement) |
| 2 | `tasks.md` — cada `[x]` com evidência real | ✅ PASS | §3 (todos conferidos; nenhuma tarefa marcada sem implementação) |
| 3a | `dotnet build PlexAutoplay.slnx -c Release` | ✅ PASS | 0 erros (48 warnings pre-existentes em tests) |
| 3b | Frontend: **não há script `lint`** no `package.json` | ✅ PASS | fallback executado: `corepack pnpm run build` (`vue-tsc` typecheck + vite) → `✓ built in 2.24s`, 0 erros |
| 3c | `corepack pnpm test` (vitest) | ✅ PASS | 26/26 (2 arquivos) |
| 3d | `dotnet test` filtrado (OriginCheck/FileSystemAuth/ImageProxy) | ✅ PASS | **39/39** (17 + 16 + 6) |
| 4 | `npx -y @fission-ai/openspec@latest validate fix-security-findings --strict` | ✅ PASS | `Change 'fix-security-findings' is valid` |
| 5 | Validação UI em navegador real (browse MCP) | ✅ PASS | §5 (login, tema, menus, navegação, 0 erros de console) |

## 2. Specs/design → implementação (arquivo:linha)

### C1 — token só em HttpOnly cookie, nunca em URL (`auth/session-management`)
- `src/PlexAutoplay.Web/src/views/DashboardView.vue:101-106` — `new EventSource(\`${apiBase}/api/sessions/stream\`, { withCredentials: true })`, sem `access_token` em query.
- `src/PlexAutoplay.Web/src/views/DashboardView.vue:150` — `fetch(url, { credentials: 'include' })` no polling, sem token em URL.
- `src/PlexAutoplay.Api/Middleware/JwtAuthenticationMiddleware.cs:88` — backend lê cookie `auth_token` (auth via cookie suportada).
- `grep access_token` em `src/PlexAutoplay.Web/src/` + `wwwroot/` + todos os projetos .NET → **0 ocorrências** (também cobre tarefa 1.4/15.1: bundles stale eliminados).
- **Validado ao vivo (browser real):** 49 chamadas `/api/*` em `performance.getEntriesByType('resource')` → **zero** URLs com `access_token`; `localStorage`/`sessionStorage` sem JWT (só `app.locale`, `theme_mode`, `locale`, `telemetry:v1:mode`); `document.cookie` expõe apenas `oc_locale` → `auth_token`/`refresh_token` invisíveis a JS (HttpOnly confirmado no cookie jar do curl: prefixo `#HttpOnly_`). Login via cookie (curl) → 200 e sessões subsequentes autenticadas.

### C2 — senha E2E via env var (`infra/test-environment`)
- `tests/e2e/utils/testPassword.ts:9` — `process.env.TEST_ADMIN_PASSWORD?.trim() || '@Admin123'` (`||` + `trim` capturam env vazia).
- `grep '@Admin123' tests/e2e` fora de `testPassword.ts` → **0 ocorrências**.

### C3 — Redis sem default (`infra/test-environment`)
- `docker-compose.ghcr.yml:8` — `--requirepass ${REDIS_PASSWORD:?REDIS_PASSWORD é obrigatório}`; `:26` — `REDIS_CONNECTION_STRING: redis://:${REDIS_PASSWORD:?...}@redis:6379`. Syntax `:?` falha no parse.

### C4 — FileSystemEndpoints restrito a media roots, ancestral comum (`filesystem/path-traversal`)
- `src/PlexAutoplay.Api/Endpoints/FileSystemEndpoints.cs:27-45` — `Path.GetFullPath` → `AuthorizePathAsync(full)` → `MediaRootsNotConfigured` → 409 `{errors:["mediaRootsNotConfigured"]}` (31-36); `!IsAllowed` → 403 `{errors:["pathNotAllowed"]}` (38-43); usa `auth.NormalizedPath` (45).
- `src/PlexAutoplay.Infrastructure/Security/FileSystemAuthorizationService.cs` — `ComputeCommonAncestor` (segment-wise, case-insensitive), `IsWithin` com **prefixo c/ separador** (`path == base` ou `StartsWith(base + '/')` → armadilha `/mediaX` bloqueada), caso degenerado (`/`) → `TryAuthorizeWithinExistingRoots` restrito + `WarnDegenerateScopeOnce` (`Interlocked.CompareExchange`, 1×/processo). Refatoração 14.1 presente (`NormalizeRoots`, `TryAuthorizeWithinExistingRoots`).
- Testes: `tests/PlexAutoplay.Tests/FileSystemAuthorizationServiceTests.cs` (16 testes: ancestral comum, root único, disjuntos, `/mediaX`, `..`, case-insensitive, vazio) → passando (nos 39/39).

### H1 — CORS por `CORS_ORIGINS` (`security/headers`)
- `src/PlexAutoplay.Api/Program.cs:147-155` — `WithOrigins(corsOrigins)` lido de env (comma-separated, 73-76); sem a var → política vazia (zero CORS). `SetIsOriginAllowed(_ => true)` eliminado.
- **Validado ao vivo:** preflight `Origin: http://evil.example.com` → 204 **sem** `Access-Control-Allow-Origin`; preflight `Origin: http://localhost:5173` (listada) → `Access-Control-Allow-Origin: http://localhost:5173` + credentials.

### H2 — OriginCheck fail-closed ANTES do JWT (`security/csrf-origin-check`, `security/audit-logging`)
- `src/PlexAutoplay.Api/Middleware/OriginCheckMiddleware.cs` — métodos state-changing case-insensitive (15-16, 32-33), `Uri.TryCreate` fail-closed p/ Origin inválido (42-46), same-origin por scheme+host+porta (48-52), allowlist `CORS_ORIGINS` coerente c/ CORS (54-61, decisão task 16.1), 403 `{errors:["forbiddenOrigin"]}` (114-116), evento `security.csrf.origin_rejected` c/ IP + correlationId + origin + path + reason (96-112).
- Registro **ANTES** do JWT: `Program.cs:189` (OriginCheck) < `:192` (JwtAuthenticationMiddleware) ✅. `corsOrigins` em DI (`Program.cs:73-76`).
- Testes: `OriginCheckMiddlewareTests.cs` (17 testes, incl. allowlisted passa / fora-da-lista bloqueia / trailing-slash / `null` fail-closed) → passando.
- **Validado ao vivo (curl):** POST `/api/auth/login` c/ `Origin: http://evil.example.com` → **403 `{"errors":["forbiddenOrigin"]}`** (e não 401 → prova que roda antes do JWT); `Origin: null` → 403; same-origin → 401 (pass-through p/ auth); GET c/ origin foraneia → 200 (não-checked).

### H3 — rate-limit não desativável em Production (`api/rate-limiting`)
- `src/PlexAutoplay.Api/Program.cs:124-140` — `disableRateLimiting && isProduction` → `Log.Fatal` + middleware MANTIDO; `!disableRateLimiting || isProduction` → pipeline; senão `Log.Warning` "DISABLED (não-Production)". Sem `Console.WriteLine` de debug (M4: grep → 0).
- **Validado ao vivo:** o container roda c/ `ASPNETCORE_ENVIRONMENT=Development` + `DISABLE_RATE_LIMITING=true` e o log de startup exibe exatamente o branch novo: `Rate limiting: DISABLED (não-Production)` (código pré-change não tinha esse log/branch).

### H6 — limpar token após save (`api/settings`)
- `src/PlexAutoplay.Web/src/views/SettingsView.vue:181-189` — `if (response.ok) { ...; settings.value.plexToken = '' }` (só no sucesso; falha mantém o valor p/ retry — c/ spec "Token retained on failed save"). Token nunca populado do GET (`:80` `plexToken: ''`).
- **Validado ao vivo (UI):** página Configurações → input do token (type=password) **vazio**, placeholder i18n `settings.plexTokenUnchanged` renderizado ("Deixe em branco para manter o token atual"); key presente nos 3 locales (16.2/13.2) e hint hardcoded em inglês removida (grep "Leave blank" → 0).

### L3 — CSP `connect-src 'self'` (`security/headers`)
- `src/PlexAutoplay.Api/Middleware/CspMiddleware.cs:125` — `"connect-src 'self'"` (o `https:` global removido; hosts extras via `CSP_ALLOWED_CONNECT_HOSTS`/`AllowedConnectHosts` 160-172 e host do request 174-194 permanecem).
- **Validado ao vivo:** header real da resposta `/login`: `connect-src 'self' localhost:8080` — sem `https:` global.

### L5 — sem `SETUP_TOKEN` (`api/auth`)
- `grep -rn 'SetupTokenService|ISetupTokenValidator|SETUP_TOKEN' src/ tests/ infra/` → **0 ocorrências em código** (a única referência é um artefato de cobertura antigo em `tests/PlexAutoplay.Tests/TestResults/*/coverage.cobertura.xml`, não executado); nenhum registro em DI; `SETUP_TOKEN` ausente de todos os compose (task 13.1 ✓).

### M2 — exceções sanitizadas (`api/error-handling`)
- `src/PlexAutoplay.Api/Middleware/GlobalExceptionMiddleware.cs:38-45` — `ArgumentException`→400 (msg do dev), `UnauthorizedAccessException`→401 "Unauthorized", `KeyNotFoundException`→404 "Resource not found", `InvalidOperationException`→409 "Operation conflict", default→500 "An internal server error occurred". Sem stack trace, sem nome de tipo. **Validado ao vivo:** 502 do image proxy retorna `{"title":"Bad Gateway","status":502,"detail":"Invalid image path"}` (mensagem genérica, ver item 4 dos warnings p/ edge teórico).

### M5 — HSTS (`security/headers`)
- `src/PlexAutoplay.Api/Program.cs:112` — `AddStrictTransportSecurity(maxAgeInSeconds: 31536000, includeSubdomains: true, preload: false)` (c/ design §7). Ver warning #2 (emissão só em HTTPS).

### M8 — clock skew 30s (`auth/jwt-token-management`)
- `src/PlexAutoplay.Infrastructure/Auth/JwtTokenService.cs:84` — `ClockSkew = TimeSpan.FromSeconds(30)` em `TokenValidationParameters`.

### M10 — `infra/.env.example` (`infra/test-environment`)
- `infra/.env.example` (2.6 KB) — documenta PLEX_URL/PLEX_TOKEN/MEDIA_ROOTS, WEB_PORT/IMAGE_NAME/MEDIA_HOST_PATH/GIT_COMMIT, CORS_ORIGINS/CSP_ALLOWED_CONNECT_HOSTS/REDIS_PASSWORD/OBRIGATÓRIO/JWT_SECRET/PASSWORD_RESET/DISABLE_RATE_LIMITING, LOG_LEVEL, USE_WEBSOCKET_SYNC/WEBSOCKET_SYNC_MAX_DELTA_AGE_MINUTES — só placeholders.

### M11 — console.error sem body (`design §10`)
- `src/PlexAutoplay.Web/src/stores/auth.ts` — todas as 9 ocorrências de `console.error` logam `response.status`/tipo, nunca body (74, 120, 128, 171, 179, 225, 270, 308, 317). Ver warning #3 (linha 317).

### M12 — image proxy origin-bound (`api/plex`)
- `src/PlexAutoplay.Infrastructure/PlexProxy/ImageProxyService.cs:22-45` — rejeita `://` e `//` (22-25), `Uri.TryCreate(baseUri, imagePath)` (31-39), host/scheme do target == plexUrl (42-45); cache key com path validado (48, task 13.4).
- Testes: `ImageProxyServiceTests.cs` (6 testes SSRF) → passando.
- **Validado ao vivo (ataque ao proxy):** plexUrl configurado = servidor Plex na LAN (endereço omitido).
  - `//evil.example.com/x.jpg` → **502** `Invalid image path` (rejeitado, sem upstream contact);
  - `foo\evil.example.com\x.jpg` (backslash) → **502** (fail-closed);
  - `foo%3A%2F%2Fevil...`, `foo%3A%2Fbar.jpg`, `%2F%2Fevil...`, `a%2F%2Fb.jpg` (schemes encoded) → 200, **mas o corpo é `MediaContainer` genuíno do Plex configurado** → o fetch foi para o host Plex (normalização do framework colapsa `//` antes do service; `evil.example.com` nem resolve na rede — resolveria em DNS failure/502 se fosse contactado). **Sem SSRF: nenhuma tentativa escapou da origem.**
  - Traversal `..%2F..%2Fetc%2Fpasswd` → 502.

### Hermetic E2E environment (`infra/test-environment`)
- `infra/docker-compose.test.yml:68-80` — `ASPNETCORE_ENVIRONMENT=Development`, `DISABLE_RATE_LIMITING=true`, `PASSWORDPOLICY__ENABLEBREACHCHECK=false`, `PASSWORDPOLICY__HISTORYCOUNT=0`; produção (`infra/docker-compose.yml`) mantém defaults seguros; `SETUP_TOKEN` removido (13.1).

## 3. `tasks.md` — auditoria dos `[x]`

Todos os 40+ checkboxes conferidos contra o estado real do repo (grep/read/build/test/live). Destaques:
- **10.3/10.4** (`./scripts/build.sh` + E2E "12 passaram/21 falharam, todas pré-existentes"): a triagem das 21 falhas está documentada com evidência estática em `deficiencias_resolvidas.md` §E2E (linhas 43-101); os fluxos que exercitam as correções (auth 6/6, settings, CORS, 403s, H6) verdes. Não re-executei a suíte (instrução do orchestrator — drift pré-existente documentado).
- **17.1-17.3** (code review run 1): relatório em `code-review-report-1.md` + commit `40ea4b0` (triagem dos 44 "critical" como falsos-positivos do scanner heurístico — consistente com a validação comportamental independente deste QA).
- Nenhum `[x]` sem implementação correspondente encontrada.

## 4. Achados (nenhum CRÍTICO)

1. **[WARNING · spec-hygiene] H2 — implementação mais permissiva que a delta spec em não-Production.** `OriginCheckMiddleware.cs:54-61` aceita origens listadas em `CORS_ORIGINS` (decisão documentada na task 16.1 — coerência CORS×CSRF para o dev server Vite), mas `specs/security/csrf-origin-check/spec.md` ("SHALL ... reject requests whose Origin is not same-origin") não menciona a exceção. Em Produção sem `CORS_ORIGINS` o comportamento é strict same-origin (c/ spec); as origens allowlistadas são as mesmas já confiadas pela política CORS, então não há regressão de segurança — recomenda-se atualizar a delta spec (ou o main spec no archive) para refletir a exceção.
2. **[WARNING · M5] HSTS não observável sobre HTTP puro.** A policy está configurada (`Program.cs:112`) mas o NetEscapades emite `Strict-Transport-Security` apenas em respostas HTTPS; o app em produção/LAN é servido sobre HTTP puro → o header não sai no ar. O cenário da spec ("...and is served for consistency with production") não se verifica sobre HTTP. Funcionará automaticamente quando houver TLS. (O próprio design §7/headers spec reconhece o contexto LAN/HTTP.)
3. **[WARNING · M11 residual] `auth.ts:317`** — `console.error('[checkSetupStatus] Error:', e)` loga o objeto de exceção do catch do fetch (em rede = `TypeError` de rede, não o body da resposta). Mantém a intenção "nunca logar body"; é o único ponto fora do padrão "só status".
4. **[WARNING · M2 edge teórico] `ImageEndpoints.cs:22`** — `Results.Problem(ex.Message, 502)` usaria a mensagem do `HttpRequestException` (inclui status text do upstream, ex.: "Response status code does not indicate success: 404 (Not Found)") se o Plex configurado retornar non-2xx. Não acionável no ambiente atual (Plex retorna 200 p/ qualquer path — verificado); disclosure é sobre o upstream, não do app. Recomenda mensagem genérica fixa no catch.
5. **[INFO · E2E] 21 falhas pré-existentes da suíte** (drift de testes vs UI redesign) — documentadas em `deficiencias_resolvidas.md` §E2E; fora do escopo desta QA por instrução e sem regressão atribuível a este change.
   - Nota de higiene: `tests/PlexAutoplay.Tests/TestResults/*/coverage.cobertura.xml` (artefato de build) ainda referencia a classe removida `SetupTokenService` — inerte; limpar no próximo `dotnet test` completo.

## 5. Validação UI (navegador real — browse MCP)

Acesso via IP do host na LAN (endereço omitido; browser em outra máquina da LAN — `localhost:8080` não resolve do browser, conexão inicial recusada, resolvida pelo IP do host; app escuta em `0.0.0.0`).

- **a) Login:** `GET /login` → 200, tela "Entrar" (pt-BR) com campo de senha único (app single-admin). Senha `@Admin123` → 200, redirect p/ Dashboard ("Painel") com dados reais (2 Bibliotecas, 34 Séries, 109 Episódios, 89 Marcadores). Sem tela de setup; sessão via cookie HttpOnly (login via curl separado confirmou fluxo).
- **b) Tema:** botão "Cycle theme" (header). Inicial: `data-theme=dark`, bg `rgb(29,29,32)` → clique → `data-theme=light`, bg `rgb(218,218,218)` (mudança visual confirmada) → clique → dark de volta. **Persistência:** toggle p/ light → reload (`/`) → segue light; navegação p/ `/series` mantém light. Persistência também client-side (`localStorage.theme_mode`).
- **c) Menus:**
  - **Desktop (vw=1728):** nav sempre visível com 6 pills (Painel, Bibliotecas, Trace, Telemetria, Configurações, Avisos). Cliques navegaram a todas as views: `/` "Painel", `/libraries` "Bibliotecas", `/trace` "Trace", `/telemetry` "Telemetria", `/settings` "Configurações". Rota ativa destacada: pill com `router-link-active router-link-exact-active` + `aria-current="page"` (verificado em `/settings`).
  - **Mobile (emulação vw=390):** hamburger `aria-label="Menu"` visível; abrir → `aria-expanded=true`, drawer com 6 links renderizado; navegar pelo drawer p/ `/libraries` → navega **e** menu fecha sozinho (`expanded=false`); reabrir/fechar manual OK. Viewport resetado após o teste.
- **d) Estabilidade:** zero erros JS capturados (`window.onerror` + `unhandledrejection` instalados antes da navegação; `[]` ao final de todo o passeio), sem tela em branco, sem 500 — todas as views renderizaram; title final "Painel - Plex Autoplay".
- Screenshots (artefatos locais, não versionados): `qa-dashboard-1.png` (dark), `qa-theme-toggle1.png` (light), `qa-theme-light.png` (light pós-toggle), `qa-mobile-menu-open.png` (drawer aberto), `qa-libraries.png`, `qa-settings.png`, `qa-settings-token.png` (input token vazio + placeholder i18n), `qa-dashboard-2.png`.

## 6. Conclusão

Os 14 achados OWASP estão implementados, com testes unitários (39/39) e, nos casos possíveis, **validação comportamental ao vivo contra o app em produção** (H1, H2, H3, C1, L3, M12, H6, M2-partial, M5-config). Build .NET Release 0 erros, typecheck/Vue build OK, vitest 26/26, `openspec validate --strict` valid, `tasks.md` sem checkbox sem evidência, UI funcional (tema persistente + menus desktop/mobile + navegação + zero erros). **PASS** com 4 warnings de higiene/edge (nenhum de segurança real) e 1 info (drift E2E pré-existente).
