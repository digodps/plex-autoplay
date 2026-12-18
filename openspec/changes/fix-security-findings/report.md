# Relatório Consolidado — fix-security-findings

Mudança: revisão de segurança OWASP Top 10 2021 + correção dos 17 achados em
escopo (C1–C4, H1–H3, H6, M2, M4, M5, M8, M10–M12, L3, L5). Fora de escopo
(H4, H5, H7, M1, M3, M6, M7, M9, L1–L2, L4, L6–L8) com justificativa em
`proposal.md`.

Veredito final: **QA PASS** (zero achados críticos) · **Code review PASS**
(build ok, lint 0 erros; 44 "critical" do scanner heurístico triados como
falsos-positivos) · `openspec validate --strict` **valid**.

## Árvore de alterações (vs base `19672f9`)

### Backend (.NET 10)

| Status | Arquivo | + / − |
|---|---|---|
| M | `src/PlexAutoplay.Api/Program.cs` | +41 / −15 |
| A | `src/PlexAutoplay.Api/Middleware/OriginCheckMiddleware.cs` | +118 |
| M | `src/PlexAutoplay.Api/Middleware/CspMiddleware.cs` | +1 / −1 |
| M | `src/PlexAutoplay.Api/Middleware/GlobalExceptionMiddleware.cs` | +1 / −1 |
| M | `src/PlexAutoplay.Api/Endpoints/FileSystemEndpoints.cs` | +20 / −1 |
| M | `src/PlexAutoplay.Api/Endpoints/ImageEndpoints.cs` | +7 / −1 |
| M | `src/PlexAutoplay.Infrastructure/Security/FileSystemAuthorizationService.cs` | +126 / −23 |
| M | `src/PlexAutoplay.Infrastructure/PlexProxy/ImageProxyService.cs` | +27 / −3 |
| M | `src/PlexAutoplay.Infrastructure/Auth/JwtTokenService.cs` | +1 / −1 |
| D | `src/PlexAutoplay.Infrastructure/Auth/SetupTokenService.cs` | −74 |
| D | `src/PlexAutoplay.Application/ISetupTokenValidator.cs` | −10 |

### Frontend (Vue 3)

| Status | Arquivo | + / − |
|---|---|---|
| M | `src/PlexAutoplay.Web/src/views/DashboardView.vue` | +6 / −6 |
| M | `src/PlexAutoplay.Web/src/views/SettingsView.vue` | +4 / −2 |
| M | `src/PlexAutoplay.Web/src/stores/auth.ts` | +8 / −8 |
| M | `src/PlexAutoplay.Web/src/i18n/locales/pt-BR.json` | +1 |
| M | `src/PlexAutoplay.Web/src/i18n/locales/en.json` | +4 |
| M | `src/PlexAutoplay.Web/src/i18n/locales/es.json` | +4 |
| A/D/R | `src/PlexAutoplay.Api/wwwroot/**` (69 bundles) | regenerado do `dist` novo — zero `access_token` residual |

### Infra / Testes

| Status | Arquivo | + / − |
|---|---|---|
| A | `infra/.env.example` | +58 / −78 |
| M | `infra/docker-compose.test.yml` | +16 / −1 |
| M | `docker-compose.ghcr.yml` | +3 / −3 |
| A | `tests/e2e/utils/testPassword.ts` | +9 |
| M | `tests/e2e/global-setup.ts` | +4 / −3 |
| M | `tests/e2e/page-objects/LoginPage.ts` | +2 / −1 |
| M | `tests/e2e/page-objects/SetupPage.ts` | +2 / −1 |
| M | `tests/e2e/tests/auth.spec.ts` | +1 / −2 |
| M | `tests/e2e/tests/settings.spec.ts` | +2 / −1 |
| M | `tests/e2e/utils/auth.ts` | +5 / −6 |
| A | `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs` | +303 |
| A | `tests/PlexAutoplay.Tests/FileSystemAuthorizationServiceTests.cs` | +143 |
| A | `tests/PlexAutoplay.Tests/ImageProxyServiceTests.cs` | +142 |
| M | `tests/PlexAutoplay.Tests/PlexAutoplay.Tests.csproj` | +1 |
| D | `tests/PlexAutoplay.Tests/TestResults/**/coverage.cobertura.xml` | −27464 (artefato stale des-versionado) |
| M | `.gitignore` | +4 |
| M | `AGENTS.md` | +1 / −1 |

### Artefatos OpenSpec

| Status | Arquivo |
|---|---|
| A | `openspec/changes/fix-security-findings/proposal.md` |
| A | `openspec/changes/fix-security-findings/design.md` |
| A | `openspec/changes/fix-security-findings/tasks.md` |
| A | `openspec/changes/fix-security-findings/deficiencias_resolvidas.md` |
| A | `openspec/changes/fix-security-findings/specs/**` (12 deltas) |
| A | `openspec/changes/fix-security-findings/code-review-report-1.md` |
| A | `openspec/changes/fix-security-findings/qa-report-1.md` |
| A | `openspec/changes/fix-security-findings/pr-body.md` · `report.md` |

## Relatórios por iteração

| Iteração | Artifacts | Resultado |
|---|---|---|
| Goldfish Review (A/S/C/Security/UX) | `deficiencias_resolvidas.md` §Goldfish | aprovado; achados alimentaram o design |
| Validators (A/S/C/Security/UX) | `deficiencias_resolvidas.md` §Validators | 0 CRITICAL/MISSING; 17 WARNINGs — todos corrigidos ou residual aceito documentado |
| Code review run 1 | `code-review-report-1.md` + triagem em `deficiencias_resolvidas.md` §Code Review | Build ✅, Lint 0 erros; 44 "critical" = falsos-positivos do scanner heurístico |
| QA run 1 | `qa-report-1.md` | **STATUS: PASS** — 0 críticos; 4 warnings (2 corrigidos pós-QA) + 1 info (drift E2E pré-existente) |

## Rodadas de correção

1. **Validators (Fase 5):** `SETUP_TOKEN` morto removido do compose de teste;
   key i18n `settings.plexTokenUnchanged` (3 locales); `JWT_SECRET` no
   `.env.example`; cache key do image proxy pós-validação; refatoração de
   `FileSystemAuthorizationService` (`NormalizeRoots`, `WarnDegenerateScopeOnce`
   `Interlocked`, `TryAuthorizeWithinExistingRoots`); `ImageProxyServiceTests`
   criado; bundles stale com `?access_token=` eliminados (regeneração do
   `wwwroot`); allowlist `CORS_ORIGINS` no `OriginCheckMiddleware` (decisão do
   orchestrator — dev flow Vite sem re-introduzir padrão permissivo); chaves
   i18n en/es; hint em inglês hardcoded removida.
2. **Pós-QA (Fase 7):** `ImageEndpoints` — mensagem genérica p/ falhas
   upstream (M2); spec H2 documentando a exceção `CORS_ORIGINS` (align
   spec↔impl); artefato de cobertura des-versionado + `TestResults/` no
   `.gitignore`.
3. **Script do skill:** 2 bugs bloqueantes em `code-review-skill.py`
   (sintaxe da lista `NIST_PATTERNS`; regex SOLID/OCP com grupo não fechado) —
   corrigidos fora do repo (skill).

## Evidências de teste

- `dotnet build PlexAutoplay.slnx -c Release` → **0 erros**
- `dotnet test` filtrado (OriginCheck/FileSystemAuth/ImageProxy) → **39/39**
  (17 + 16 + 6). Suíte completa não roda nesta host (testes Redis-dependent
  pré-existentes) — sempre com `--filter`.
- `pnpm run build` (vue-tsc typecheck + vite) → **0 erros**; `pnpm test`
  (vitest) → **26/26**
- `openspec validate fix-security-findings --strict` → **valid**
- `dotnet format --verify-no-changes` → ok
- Validação comportamental ao vivo (QA, app rebuild do change):
  - H2: POST c/ Origin forâneo → 403 `forbiddenOrigin` (antes do JWT, não 401);
    `Origin: null` → 403; same-origin → pass-through
  - H1: preflight forâneo → 204 sem `Access-Control-Allow-Origin`; origem
    listada → ACAO + credentials
  - C1: 49 chamadas de rede sem `access_token` em URL; tokens invisíveis a JS
    (HttpOnly confirmado)
  - M12: ataques SSRF (`//evil`, backslash, encoded schemes, traversal) →
    rejeitados/normalizados p/ origem Plex — sem escape
  - H3: log de startup exibe o branch novo (`DISABLED (não-Production)`)
  - L3: CSP real `connect-src 'self' localhost:8080` (sem `https:` global)
  - H6: input do token vazio + placeholder i18n
  - M2: 502 do image proxy com mensagem genérica
  - UI: login, tema light/dark persistente, menus desktop/mobile, zero erros JS
- E2E (stack hermetic, 1 worker): **12 passaram / 21 falharam — todas as 21
  pré-existentes** (drift de testes vs UI redesign; triagem com evidência em
  `deficiencias_resolvidas.md` §E2E). Fluxos que exercitam as correções
  (auth, settings, CORS, 403s) verdes.

## Próximos passos

1. Revisar e mesclar o PR (base `main`).
2. Ao mesclar: o PR inclui o `wwwroot` regenerado — nada a fazer extra.
3. Após merge, opcional: archive do change (`openspec archive`) e sync dos
   deltas para os main specs.
4. Follow-ups documentados (fora deste escopo, candidatos a futuros changes):
   - HSTS: provisionar TLS (o header só sai em HTTPS)
   - `ComputeCommonAncestor`: suporte a separador Windows (residual aceito —
     deploy single-container Linux, fail-closed)
   - Escape de symlink em `MEDIA_ROOTS` (mitigado por bind-mounts `:ro`)
   - Drift da suíte E2E (21 specs vs UI redesign)
   - `PlexUrlValidator` allow-all (H5) e rate limit de login (H4) — decisões
     de design mantidas
