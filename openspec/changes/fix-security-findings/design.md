# Design: Correções de Segurança

## Visão geral

Correções focadas, sem mudança de arquitetura. Cada correção é isolada e
independente. Nenhuma mudança de contrato de API — apenas novos headers de
resposta, novos env vars opcionais e validação adicional.

## 1. C4 — FileSystemEndpoints: restrição a media roots

**Arquivo:** `src/PlexAutoplay.Api/Endpoints/FileSystemEndpoints.cs`

- Injetar `IFileSystemAuthorizationService` (já registrado em DI,
  `ServiceCollectionExtensions.cs:257`).
- Após `Path.GetFullPath(requested)`, chamar
  `await fileSystemAuth.AuthorizePathAsync(full)`.
- Se `result.MediaRootsNotConfigured` → `409 Conflict` com
  `{ errors: ["mediaRootsNotConfigured"] }` (frontend já trata esse erro
  pattern em outros endpoints).
- Se `!result.IsAllowed` → `403 Forbidden` com
  `{ errors: ["pathNotAllowed"] }`.
- Se `result.IsAllowed` → usar `result.NormalizedPath` como `full`.

**Contracto de erro:** os erros seguem o pattern `{ errors: string[] }` já
usado na API (consistentes com `pathNotAbsolute`).

### 1.1 Escopo de browse: ancestral comum dos roots (correção do loop de fix)

**Problema (regressão funcional identificada na fase de validação E2E):**
restringir estritamente aos roots existentes quebra o seletor de mídia da UI
(`FileBrowserModal.vue`, `initialPath` default `/`): o usuário não consegue
navegar para **adicionar um root novo** fora dos já configurados
(o path `/` e qualquer sibling recebem 403) — problema do ovo e da galinha.

**Regra corrigida (em `FileSystemAuthorizationService.AuthorizePathAsync`):**
- **Base de browse = ancestral comum mais profundo dos media roots
  normalizados** (comparação por segmentos, case-insensitive):
  - roots `[/media/Animes, /media/Filmes]` → base `/media` → listing
    permitido em `/media`, `/media/*` e abaixo (permite descobrir e
    adicionar siblings como `/media/Downloads`).
  - root único `[/media]` → base `/media` → listing permitido em
    `/media` e abaixo.
  - roots disjuntos `[/mnt/a, /opt/b]` → ancestral comum `/` → caso
    degenerado: **não** permite listing livre; restringe apenas aos
    roots existentes (comportamento estrito) + `Log.Warning` indicando
    que o seletor fica limitado (root novo deve ser digitado no input).
- Prefix match com separador: `normalizedPath == base` OU
  `StartsWith(base + '/')` — evita o armadilha de prefixo
  (`/mediaX` ≠ dentro de `/media`).
- Traversal `..` é neutralizado porque `Path.GetFullPath` normaliza antes
  da checagem.

**Racional:** o endpoint só lista diretórios (nunca lê conteúdo). Expor a
lista da árvore de mídia (que o operador já montou e já possui) é
necessário ao seletor de roots; expor `/etc`, `/app` etc. não é.

## 2. H1 — CORS restrito por origem

**Arquivo:** `src/PlexAutoplay.Api/Program.cs`

- Ler env `CORS_ORIGINS` (comma-separated) — já presente no
  `infra/docker-compose.yml:18` com default
  `http://localhost:8080,http://localhost:5173`.
- Substituir:
  ```csharp
  app.UseCors(policy => policy
      .SetIsOriginAllowed(_ => true)
      .AllowAnyHeader()
      .AllowAnyMethod()
      .AllowCredentials());
  ```
  por:
  ```csharp
  var corsOrigins = Environment.GetEnvironmentVariable("CORS_ORIGINS")?
      .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
      ?? Array.Empty<string>();

  app.UseCors(policy => {
      if (corsOrigins.Length > 0)
      {
          policy.WithOrigins(corsOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
      }
      // Sem CORS_ORIGINS: same-origin apenas (SPA servida pelo próprio Kestrel).
      // Requests same-origin não passam pelo CORS; cross-origin sem AllowOrigins
      // é bloqueado pelo browser.
  });
  ```
- **Comportamento:** sem a var → zero CORS (same-origin apenas, o caso de uso
  normal — SPA e API no mesmo container). Com a var → origens listadas.

## 3. H2 — OriginCheckMiddleware (defesa CSRF)

**Novo arquivo:** `src/PlexAutoplay.Api/Middleware/OriginCheckMiddleware.cs`

```csharp
public class OriginCheckMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ISecurityEventLogger _securityEventLogger;

    // HttpMethods.Post etc. são strings LOWERCASE; Request.Method chega
    // UPPERCASE. Comparação SEMPRE case-insensitive.
    private static readonly string[] StateChangingMethods =
        [HttpMethods.Post, HttpMethods.Put, HttpMethods.Delete, HttpMethods.Patch];

    public OriginCheckMiddleware(RequestDelegate next, ISecurityEventLogger securityEventLogger)
    {
        _next = next;
        _securityEventLogger = securityEventLogger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? "";
        var isApi = path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase);
        var isStateChanging = StateChangingMethods.Contains(
            context.Request.Method, StringComparer.OrdinalIgnoreCase);

        if (isApi && isStateChanging)
        {
            var origin = context.Request.Headers.Origin.ToString();
            if (!string.IsNullOrEmpty(origin))
            {
                // Fail-closed: Origin presente mas inválido ("null" = origem
                // opaca de iframe sandboxed, ou malformed) → bloquear.
                if (!Uri.TryCreate(origin, UriKind.Absolute, out var originUri))
                {
                    await LogAndBlockAsync(context, origin, "invalid_origin");
                    return;
                }

                // Origin válida: deve ser same-origin (scheme+host+porta iguais)
                var requestAuthority = $"{context.Request.Scheme}://{context.Request.Host}";
                if (!string.Equals(originUri.GetLeftPart(UriPartial.Authority).ToLowerInvariant(),
                                    requestAuthority.ToLowerInvariant(),
                                    StringComparison.Ordinal))
                {
                    await LogAndBlockAsync(context, origin, "origin_mismatch");
                    return;
                }
            }
            // Sem Origin (curl, Playwright, apps nativos): permite —
            // navegadores SEMPRE enviam Origin em XHR/fetch (mesmo same-origin).
            // Ausência de Origin ⇒ não-navegador.
        }
        await _next(context);
    }

    private async Task LogAndBlockAsync(HttpContext context, string origin, string reason)
    {
        await _securityEventLogger.LogAsync(new SecurityEvent
        {
            EventType = "security.csrf.origin_rejected",
            UserId = "anonymous",
            IpAddress = context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            CorrelationId = context.Items["X-Correlation-ID"]?.ToString() ?? "unknown",
            Outcome = "blocked",
            Details = new Dictionary<string, object?>
            {
                ["origin"] = origin,
                ["path"] = context.Request.Path.Value,
                ["reason"] = reason,
            },
            Timestamp = DateTime.UtcNow
        });

        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new { errors = new[] { "forbiddenOrigin" } });
    }
}
```

- **Posição no pipeline: ANTES de `JwtAuthenticationMiddleware`** — login
  (`POST /api/auth/login`) é o alvo clássico de CSRF e precisa de cobertura.
  O middleware não depende de autenticação.
- 403 responde JSON `{ errors: ["forbiddenOrigin"] }` — contrato consistente
  com o resto da API.
- Injetar `ISecurityEventLogger` (já registrado em DI,
  `ServiceCollectionExtensions.cs:256`).
- **Justificativa do design:** SameSite=Lax/Strict nos cookies já mitiga CSRF
  em navegadores modernos (cookies não vão em POST cross-site). Este
  middleware adiciona uma camada explícita e barata: qualquer browser que
  envie `Origin` foraneia (ou opaca/inválida) num request state-changing é
  bloqueado com fail-closed. Apps non-browser (E2E Playwright sem Origin,
  curl) continuam funcionando.

## 4. H3 + M4 — Rate limiting env-gated + remover debug logging

**Arquivo:** `src/PlexAutoplay.Api/Program.cs`

- Remover os dois `Console.WriteLine` (linhas 114, 118, 124).
- Nova lógica:
  ```csharp
  var disableRateLimiting = Environment.GetEnvironmentVariable("DISABLE_RATE_LIMITING") == "true";
  var isProduction = app.Environment.IsProduction();

  if (disableRateLimiting && isProduction)
  {
      Log.Fatal("DISABLE_RATE_LIMITING=true é ignorado em Production. Rate limiting permanece ATIVO.");
  }

  if (!disableRateLimiting || isProduction)
  {
      Log.Information("Rate limiting: ENABLED");
      app.UseMiddleware<RateLimitingMiddleware>();
  }
  else
  {
      Log.Warning("Rate limiting: DISABLED (não-Production)");
  }
  ```

- **Impacto no ambiente de teste (identificado na validação E2E):** o
  `docker-compose.test.yml` não declarava `ASPNETCORE_ENVIRONMENT` (default
  do Kestrel = Production) — antes da correção, `DISABLE_RATE_LIMITING=true`
  era respeitado em qualquer ambiente; agora o compose de teste declara
  `ASPNETCORE_ENVIRONMENT=Development` para manter o rate limiting desligado
  na suíte (determinismo E2E).

## 5. H6 — Plex token: limpar após save

**Arquivo:** `src/PlexAutoplay.Web/src/views/SettingsView.vue`

- O campo `plexToken` precisa ser reativo (input binding) — não pode sair do
  estado. Correção: após `saveSettings()` com `response.ok`, fazer
  `settings.value.plexToken = ''` — o token já foi persistido no backend;
  não precisa permanecer em memória (nem no input) após o save.
- O input já tem placeholder indicando que campo vazio = token atual
  mantido (verificar template — se não houver placeholder adequado, adicionar
  via i18n key `settings.plexTokenUnchanged`).

## 6. M2 — Sanitização de exception messages

**Arquivo:** `src/PlexAutoplay.Api/Middleware/GlobalExceptionMiddleware.cs`

```csharp
ArgumentException => (HttpStatusCode.BadRequest, exception.Message),   // mantém: validação de input, message escrita pelo dev
InvalidOperationException => (HttpStatusCode.Conflict, "Operation conflict"),  // genérico
```

## 7. M5 — HSTS

**Arquivo:** `src/PlexAutoplay.Api/Program.cs` (bloco `UseSecurityHeaders`)

```csharp
policies.AddStrictTransportSecurity(maxAge: 31536000, includeSubDomains: true, preload: false);
```

(NetEscapades.AspNetCore.SecurityHeaders já tem o policy builder `AddStrictTransportSecurity`.)

## 8. M8 — JWT clock skew

**Arquivo:** `src/PlexAutoplay.Infrastructure/Auth/JwtTokenService.cs:84`

```csharp
ClockSkew = TimeSpan.FromSeconds(30)  // era TimeSpan.Zero
```

## 9. M10 — `infra/.env.example`

**Novo arquivo:** `infra/.env.example`

Documentar todas as vars de `infra/docker-compose.yml` + `Program.cs`:
- `PLEX_URL`, `PLEX_TOKEN`, `MEDIA_ROOTS` (bootstrap)
- `WEB_PORT`, `IMAGE_NAME`, `MEDIA_HOST_PATH`
- `CORS_ORIGINS`, `CSP_ALLOWED_CONNECT_HOSTS`
- `REDIS_PASSWORD` (obrigatório no compose.ghcr)
- `LOG_LEVEL`, `PASSWORD_RESET`, `USE_WEBSOCKET_SYNC`, `WEBSOCKET_SYNC_MAX_DELTA_AGE_MINUTES`
- Sem valores reais — só placeholders.

## 10. M11 — console.error sem body de auth

**Arquivos:** `src/PlexAutoplay.Web/src/stores/auth.ts`, `src/PlexAutoplay.Web/src/composables/useApi.ts`

- Todas as chamadas `console.error('[login]...', responseText)` /
  `console.error('[setup]...', errBody)` / `console.error('[checkAuth]...', responseText)`
  → logar apenas `response.status` (e o tipo de erro), nunca o body.
- `useApi.ts` já não loga body (verificar); `auth.ts` tem 4+ ocorrências.

## 11. M12 — ImageProxyService URL segura

**Arquivo:** `src/PlexAutoplay.Infrastructure/PlexProxy/ImageProxyService.cs`

```csharp
public async Task<byte[]> GetImageAsync(string imagePath)
{
    // 1. Rejeitar scheme ou path absoluto que escape do plexUrl
    if (imagePath.Contains("://") || imagePath.StartsWith("//"))
    {
        throw new ArgumentException("Invalid image path");
    }

    var settings = await _settings.GetAsync();
    var plexUrl = settings.PlexUrl.TrimEnd('/');

    // 2. Construir com Uri (não concatenação) — Uri normaliza e valida
    if (!Uri.TryCreate(plexUrl, UriKind.Absolute, out var baseUri))
        throw new InvalidOperationException("Invalid Plex URL configured");
    if (!Uri.TryCreate(baseUri, imagePath, out var targetUri))
        throw new ArgumentException("Invalid image path");

    // 3. Host/scheme do target deve ser o mesmo do plexUrl
    if (targetUri.Host != baseUri.Host || targetUri.Scheme != baseUri.Scheme)
        throw new ArgumentException("Image path escapes Plex origin");
    ...
}
```

- `ArgumentException` já é tratado pelo `GlobalExceptionMiddleware` → 400.
- Cache key usa o path já validado.

## 12. L3 — CSP connect-src restrito

**Arquivo:** `src/PlexAutoplay.Api/Middleware/CspMiddleware.cs:125`

```csharp
// Antes:
"connect-src 'self' https:",
// Depois:
"connect-src 'self'",
```

O request host já é adicionado dinamicamente (linhas 174-194) e
`CSP_ALLOWED_CONNECT_HOSTS` env var continua disponível (Program.cs:136-142)
para casos de WebSocket sync cross-origin.

## 13. L5 — Remover SETUP_TOKEN (dead code / backdoor)

**Arquivos:** `src/PlexAutoplay.Infrastructure/Auth/SetupTokenService.cs`,
`src/PlexAutoplay.Application/ISetupTokenValidator.cs`

- - **Ação:** remover ambos os arquivos (backdoor eliminada; se um dia for
  necessário, o git histórico preserva a implementação).
- **Pré-condição obrigatória (tarefa 5.3a):** confirmar com grep real que
  (a) nenhum arquivo `.cs` referencia `SetupTokenService`/`ISetupTokenValidator`
  além da própria implementação, e (b) nenhum registro em DI existe
  (`ServiceCollectionExtensions.cs`). Se houver consumo → parar e reavaliar,
  não remover cegamente.

## 14. C1 — Token fora da URL (frontend)

**Arquivo:** `src/PlexAutoplay.Web/src/views/DashboardView.vue`

- **SSE (linha 101-105):**
  ```ts
  function setupEventSource() {
    const apiBase = import.meta.env.VITE_API_BASE_URL || ''
    // Autenticação via cookie HttpOnly auth_token (setado no login).
    // EventSource não suporta headers; withCredentials garante o cookie
    // mesmo em deploy cross-origin.
    eventSource = new EventSource(`${apiBase}/api/sessions/stream`, { withCredentials: true })
  ```
- **Polling (linha 137-150):**
  ```ts
  async function pollJob(jobId: string) {
    const apiBase = import.meta.env.VITE_API_BASE_URL || ''
    return new Promise<void>((resolve) => {
      syncPollInterval = setInterval(async () => {
        ...
        const res = await fetch(`${apiBase}/api/sync/jobs/${jobId}`, { credentials: 'include' })
  ```
  (sem `access_token` no query; cookie HttpOnly é enviado automaticamente
  same-origin; `credentials: 'include'` cobre cross-origin).

- **Backend (sem mudança):** `JwtAuthenticationMiddleware` já aceita o cookie
  `auth_token` (linha 88-99). **Verificado por grep:** `access_token` não
  aparece em nenhum arquivo do backend — o query param era redundância pura
  do lado cliente (nada no servidor o lia).

- **Modelo de autenticação suportado: same-origin** (SPA servida pelo próprio
  Kestrel — o caso de uso normal, single container). Same-origin, o cookie
  `auth_token` (HttpOnly) é enviado automaticamente pelo browser, independente
  de `credentials`. `withCredentials: true` / `credentials: 'include'` são
  apólice para deploy cross-origin — nesse cenário seria necessário também
  `SameSite=None; Secure` + HTTPS, que o app NÃO configura (e não vai
  configurar nesse change). Deploy cross-origin fica fora de suporte.

## 15. C2 — Senha de teste via env var (E2E)

**Novo arquivo:** `tests/e2e/utils/testPassword.ts`

```ts
/**
 * Senha de teste do admin. Definir TEST_ADMIN_PASSWORD no ambiente para
 * sobrescrever. O fallback deve corresponder à senha com a qual o app é
 * inicializado (PASSWORD_RESET=true re-abre o setup).
 */
export const TEST_PASSWORD = process.env.TEST_ADMIN_PASSWORD ?? '@Admin123';
```

- Atualizar os 7 arquivos para importar `TEST_PASSWORD`:
  - `global-setup.ts` (3 ocorrências)
  - `tests/auth.spec.ts` (`const TEST_PASSWORD = '@Admin123'` → import)
  - `tests/settings.spec.ts` (1 ocorrência)
  - `page-objects/SetupPage.ts` (default param)
  - `page-objects/LoginPage.ts` (default param)
  - `utils/auth.ts` (`DEFAULT_PASSWORD`)

## 16. C3 — Redis sem senha default

**Arquivo:** `docker-compose.ghcr.yml`

```yaml
command: redis-server --requirepass ${REDIS_PASSWORD:?REDIS_PASSWORD é obrigatório} --maxmemory 128mb --maxmemory-policy allkeys-lru
healthcheck:
  test: ["CMD", "redis-cli", "-a", "${REDIS_PASSWORD}", "ping"]
```

- **Syntax `:?`** (não `${VAR}` simples): sem a var, o compose FALHA com erro
  claro no parse. Com `${VAR}` simples, var ausente vira string vazia e
  `redis-server --requirepass --maxmemory ...` consome o próximo flag como
  senha — fail silencioso perigoso.
- Documentado em `infra/.env.example`.
- `REDIS_CONNECTION_STRING` da plex-autoplay:
  `redis://:${REDIS_PASSWORD:?REDIS_PASSWORD é obrigatório}@redis:6379`.

## Testes

- **OriginCheckMiddleware — testes unitários OBRIGATÓRIOS** (o novo middleware
  é a maior superfície de comportamento novo do change; "passar nos E2E" não
  exercita o caminho de bloqueio):
  - `POST /api/*` + `Origin` foraneia → 403 + JSON `errors: ["forbiddenOrigin"]` + evento logado
  - `POST /api/*` + `Origin` malformado (`"null"`, `"not a uri"`) → 403 (fail-closed, não 500)
  - `POST /api/*` + `Origin` same-origin (mesmo scheme+host+porta) → 200 (pass-through)
  - `POST /api/*` sem `Origin` → pass-through (não-navegador)
  - `GET /api/*` + `Origin` foraneia → pass-through (só state-changing valida)
  - `PATCH /api/*` + `Origin` foraneia → 403 (PATCH coberto)
  - Método case-insensitivity: `POST` (uppercase, como chega do Kestrel) → bloqueado
- **Backend:** os endpoints afetados já têm testes E2E (auth, settings,
  filesystem). O middleware deve passar nos E2E existentes (Playwright não
  envia `Origin` em requests same-origin via API client — se enviar, é
  same-origin e passa).
- **Frontend:** `pnpm build` (typecheck) + vitest.
- **E2E:** `npx playwright test` (autenticação continua via cookie).
- **Build:** `dotnet build` + `dotnet test`.

### Ambiente E2E hermetic (`docker-compose.test.yml`)

Identificado na validação (a suíte falhava de forma errática): o E2E precisa
rodar sem dependências externas não controladas:

- `ASPNETCORE_ENVIRONMENT=Development` — com a correção H3,
  `DISABLE_RATE_LIMITING` só é respeitado fora de Production (o default do
  Kestrel é Production).
- `DISABLE_RATE_LIMITING=true` — tráfego intenso da suíte (SSE, polling,
  reloads) excederia o rate limit e derrubaria logins com 429.
- `PASSWORDPOLICY__ENABLEBREACHCHECK=false` — a suíte restaura a senha de
  teste `@Admin123` (AUTH-04/SET-04); ela é breached na API
  pwnedpasswords.com, e com o check ativo (default em produção) a
  restauração recebe 400 `breached_password` → senha fica no valor
  temporário → todos os logins seguintes falham. Com a HIBP às vezes
  inacessível (fail-open do client), a suíte passava/falhava ao acaso —
  hermeticity elimina isso. A proteção permanece ativa em produção.
- `PASSWORDPOLICY__HISTORYCOUNT=0` — a suíte restaura `@Admin123` duas
  vezes (AUTH-04 e SET-04); com `HistoryCount=5` (default) o segundo
  restore sempre cai no "last 5" e recebe 400 `password_reused` — o app
  é single-admin, sem como isolar o estado entre os specs. Estrutural:
  com history ativo a suíte inteira nunca passa. Produção inalterada.

## Riscos e mitigação

| Risco | Mitigação |
|---|---|
| OriginCheckMiddleware bloqueia E2E ou clientes legítimos | Só bloqueia com `Origin` foraneia presente. Playwright/curl não enviam Origin em same-origin. Se bloquear, o log `security.csrf.origin_mismatch` identifica a origem. |
| CORS restrito quebra dev (Vite :5173) | Default do compose já lista `http://localhost:5173`. Em dev local sem compose, definir `CORS_ORIGINS` no `.env`. |
| Redis sem default quebra deploys existentes | Breaking change documentado em `.env.example` + mensagem de erro clara do compose. |
| Polling/SSE sem token quebra sessão expirada | O cookie access_token expira em 15min; useApi faz refresh silencioso que renova o cookie. SSE connection já estabelecida continua (auth no connect). Polling same-origin envia cookie renovado. |
