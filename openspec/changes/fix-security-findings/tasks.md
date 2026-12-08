# Tasks: Correções de Segurança (OWASP Top 10)

## Tarefa 1: Backend — C4 FileSystemEndpoints restrito a media roots

- [ ] 1.1 `src/PlexAutoplay.Api/Endpoints/FileSystemEndpoints.cs`: injetar `IFileSystemAuthorizationService`, chamar `AuthorizePathAsync(full)` após `Path.GetFullPath`
- [ ] 1.2 Tratar `MediaRootsNotConfigured` → 409 `{ errors: ["mediaRootsNotConfigured"] }`
- [ ] 1.3 Tratar `!IsAllowed` → 403 `{ errors: ["pathNotAllowed"] }`; usar `NormalizedPath` quando permitido
- [ ] 1.4 Verificar se existe suporte a `access_token` em query string no backend (grep) e remover se houver
- [ ] 1.5 Build: `dotnet build PlexAutoplay.slnx`

## Tarefa 2: Backend — H1 CORS restrito + H3 rate-limit env-gated + M4 debug logging

- [ ] 2.1 `Program.cs`: substituir `SetIsOriginAllowed(_ => true)` por `WithOrigins` lido de `CORS_ORIGINS` env (comma-separated); sem a var → zero CORS
- [ ] 2.2 `Program.cs`: `DISABLE_RATE_LIMITING=true` ignorado quando `IsProduction()` (log Fatal); sem `Console.WriteLine` de debug
- [ ] 2.3 Build: `dotnet build PlexAutoplay.slnx`

## Tarefa 3: Backend — H2 OriginCheckMiddleware (defesa CSRF)

- [ ] 3.1 Criar `src/PlexAutoplay.Api/Middleware/OriginCheckMiddleware.cs` conforme design §3: comparação de método case-insensitive (`StringComparer.OrdinalIgnoreCase`), `Uri.TryCreate` com fail-closed 403 para Origin inválido/`"null"`, resposta JSON `{ errors: ["forbiddenOrigin"] }`, log `security.csrf.origin_rejected`
- [ ] 3.2 Registrar no pipeline em `Program.cs` **ANTES** de `JwtAuthenticationMiddleware` (login precisa de cobertura CSRF)
- [ ] 3.3 Criar testes unitários do middleware (caminhos: foraneia → 403, malformada → 403, same-origin → pass, sem Origin → pass, GET foraneia → pass, PATCH foraneia → 403, POST uppercase → bloqueia)
- [ ] 3.4 Build: `dotnet build PlexAutoplay.slnx` + `dotnet test` (testes novos passam)

## Tarefa 4: Backend — M2/M5/M8 hardening

- [ ] 4.1 `GlobalExceptionMiddleware.cs`: `InvalidOperationException` → mensagem genérica `"Operation conflict"`
- [ ] 4.2 `Program.cs`: adicionar HSTS (`Strict-Transport-Security: max-age=31536000; includeSubDomains`) via `AddStrictTransportSecurity`
- [ ] 4.3 `JwtTokenService.cs`: `ClockSkew = TimeSpan.FromSeconds(30)`
- [ ] 4.4 Build: `dotnet build PlexAutoplay.slnx`

## Tarefa 5: Backend — M12 ImageProxyService URL segura + L3 CSP + L5 SETUP_TOKEN

- [ ] 5.1 `ImageProxyService.cs`: rejeitar `://` e `//` em `imagePath`; construir com `Uri.TryCreate(baseUri, path)`; validar host/scheme = plexUrl
- [ ] 5.2 `CspMiddleware.cs`: `connect-src 'self'` (remover `https:` global)
- [ ] 5.3a VERIFICAR com grep que `SetupTokenService`/`ISetupTokenValidator` não têm consumidores nem registro em DI (se houver consumo → parar e reportar)
- [ ] 5.3b Remover dead code `SetupTokenService.cs` + `ISetupTokenValidator.cs` (backdoor SETUP_TOKEN sem consumidores)
- [ ] 5.4 Build: `dotnet build PlexAutoplay.slnx`

## Tarefa 6: Frontend — C1 token fora da URL

- [ ] 6.1 `DashboardView.vue` `setupEventSource()`: remover query param `access_token`; `new EventSource(url, { withCredentials: true })`
- [ ] 6.2 `DashboardView.vue` `pollJob()`: remover query param `access_token`; `fetch(url, { credentials: 'include' })`
- [ ] 6.3 Build: `cd src/PlexAutoplay.Web && pnpm run build`

## Tarefa 7: Frontend — H6 plex token + M11 console.error

- [ ] 7.1 `SettingsView.vue` `saveSettings()`: após success, `settings.value.plexToken = ''` (token persistido no backend; não manter em memória/input)
- [ ] 7.2 `auth.ts`: `console.error` de endpoints de auth loga apenas status code, nunca body
- [ ] 7.3 Build: `cd src/PlexAutoplay.Web && pnpm run build`

## Tarefa 8: E2E — C2 senha via env var

- [ ] 8.1 Criar `tests/e2e/utils/testPassword.ts` exportando `TEST_PASSWORD` (`process.env.TEST_ADMIN_PASSWORD?.trim() || fallback`) — `||` captura env vazia; fallback é decisão residual documentada (app stateful exige senha conhecida entre runs; DB de teste é descartável)
- [ ] 8.2 Atualizar `global-setup.ts` (3x), `tests/auth.spec.ts`, `tests/settings.spec.ts`, `page-objects/SetupPage.ts`, `page-objects/LoginPage.ts`, `utils/auth.ts` para usar `TEST_PASSWORD`
- [ ] 8.3 Verificar nenhum `@Admin123` hardcoded restante (grep)

## Tarefa 9: Infra — C3 Redis sem default + M10 .env.example

- [ ] 9.1 `docker-compose.ghcr.yml`: trocar `${REDIS_PASSWORD:-default}` por `${REDIS_PASSWORD:?REDIS_PASSWORD é obrigatório}` (command + connection string; healthcheck pode manter `${REDIS_PASSWORD}`) — syntax `:?` faz o compose falhar no parse se a var estiver ausente
- [ ] 9.2 Criar `infra/.env.example` documentando todas as vars (sem valores reais)
- [ ] 9.3 Validar YAML: `docker compose -f infra/docker-compose.ghcr.yml config` (com `REDIS_PASSWORD` set) — se docker indisponível, `actionlint`/`yq`

## Tarefa 10: Validação final

- [ ] 10.1 `dotnet build PlexAutoplay.slnx -c Release`
- [ ] 10.2 `cd src/PlexAutoplay.Web && pnpm run build && pnpm test`
- [ ] 10.3 `./scripts/build.sh` (build + deploy da imagem)
- [ ] 10.4 E2E: `cd tests/e2e && npx playwright test` (com app rodando em :8080)
