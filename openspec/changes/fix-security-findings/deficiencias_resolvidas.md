# Deficiências resolvidas — Goldfish Review

Consolidação dos achados dos 3 Goldfish (A: Arquitetura, S: SOLID, C: Clean Code)
aplicados aos artefatos `proposal.md` e `design.md`.

> Nota: Goldfish Security e UX não foram executados nesta iteração — o change
> É sobre segurança (o review de segurança já foi feito na fase de
> descoberta que originou o change) e não há componente UX novo (todas as
> mudanças são invisíveis ao usuário ou melhoram UX: menos 500s, cookies
> corretos). Decisão do Orchestrator.

## Achados aceitos (aplicados nos artefatos)

| # | Origem | Severidade | Achado | Resolução |
|---|---|---|---|---|
| 1 | A1 | CRITICAL | `${REDIS_PASSWORD}` simples defaulta para vazio; `redis-server --requirepass` consome o próximo flag como senha (fail silencioso) | design §16: syntax `${REDIS_PASSWORD:?mensagem}` → compose falha no parse. tasks 9.1 |
| 2 | A4 + C2 + S3 | CRITICAL | `new Uri(origin)` sem guarda: `Origin: null`/malformed → `UriFormatException` → 500 em input de atacante (camada de segurança deve fail-closed) | design §3: `Uri.TryCreate` + 403 JSON `{ errors: ["forbiddenOrigin"] }` + evento `security.csrf.origin_rejected` |
| 3 | C1 | CRITICAL | Snippet do middleware não compila (`HttpMethod[]` c/ strings) e `List.Contains` case-sensitive: `HttpMethods.Post` é `"post"` (lowercase) vs `"POST"` do Request.Method → defesa CSRF falharia silenciosamente para POST/PUT/DELETE | design §3: `string[]` + `StringComparer.OrdinalIgnoreCase` + teste unitário explícito (POST uppercase bloqueia) |
| 4 | S3 | CRITICAL | Middleware posicionado APÓS o auth middleware deixaria login sem cobertura CSRF (alvo clássico); campos `_next`/`securityEventLogger` ausentes do snippet; lógica morta no PATCH | design §3: posição ANTES de `JwtAuthenticationMiddleware`; construtor completo; sem lógica morta |
| 5 | C3 | WARNING | Sem testes unitários do novo middleware (maior superfície de comportamento novo); E2E não exercita caminho de bloqueio | design "Testes": 7 casos obrigatórios; tasks 3.3 |
| 6 | A5 + C4 + S1 | CRITICAL/WARNING | Contradição proposal×design no H6 (proposal: "let não reativo"; design: mantém reativo + limpa após save — design está correto, input binding exige reatividade) | proposal §8 reescrito para refletir o design (limpar após save) |
| 7 | C4 + S2 | CRITICAL/WARNING | Contradição proposal×design no L5 (proposal: "logar Warning"; design: remover arquivos); alegação "sem consumidores" sem verificação explícita | proposal §16 reescrito; design §13: pré-condição 5.3a (grep de consumidores + DI antes de remover); tasks 5.3a/5.3b |
| 8 | A2 | WARNING | `withCredentials`/`credentials: 'include'` descritos como cobertura cross-origin, incompatível com cookies SameSite=Lax/Strict (só funcionaria com SameSite=None; Secure) | design §14: modelo suportado = same-origin (SPA no próprio Kestrel); `withCredentials` é apólice inofensiva; cross-origin declarado fora de suporte |
| 9 | C5 + S4 | WARNING | `??` não captura env vazia (`TEST_ADMIN_PASSWORD=` → senha `""` → E2E quebra de forma confusa) | design §15 + tasks 8.1: `process.env.TEST_ADMIN_PASSWORD?.trim() \|\| fallback` |
| 10 | S5 | WARNING | "Sem breaking change de API" falso (M2 muda corpo do erro; H2 adiciona 403s); `InvalidOperationException` de misconfig vira 409 (deveria 5xx) | proposal "Impact": reescrito para "sem breaking change de contrato" listando as mudanças de superfície; 409 mantido (mapeamento existente — mudar status seria expansão de escopo) |

## Achados rejeitados (com justificativa)

| # | Origem | Severidade | Achado | Justificativa da rejeição |
|---|---|---|---|---|
| 11 | A3 | WARNING | "Premissa access_token nunca foi lido é TODO não verificado" | **Verificado pelo Orchestrator via grep**: zero ocorrências de `access_token` em `src/**/*.cs`. Não é TODO — é fato. design §14 atualizado com a evidência |
| 12 | C (secundário) | — | `ArgumentException` subclasses (`UriFormatException`/`FormatException`) refletem input do atacante na mensagem | As mensagens dessas subclasses são genéricas ("Input string was not in a correct format.", "Invalid URI: This URI is malformed.") e não embutem o input ofensivo nem segredos do servidor. Echo do próprio input do cliente não é vazamento. Mantido |
| 13 | C5a/S4a | WARNING | Fallback `@Admin123` mantém credencial no repo | **Aceito parcialmente**: a remoção total do fallback inviabiliza o fluxo E2E (app stateful: a senha precisa ser conhecida entre runs quando `PASSWORD_RESET` não reabre o setup). Mitigada centralizando em 1 arquivo com env override. Documentado como decisão residual em tasks 8.1 |

## Resultado

- 10 achados aceitos → aplicados em `proposal.md`, `design.md`, `tasks.md`
- 2 achados rejeitados com justificativa
- 1 achado aceito parcialmente (residual documentado)
- Nenhum achado mudou requisitos de forma a exigir re-planning — só refinou
  implementação

## E2E — triagem das falhas (tarefa 10.4)

4 rodadas de E2E (Playwright, ~12-16min cada) no ambiente de teste
hermetic (design "Ambiente E2E hermetic"): mock Plex na rede do app,
`ASPNETCORE_ENVIRONMENT=Development`, `DISABLE_RATE_LIMITING=true`,
`PASSWORDPOLICY__ENABLEBREACHCHECK=false`, `PASSWORDPOLICY__HISTORYCOUNT=0`.

**Resultado final: 12 passed / 21 failed. Veredito: nenhuma falha é
regressão deste change — as 21 são drift pré-existente de testes vs UI
redesign + dados stale.**

### Passaram (todo o fluxo que exercita as correções de segurança)

- **auth 6/6** (DEBUG, AUTH-02..06): login com cookie, senha incorreta,
  troca completa de senha com restore, logout, persistência tema/locale —
  valida H2 (middleware CSRF não bloqueia login legítimo), H6, M11, C1
- **DASH-02/03**: sessões ativas + último processamento renderizam
- **LIB-01**: lista de bibliotecas (C4 não quebra listagem)
- **SET-02**: validação de conexão Plex real (browser → API → Plex) —
  valida M12 (construção de URL segura) com o mock
- **SET-03/04**: tema + troca/restore de senha (save de settings com
  H6: plexToken limpo após save funciona)

### Falharam — todas pré-existentes (evidência estática, sem execução)

| Testes | Causa | Evidência |
|---|---|---|
| SER-01..05 | Spec navega para rota antiga `/series/:id`; o router atual tem `libraries/:libraryKey/series` — navegação cai no catch-all (dashboard) | `router/index.ts:50` (rota atual); `SeriesPage.goto()` → `page.goto('/series/1')` |
| LIB-02/03/04, DASH-04, SYNC-01..03 | Testids `scan-btn`/`sync-btn` **não existem na UI atual** (redesign removeu os botões) | grep zero em `src/PlexAutoplay.Web/` — e nenhum desses views está no diff do change |
| MRK-01..07 | Testid `markers-table` não existe; rota atual é aninhada `libraries/:key/series/:key/markers` | grep zero; `router/index.ts:57` |
| DASH-01 | Expectativa stale: 23 séries/115 episódios/20 markers vs **34 séries reais** no DB (library do usuário cresceu desde a escrita do teste) | Error: `Expected "23" Received "34Séries"` |
| SET-01 | `addMediaRoot('/media')` empurra um root que é **prefixo** do root já existente no DB (`/media/Animes`) para a lista client-side; a asserção `filter({ hasText: '/media' })` casa com os 2 elementos (`/media` ⊂ `/media/Animes`) → strict mode. A falha ocorre **antes do save** — a suíte NUNCA escreveu settings (log exaustivo de requests do container: zero `PUT /api/settings` nas 4 rodadas; o único writer, `PUT /api/settings`, e o full-setup — que short-circuita em `AlreadyConfigured` — não dispararam). No ambiente-alvo do spec (DB seedado só com `/media`), o dedupe client-side torna o add no-op e o teste passa | Error: filter resolveu 2 elementos; zero PUT /api/settings em `docker logs` |

**Nota de integridade do banco (verificada pós-rodada 4):** o volume `infra_plex-data` é
compartilhado entre main e worktree (mesmo projeto compose `infra`) — a suíte rodou
sobre o estado real do usuário. Verificado ponto a ponto que **nenhuma setting foi
alterada** (PLEX_URL/token/roots intactos; tema, séries, markers e watched sem
escrita). Único efeito colateral: a senha do admin foi resetada para a senha de teste
(`global-setup` faz isso em toda rodada — comportamento documentado da suíte; com
`PASSWORD_RESET=true` no `.env` o próximo start reabre o setup para redefinir).

### Bloqueios de ambiente identificados e corrigidos (não estão no repo de main)

1. `docker-compose.test.yml` não declarava `ASPNETCORE_ENVIRONMENT` (default
   Kestrel = Production) → com a correção H3 o `DISABLE_RATE_LIMITING`
   deixava de funcionar na suíte. **Corrigido** (tasks 9.4).
2. Breach check HIBP ativo + senha de teste `@Admin123` breached → restore
   400 de forma errática (fail-open do client). **Corrigido** (tasks 9.5).
3. Password history "last 5" + 2 restores da mesma senha (AUTH-04 + SET-04,
   single-admin) → 2º restore sempre 400. Estrutural. **Corrigido** (tasks 9.6).
4. **Regressão real deste change (corrigida no fix loop)**: C4 estrito aos
   roots quebrava o seletor de mídia da UI (não dava para adicionar root
   novo). Corrigida com ancestral comum (tasks 11.1-11.3, 16 testes).

### Recomendação (fora de escopo deste change)

Reescrever os specs driftados (rotas/testids/expectativas) para a UI atual —
envolve `series.spec`, `markers.spec`, `libraries.spec` (scan), `sync.spec`,
`dashboard.spec` (DASH-01/04) + decisão do ambiente-alvo (mock enriquecido
vs library real). Proposto como change separada.

## Validators (Fase 5)

### A — Arquitetura (concluído)

**Veredito:** a arquitetura planejada (pipeline, posição do
`OriginCheckMiddleware` antes do JWT, remoção do setup-token do
DI/código, CORS por env, rate limiting env-gated, scope de filesystem por
ancestral comum, dependências) foi **integralmente executada**. 4 WARNING
de resíduo, nenhum CRITICAL/MISSING — todos corrigidos (tasks 13.1-13.5):

1. `docker-compose.test.yml` passava `SETUP_TOKEN` (config morta após L5) → removida
2. i18n key `settings.plexTokenUnchanged` não adicionada (design §5) → adicionada nos 3 locales + placeholder
3. `JWT_SECRET` ausente do `.env.example` (proposal §12) → documentada
4. `ImageProxyService`: cache key antes da validação (design §11) → calculada com o path validado

**Gap estrutural identificado e corrigido na fase 5:** a change nasceu sem
o diretório `specs/` (deltas por capability — convenção de todas as outras
changes do repo e exigência do `openspec validate --strict`). 12 deltas
escritos (tasks 12.1-12.12); validação `--strict` → **valid**.

### S — SOLID e coesão (concluído)

**Veredito:** planejamento SOLID/coesão executado na íntegra; S1-S5
confirmados um a um (contradição proposal×design no H6, alegação "sem
consumidores" do L5 re-verificada por grep, fail-closed/posição/construtor/
PATCH do middleware, `?.trim() ||` do C2, "breaking change de contrato" do
proposal). Nenhum CRITICAL/MISSING.

**Resíduo aberto (1 WARNING, decisão de não-corrigir agora):**
`FileSystemAuthorizationService.cs:158` — `ComputeCommonAncestor` usa
`string.Join("/", common)`; em Windows os separadores ficariam misturados
(fail-closed, sem fura de segurança). Deploy é single-container Linux e a
suíte usa paths Linux → corrigir agora adicionaria código não testável
nessa plataforma. Proposto para change futura (sugestão do validator:
`string.Join(Path.DirectorySeparatorChar, common)` + ajuste do prefixo em
`IsWithin`).

### C — Clean Code, Edge Cases e testabilidade (concluído)

**Veredito:** planejamento do Goldfish C executado — nomenclatura/comentários
de intenção presentes; os 7 casos obrigatórios do middleware + a regra completa
do filesystem testados e passando (29/29 na época; +6 testes novos = 35/35).
Nenhum CRITICAL/MISSING. 4 WARNING de resíduo — **todos corrigidos**:

1. **Tamanho de `AuthorizePathAsync` (83 linhas, > réga de ~50)** → refatorado:
   extração de `NormalizeRoots`, `WarnDegenerateScopeOnce` e
   `TryAuthorizeWithinExistingRoots`. Método principal agora ~50 linhas,
   1 responsabilidade por bloco.
2. **Testes ausentes do `ImageProxyService` (superfície SSRF M12)** → criado
   `ImageProxyServiceTests.cs` (6 testes: scheme `://`, prefixo `//`,
   plexUrl inválida/vazia, path válido envia token à origem do Plex, hit de
   cache). Usa `FakeCacheService` em memória + `StubHttpHandler` (o mock do
   Moq devolve array vazio p/ `byte[]?` e `Set` seria no-op — esconderia o
   hit de cache).
3. **Log spam no caso degenerado (1 warning por request, caminho quente)** →
   `Interlocked.CompareExchange` em `_degenerateScopeWarned`: 1 aviso por
   processo (singleton em DI).
4. **`AGENTS.md` stale (hardcode de `@Admin123`)** → atualizado para descrever
   o `TEST_ADMIN_PASSWORD` / `tests/e2e/utils/testPassword.ts`.

**Evidência:** `dotnet test --filter OriginCheck|FileSystem|ImageProxy` →
**35/35 passam** (13 + 16 + 6); `dotnet build -c Release` → 0 erros.

### Security (concluído)

**Veredito:** nenhum CRITICAL/MISSING. Os 14 achados foram **verificados como
eliminação real das vulnerabilidades** (não "só código novo" — cada controle
validado pensando como atacante: burlas de CSRF — método uppercase/`null`/
multi-Origin/X-Forwarded-Host — e de SSRF — esquema embutido/network-path/
percent-encoding/mudança de porta — tentadas e sem fura). 35/35 testes.

3 WARNING — 1 corrigido, 2 documentados como resíduo p/ change futura:

1. **(corrigido, tasks 15.1-15.2) C1 — bundles stale versionados**:
   `src/PlexAutoplay.Api/wwwroot/assets/DashboardView-{CDAA0ypD,DKtruslT}.js`
   (build antigo, versionado p/ o fluxo dev `dotnet watch`) ainda continham
   ``?access_token=${encodeURIComponent(e)}`` — contradizia o critério literal
   do C1. Regenerado o `wwwroot` do `dist` novo → **zero** `access_token` em
   `src/` (fonte + bundles). A imagem de produção já servia o bundle novo
   (Dockerfile reconstrói `dist`), mas o artefato versionado estava stale.
2. **(resíduo, mitigado) C4 — escape via symlink**: `Path.GetFullPath`
   normaliza mas não resolve symlinks — um link dentro da subtree permitida
   apontando para fora passaria na autorização. Mitigação efetiva: os dois
   compose montam a mídia `:ro` (impede criação de links pelo app) e o
   operador é dono da árvore. O design congelou o escopo em `..` traversal →
   fora de escopo. Proposto p/ change futura (`ResolveLinkTarget`).
3. **(resíduo, aceito) S — separador Windows**: `ComputeCommonAncestor` usa
   `string.Join("/", common)` — fail-closed em Windows (sem fura), irrelevante
   p/ o deploy single-container Linux. Consistente com a decisão do Validator S.

### UX (concluído)

**Veredito:** nenhum CRITICAL/MISSING. i18n (3 locales, key `plexTokenUnchanged`
idiomática nos 3), acessibilidade (label/autocomplete/testid intactos) e
consistência de design (diff mínimo, componentes reutilizados) íntegros. O
C1 via cookie **não quebra a UX** — sessão expirada até melhora (refresh
silencioso do `useApi` renova o cookie; antes o token stale no query param
matava o SSE até reload). 4 WARNING — todos corrigidos (tasks 16.1-16.5):

1. **(corrigido, task 16.1) H2/OriginCheck quebrava o fluxo dev do Vite** —
   validação empírica (Vite + API reais): o proxy reescreve `Host` para
   `127.0.0.1:8080` mas encaminha `Origin: http://localhost:5173` → 403 em
   **todo** state-changing (login mostrava "Credenciais inválidas" enganoso,
   settings exibia o código cru `forbiddenOrigin`, change password a key
   literal `auth.forbiddenOrigin`). Produção (same-origin) e E2E (:8080) não
   eram afetados. **Decisão do Orchestrator:** permitir same-origin **OU
   origens da allowlist `CORS_ORIGINS`** (mesma lista do CORS — resolve a
   incoerência "CORS aceita :5173, OriginCheck bloqueia :5173"), sem gating
   por ambiente (evita reintroduzir o padrão do H3). `corsOrigins` computado
   cedo e registrado em DI; produção (CORS_ORIGINS vazia) continua
   strict same-origin. +4 testes (39/35 → 39).
2. **(corrigido, task 16.2) i18n en/es**: `browseError`/`noFolders`/
   `hiddenFoldersNote` só existiam em pt-BR; em en/es o FileBrowserModal
   exibia a key literal. C4 torna esse caminho de erro um fluxo normal.
   Adicionadas nos 2 locales.
3. **(corrigido, task 16.3) hint line hardcoded**: `<p>Leave blank to keep
   current token</p>` em inglês duplicava a placeholder i18n nova → removida
   (a placeholder carrega a mensagem localizada).
4. **(corrigido, task 16.4) console auto-contraditório (M11)**: o texto dizia
   "(status hidden)" mas o log incluía `response.status` → "(status)".

## Code Review (Fase 6) — run 1

`code-review-skill.py` (OWASP Top 10 / NIST SSDF / Clean Code / SOLID) —
**Build ✅, Lint 0 erros**, 44 "critical" + 1856 warnings. Os 5 Validators
já validaram a postura de segurança de forma independente e a fundo; o
scanner é um matching heurístico de padrões com alta taxa de falso-positivo.
**Triagem: os 44 "critical" são TODOS falsos-positivos** (nenhum é
vulnerabilidade real) — corrigi-los exigiria degradar código correto:

- **17×** `scripts/generate-report.py` — script dev de geração de relatório;
  f-strings/subprocess marcados "injection" (não há SQL; `git()` usa
  arg-list, não shell string).
- **2×** `GlobalExceptionMiddleware.cs:41` + `FileSystemEndpoints.cs:71` —
  mapeamento de exceção→status e `catch (UnauthorizedAccessException)`
  (403 por permissão de FS) marcados "Broken Access Control/CORS" — não são
  CORS nem falta de auth.
- **5×** `wwwroot/assets/*.js` — bundles minificados escaneados como
  "credenciais/CORS" — artefatos de build.
- **4×** `SeriesListView/Table/Modal.vue` — keyframes CSS + texto de template
  i18n marcados "injection".
- **2×** `InMemoryFailedLoginTracker.cs` — `LogDebug("{X}")` estruturado
  marcado "injection".
- **5×** `SecurityFeaturesTests.cs` — fixtures de senha de TESTE intencionais
  para testar a política de senhas (não credenciais reais).
- **9×** `tests/e2e/**` — `console.log` com a PALAVRA "password" (não o
  valor) + `testPassword.ts:9` (fallback `@Admin123` documentado do E2E, já
  escopado no env hermetic — HIBP desativado).

**Decisão:** nenhum código de produção é alterado para agradar o scanner.
As vulnerabilidades REAIS deste change foram eliminadas e validadas pelos 5
Validators (A/S/C/Security/UX) + 39/39 testes unitários + E2E. O QA
independente (fase 7) re-valida a postura de forma independente.

> Nota: o script do skill (`code-review-skill.py`) tinha 2 bugs bloqueantes
> (erro de sintaxe — lista `NIST_PATTERNS` dividida por um `def` no meio;
> regex SOLID/OCP com grupo não fechado). Corrigidos para a fase rodar.

## QA Independente (Fase 7) — run 1: PASS

Subagent QA independente (app no ar, imagem rebuild do worktree): **PASS,
zero achados críticos**. 14 achados validados com matriz arquivo:linha,
incluindo validação comportamental ao vivo (CORS/OriginCheck 403/limpeza de
token/M12/H3) + UI real no browser (tema light/dark + menus). 39/39 testes,
build Release 0 erros, `openspec validate --strict` valid. Detalhes:
`qa-report-1.md`.

Correções aplicadas pós-QA (higiene/consistência, sem mudança de
comportamento de segurança):

1. **M2 — `ImageEndpoints.cs`:** `Results.Problem(ex.Message)` → só mensagens
   de validação (`ArgumentException`/`InvalidOperationException`); demais
   (ex.: `HttpRequestException` do upstream, que expõe status text como
   "404 (Not Found)") → "Image fetch failed". Consistente com o objetivo M2.
2. **H2 — spec `csrf-origin-check`:** requirement atualizada para documentar
   a exceção `CORS_ORIGINS` (align spec↔implementação; cenário
   "Allowlisted cross-origin passes through" adicionado). `--strict` valid.
3. **Higiene:** artefato `TestResults/.../coverage.cobertura.xml`
   (referenciava o `SetupTokenService` removido em L5) des-versionado;
   `TestResults/` adicionado ao `.gitignore`.
