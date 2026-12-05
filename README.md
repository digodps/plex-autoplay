# Plex‑Autoplay  <img src="https://img.shields.io/badge/Plex%20Autoplay-100%25%20Free-%23E5A00D?style=for-the-badge&logo=plex" alt="Plex Autoplay badge">

> **Dashboard web para gerenciar marcadores de intro/créditos no Plex** – detecção automática via **ffmpeg** (capítulos + análise de silêncio), armazenamento em `SQLite` e **auto‑skip server‑side** embutido que envia comandos de *seek* aos players compatíveis via **API oficial do Plex**.

---

## 🎯  Visão geral

| Funcionalidade | Status |
|----------------|--------|
| **Descoberta de bibliotecas** | ✅ Consulta `GET /library/sections` no Plex e apresenta cards com capa, título e contagem de séries. |
| **Detecção automática de marcadores** | ✅ `ffmpeg` lê capítulos do arquivo (intro/op/opening, credits/ed/ending) e, quando não há capítulos, faz **análise de silêncio/loudness** da trilha de áudio. |
| **Edição manual de marcadores** | ✅ UI para criar/editar/remover marcadores de intro e créditos por episódio. |
| **Sincronização assíncrona** | ✅ Fila de jobs (`POST /api/sync/run`) + sincronização periódica automática a cada `SYNC_INTERVAL_MINUTES` (padrão 5 min), com trilha de progresso (SSE) em **Trace**. |
| **Auto‑skip server‑side** | ✅ Background service consulta `/status/sessions` a cada 2 s e envia `seekTo` ao player (companion direto ou via proxy do PMS) quando o playback entra em um marcador. |
| **Monitor de sessões** | ✅ Sessões ativas em tempo real (SSE) + histórico dos últimos skips no **Dashboard**. |
| **Interface Web** | ✅ Dashboard web (Vue 3 + Tailwind): wizard de setup, auth JWT, bibliotecas, séries, marcadores, telemetria, trace e configurações. **i18n** (pt‑BR, en, es) e temas claros/escuros. |
| **Infraestrutura** | ✅ Container único (.NET 10): ASP.NET Core Minimal API + Vue SPA (build Vite/pnpm) + SQLite + `ffmpeg`. |
| **Testes E2E** | ✅ Executor de testes dentro do Docker com Playwright + Plex mockado + captura de artefatos de falha. |
| **Observabilidade** | ✅ OpenTelemetry (traces + métricas) + Serilog + correlation ID em todas as requisições. |
| **Distribuição** | ✅ Imagens Docker **multi‑arch publicadas no GHCR** (`ghcr.io/digodps/plex-autoplay`) a cada tag `v*`. |
| **Segurança Hardening** | ✅ 13 capabilities: JWT rotation (15m), refresh theft detection, password policy (HIBP), rate limiting, SSRF protection, CSP nonces, audit logging, container hardening (non-root, read-only rootfs, dropped caps). |

> ⚠️ O auto‑skip **não funciona** em clientes que a Plex deixou de expor controle remoto (ex.: Plex Web em navegador e desktop moderno ≥ 1.46.1). Ver [Limitações](#-limitações-conhecidas--clientes).

---

## 📦  Requisitos

| Item | Versão mínima |
|------|---------------|
| Docker Engine | 24.x |
| Docker Compose (plugin) | 2.x |
| Plex Media Server | qualquer versão recente, acessível pelo container |
| Conta Plex com **Owner / Admin** | – |
| Mídia legível no container | arquivos montados como volumes e informados em **Pastas onde estão seus arquivos de vídeo** (configuração `MEDIA_ROOTS`) — configure a(s) pasta(s) que contêm **diretamente** as séries/filmes (em geral, as próprias pastas das bibliotecas no Plex, ex.: `/media/series` e `/media/filmes`); layout `<pasta>/<Série>/<Temporada?>/*.mkv` (temporada opcional) — não precisa adicionar pasta por série/temporada |

---

## 🚀  Início rápido (TL;DR)

```bash
# 1️⃣  Clone o repositório
git clone https://github.com/digodps/plex-autoplay.git
cd plex-autoplay

# 2️⃣  Crie o arquivo .env com variáveis bootstrap
cp .env.example .env
# Edite .env: PLEX_URL, PLEX_TOKEN, ADMIN_PASSWORD, MEDIA_ROOTS (pastas dos seus arquivos de vídeo)
# JWT_SECRET é auto-gerado no primeiro start; porta interna é 80.

# 3️⃣  Build + up
./scripts/start.sh --detach

# 4️⃣  Acesse o dashboard
# HTTP: http://localhost:8080
# Health: http://localhost:8080/health

# 5️⃣  No wizard de setup (/setup) crie a senha admin
#     → Em ⚙ Configurações confirme URL/Token do Plex e **Pastas onde estão seus arquivos de vídeo** (as próprias pastas das bibliotecas, ex.: `/media/series` e `/media/filmes` — as séries devem estar diretamente nelas)
#     → Em ▤ Bibliotecas → séries → episódios → sincronize os marcadores
```

### Usando a imagem do GHCR (sem build local)

```bash
docker compose -f docker-compose.ghcr.yml up -d
```

> Tags `vX.Y.Z` no repositório geram automaticamente a imagem `ghcr.io/digodps/plex-autoplay:latest` (e versões pinadas) multi‑arquitetura via GitHub Actions.

---

## 🔑  Obtendo o **Plex Token** (Owner / Admin)

1. Abra o **Plex Web App** em um navegador.
2. Faça login com a conta **Owner** do servidor (ou uma conta *Admin* convidada).
3. Vá em **Configurações → Conta → Token de autenticação** (ou acesse `https://plex.tv/claim`).
4. Copie o token (`XXXXXXXXXXXXXXXXXXXX`).
5. Cole o token na página **⚙ Configurações** (o `.env` só é usado como seed no primeiro start).

> **Importante:** o token é usado para consultar bibliotecas/sessões e enviar comandos de *seek*. Tokens de contas *restritas* (Home, Managed Users) **não funcionam**.

---

## ⚙️  Configuração

Configurações operacionais são persistidas no SQLite e editadas em **⚙ Configurações**:
`PLEX_URL`, `PLEX_TOKEN`, `MEDIA_ROOTS` (pastas dos seus arquivos de vídeo) e `SYNC_INTERVAL_MINUTES`.
No primeiro start, valores existentes no ambiente são copiados para o banco;
depois disso, o banco é a fonte de verdade.

Variáveis abaixo são apenas bootstrap e continuam vindo do `.env`/ambiente:

| Variável | Descrição | Padrão |
|----------|-----------|--------|
| `ADMIN_PASSWORD` | Senha inicial do admin (usada no seed do primeiro start) | – |
| `PASSWORD_RESET` | Definida (ex: `true`), o app inicia em modo de setup permitindo redefinir a senha do admin — uso único: ao concluir, é consumida e removida do ambiente do processo (remova daqui também) | – (desabilitada) |
| `SYNC_INTERVAL_MINUTES` | Intervalo entre sincronizações automáticas (seed) | 5 |
| `CORS_ORIGINS` | Origens permitidas no CORS (separadas por vírgula) | `http://localhost:5173` |
| `ASPNETCORE_ENVIRONMENT` | Ambiente ASP.NET Core | Development |
| `LOG_LEVEL` | Nível de log (`DEBUG`, `INFO`, `WARN`, `ERROR`) | Information |
| `ALLOWED_HOSTS` | Hosts permitidos | * |
| `MARKER_INTRO_LOUDNESS_THRESHOLD_DB` | Loudness (dB) de corte para detectar intro no fallback de áudio | -20.0 |
| `MARKER_INTRO_LOW_CONFIDENCE_THRESHOLD_DB` | Loudness mínimo de confiança da intro detectada | -30.0 |
| `OTEL_EXPORTER` | Exportador de telemetria: `console` ou `otlp` | console |
| `OTEL_ENDPOINT` | Endpoint OTLP (apenas quando `OTEL_EXPORTER=otlp`) | vazio |
| `OTEL_SERVICE_NAME` | Nome do serviço para identificação nos traces/métricas | plex-autoplay |

**Já não são necessárias** (valores padrão ou auto-gerados):
- `JWT_SECRET` → gerado automaticamente no primeiro start, salvo no SQLite
- `WEB_PORT` → porta interna fixa em 80 (`ASPNETCORE_URLS=http://+:80`)
- `WS_PORT` → não existe mais: o auto‑skip usa a **API do Plex** (não há servidor WebSocket separado)
- `SQLITE_CONNECTION_STRING` → default `Data Source=/data/app.db`
- `APP_CONFIG_PATH` → default `/data/app-config.json`

Todas as variáveis são lidas exclusivamente de variáveis de ambiente. O arquivo `app-config.json` não é usado para configuração.

### 🔑 Redefinir a senha do admin

Não existe mais "esqueci a senha" na interface — a redefinição é um fluxo **de uso único** ativado por variável de ambiente:

1. Defina `PASSWORD_RESET=true` no `.env` (ou no compose/`docker run -e`) e reinicie o app.
2. O app inicia em **modo de setup**: qualquer acesso não autenticado é redirecionado para `/setup`, onde você digita a **nova senha** (a atual é substituída).
3. Ao concluir, o app faz login automático e **consome o sinal**: a variável é removida do ambiente do processo e o modo de setup termina.
4. Remova `PASSWORD_RESET` do `.env`. Para redefinir a senha outra vez, adicione a variável novamente e reinicie (o consumo é por inicialização do processo).

A redefinição é auditada em logs de segurança como `auth.password_reset` e o endpoint continua protegido por rate limit.

---

## 🐳  Docker – detalhes do container

O container roda .NET 10 ASP.NET Core + Vue SPA + SQLite + ffmpeg.

```text
+--------------------------------------------------+
|  Container único (PID 1 = .NET 10)               |
|  ├─ Kestrel :80 (HTTP API + Vue SPA)             |
|  ├─ Fila de jobs + sync periódica (background)   |
|  ├─ Auto‑skip (polling /status/sessions a cada 2s)|
|  ├─ ffmpeg (detecção de marcadores)              |
|  ├─ OpenTelemetry (traces + métricas)            |
|  └─ SQLite (/data/app.db)                        |
+--------------------------------------------------+
```

- **HTTP** na porta 80 do container (mapeada para 8080 no host por padrão).
- **TLS/HTTPS** é responsabilidade da infraestrutura do usuário (reverse proxy: NGINX, Traefik, Caddy, ou load balancer cloud).
- **Volumes**: bind mount de `/data` (SQLite) e diretórios de mídia. Em **Pastas onde estão seus arquivos de vídeo** configure a(s) pasta(s) que contêm **diretamente** as séries/filmes — em geral, as próprias pastas das bibliotecas no Plex (ex.: `/media/series` e `/media/filmes`); layout suportado `<pasta>/<Série>/<Temporada?>/S01E01.mkv` (pasta de temporada opcional). Não precisa adicionar pasta por série/temporada.
- **ffmpeg** é instalado na imagem para a detecção automática de marcadores (capítulos + silence detect).

---

## 🔍  Detecção automática de marcadores

O detector (`FfmpegMarkerDetector`) roda para cada arquivo de vídeo encontrado nas **Pastas onde estão seus arquivos de vídeo** (configure as próprias pastas das bibliotecas, ex.: `/media/series` — as séries devem estar como subpastas diretas delas):

1. **Capítulos**: se o arquivo tem capítulos nomeados (`intro`/`op`/`opening`, `credits`/`ed`/`ending`…), usa-os diretamente (origem `detected-chapter`).
2. **Análise de silêncio** (fallback): quando não há capítulos, o `ffmpeg` faz silence/loudness detect:
   - **Intro**: silêncio no início do episódio (confiância governada pelos thresholds de loudness).
   - **Créditos**: último silêncio dentro dos 15% finais do arquivo.
3. Os marcadores detectados são gravados no **SQLite** (origem `detected`) e podem ser **ajustados manualmente** na UI antes/depois da sincronização.

---

## ⏭️  Auto‑skip server‑side

O serviço embutido **substitui** a antiga abordagem do PlexAutoSkip via WebSocket na porta 8081:

1. A cada **2 segundos** consulta `GET /status/sessions` no Plex (com o token).
2. Para cada sessão de vídeo tocando, busca os marcadores do `ratingKey` no SQLite.
3. Se a posição está dentro de um marcador, envia `seekTo` até o fim do marcador, com **cooldown** por `ratingKey|kind` (evita loop de re‑seek).
4. Cada skip executado é registrado no histórico (visível no Dashboard e em `/api/sessions/skip-status`).

### Clientes suportados

| Cliente | Estratégia de seek | Status |
|---------|--------------------|--------|
| **Smart TVs** (Samsung, LG, Vizio, Hisense, Tizen, webOS) | Proxy do PMS / direto | ✅ Funciona |
| **Plex para Roku** | Companion direto (porta 8324) | ✅ Funciona |
| **Plex para Android TV / Mobile** | Companion direto (porta 32500) | ✅ Funciona |
| **Plex para iOS / Apple TV** | Companion direto (porta 32500) | ✅ Funciona |
| **Plex Desktop antigo** (< 1.46.1) | Companion direto (porta 32700) | ✅ Funciona |
| **Plex Desktop moderno** (≥ 1.46.1) | – (companion removido) | ❌ Não funciona |
| **Plex Web App** (Chrome/Firefox/Safari/Edge) | – (companion removido) | ❌ Não funciona |
| **Demais clientes** | Proxy do PMS (tentativa) | ⚠️ Depende do cliente |

> Clientes que não anunciam `Player` no XML de sessões e não têm companion conhecido não podem ser controlados via API — é limitação da própria Plex.

---

## 📚  Endpoints da API (autenticados – JWT Bearer)

| Método | Rota | Descrição |
|--------|------|-----------|
| `GET` | `/api/auth/setup/status` | Status do wizard de setup (admin já criado?) |
| `POST` | `/api/auth/setup/password` | Define a senha inicial do admin |
| `POST` | `/api/auth/setup` | Completa o setup (senha + dados) |
| `POST` | `/api/auth/login` | Login com senha admin, retorna JWT |
| `PUT` | `/api/auth/password` | Altera a senha do admin |
| `GET` | `/api/auth/me` | Dados do usuário logado |
| `GET` | `/api/plex/libraries` | Lista bibliotecas de séries (com contagem) |
| `POST` | `/api/plex/identity` | Valida URL/token do Plex |
| `POST` | `/api/sync/run` | Enfileira job de sincronização (`mode`, `libraryKey`, `seriesKey`, `episodeRatingKey`) |
| `GET` | `/api/sync/jobs/{jobId}` | Status/progresso do job |
| `GET` | `/api/sync/trace/active` | Trace do job ativo |
| `GET` | `/api/sync/trace/{jobId}` | Trace de um job |
| `GET` | `/api/sync/trace/{jobId}/stream` | Progresso do job via **SSE** |
| `GET` | `/api/series/{sectionKey}` | Séries de uma biblioteca |
| `GET` | `/api/series/{sectionKey}/{seriesKey}/episodes` | Episódios de uma série |
| `POST` | `/api/series/episodes/progress/{ratingKey}` | Atualiza progresso do episódio |
| `GET/PUT` | `/api/user/preferences/autoplay` | Preferências de auto‑play do usuário |
| `GET/POST` | `/api/markers` | Lista/cria marcadores |
| `GET` | `/api/markers/{ratingKey}` | Marcadores de um episódio |
| `PUT/DELETE` | `/api/markers/{kind}/{ratingKey}` | Edita/remove marcador (intro/credits) |
| `GET` | `/api/sessions/skip-status` | Sessões ativas + histórico de skips |
| `GET` | `/api/sessions/stream` | Sessões/skips em tempo real via **SSE** |
| `GET` | `/api/dashboard/summary` | Resumo do dashboard |
| `GET/PUT` | `/api/settings` | Configurações operacionais persistidas no banco |
| `GET/PUT` | `/api/theme` | Preferência de tema do usuário |
| `GET` | `/api/telemetry/logs` | Logs de telemetria recentes |
| `GET` | `/api/telemetry/logs/stream` | Logs em tempo real via **SSE** |
| `GET` | `/api/images/{imagePath}` | Proxy de imagens do Plex |
| `GET` | `/api/filesystem/directories` | Navegar diretórios do container para escolher **Pastas onde estão seus arquivos de vídeo** (as próprias pastas das bibliotecas) |
| `GET` | `/health`, `/api/health` | Health check (público) |

> Autenticação via **JWT Bearer** em todas as rotas de `/api/` (exceto auth/setup e health). Rotas não‑API servem a SPA (fallback para `index.html`).

### Telas da SPA

| Rota | Tela |
|------|------|
| `/login` · `/setup` | Login e wizard de primeiro uso |
| `/` | Dashboard – último job, sessões ativas e histórico de skips |
| `/libraries` | Cards das bibliotecas do Plex |
| `/libraries/:key/series` | Séries da biblioteca |
| `/libraries/:key/series/:key/markers` | Episódios + marcadores (edição manual + sincronizar) |
| `/telemetry` | Telemetria da aplicação (SSE) |
| `/trace` | Trilha detalhada do sync em andamento |
| `/settings` | Configurações do Plex, **Pastas onde estão seus arquivos de vídeo** (as próprias pastas das bibliotecas p/ ffmpeg), intervalo de sync e conta |
| `/change-password` | Alterar senha |

---

## 🔄  Fluxo de sincronização

1. **Manual**: botão **Sincronizar** na UI → `POST /api/sync/run` → job `queued` (apenas o último job manual fica na fila).
2. **Automático**: a cada `SYNC_INTERVAL_MINUTES` o background service dispara uma sync de catálogo + marcadores.
3. O worker processa o job: para cada episódio, localiza o arquivo nas **Pastas onde estão seus arquivos de vídeo** (as próprias pastas das bibliotecas, ex.: `/media/series`) e roda a **detecção ffmpeg** (capítulos → silêncio).
4. Marcadores detectados/manuais são gravados no SQLite; o progresso é publicado por **SSE** (telas **Trace**/**Dashboard**).
5. O **auto‑skip server‑side** já enxerga os novos marcadores no próximo ciclo de polling (2 s).

---

## 🧪  Testes E2E (Playwright)

O projeto inclui um executor de testes e2e que roda **dentro do Docker**:

```bash
# Verificar que o Docker está disponível
docker --version && docker compose version

# Subir a aplicação
./scripts/start.sh --detach

# Rodar os testes e2e
cd tests/e2e
npx playwright test

# Ver artefatos de falha (se houver)
ls test-artifacts/
```

### Estrutura do executor

```
infra/docker-compose.test.yml    # Compose separado para testes (executor + app)
infra/Dockerfile.test-executor   # Imagem Node + Playwright + Docker CLI
scripts/run-e2e-tests.sh         # Orquestração: valida .env → compose up → playwright → captura falhas → compose down
tests/e2e/mock-plex/             # Servidor Plex mock para CI
```

---

## 🧑‍💻  Desenvolvimento

### Pré-requisitos
- .NET 10 SDK
- Node.js 20+ com **pnpm** (`corepack enable pnpm`)
- Docker Engine 24.x+
- Docker Compose 2.x
- ffmpeg (para detecção local fora do container)

### Comandos do dia a dia

```bash
# Subir stack em modo dev (logs no terminal)
./scripts/start.sh

# Subir em segundo plano
./scripts/start.sh --detach

# Ver logs
./scripts/logs.sh --no-follow --tail 20

# Parar
./scripts/stop.sh

# Build completo (frontend + .NET + Docker)
./scripts/build.sh

# Publicar imagem no GHCR
./scripts/publish-image.sh

# Frontend em dev (Vite, porta 5173, proxy para a API)
cd src/PlexAutoplay.Web && pnpm install && pnpm run dev

# Rodar testes e2e
cd tests/e2e
npx playwright test

# Pre-commit (valida .NET, Vue, YAML, JSON, GitHub Actions)
pre-commit run --all-files
```

### Estrutura de pastas

```
plex-autoplay/
├── src/
│   ├── PlexAutoplay.Api/            # .NET 10 ASP.NET Core Minimal API (Program.cs, Endpoints, Middleware)
│   ├── PlexAutoplay.Application/    # Casos de uso e regras de aplicação
│   ├── PlexAutoplay.Domain/         # Entidades e portas (Domain layer)
│   ├── PlexAutoplay.Infrastructure/ # Persistência SQLite, Plex proxy, AutoSkip, Sync, Detection (ffmpeg)
│   └── PlexAutoplay.Web/            # SPA Vue 3 + Vite + Tailwind (i18n pt-BR/en/es)
├── tests/
│   └── e2e/                         # Testes Playwright + mock Plex
├── scripts/
│   ├── start.sh                     # Sobe o container
│   ├── stop.sh                      # Para o container
│   ├── logs.sh                      # Visualiza logs
│   ├── build.sh                     # Build completo (frontend + .NET + Docker)
│   ├── publish-image.sh             # Publica imagem no GHCR
│   └── run-e2e-tests.sh             # Executor de testes e2e dentro do Docker
├── infra/
│   ├── docker-compose.yml           # Stack de produção
│   ├── docker-compose.test.yml      # Stack de testes (isolado)
│   ├── Dockerfile                   # Imagem .NET 10 + ffmpeg (multi-stage com pnpm)
│   ├── Dockerfile.test-executor     # Imagem Node + Playwright
│   └── .env.example                 # Template de variáveis de ambiente
├── docker-compose.ghcr.yml          # Compose pronto para imagem do GHCR
├── .github/
│   └── workflows/publish-container.yml  # Publish multi-arch no GHCR por tag v*
├── DEVELOPMENT_GUIDE.md             # Guia de desenvolvimento
├── openspec/                        # Especificações OpenSpec
├── README.md
├── LICENSE
├── .gitignore
├── .gitattributes
├── .dockerignore
├── .env.example
├── PlexAutoplay.slnx
├── package.json
└── eslint.config.js
```

---

## 🛡  Segurança

* **TLS/HTTPS** deve ser terminado por um reverse proxy (NGINX, Traefik, Caddy) ou load balancer cloud na frente do container. A aplicação serve apenas HTTP na porta 80.
* **Autenticação JWT Bearer** em todas as rotas de `/api/` (token expira e é renovado via re‑login); senha do admin com hash.
* **CORS** restrito às origens de `CORS_ORIGINS` (necessário só para dev; em produção a SPA é servida pela própria API).
* **Security headers** (frame options, X‑Content‑Type‑Options, referrer policy, etc.) e **correlation ID** por requisição.
* Token Plex **nunca** escrito nos logs (mascarado na UI).
* Container roda com privilégios mínimos.

---

## 📈  Observabilidade

* Logs estruturados via **Serilog** – `LOG_LEVEL` controla verbosidade; visíveis em **Telemetria** na UI e em `/api/telemetry/logs` (+ `/api/telemetry/logs/stream` via SSE).
* **OpenTelemetry**: traces distribuídos e métricas (export `console` ou `otlp`).
* Trilhas de **sync** com detalhe por série/episódio e tempos de detecção (tela **Trace**).

---

## ⚠️  Limitações conhecidas – clientes

> **Importante:** o auto‑skip depende do **Plex Companion** (conexão direta) ou do **proxy de player do PMS**, ambos expostos na API oficial. A partir de 2023 a Plex **removeu** o Companion de alguns clientes:

- **Plex Web App** (Chrome/Firefox/Safari/Edge) e **desktop moderno (≥ 1.46.1)** não anunciam mais `Player` nem escutam companion → não é possível enviar `seekTo` a eles.
- Clientes listados como ✅ acima continuam anunciando controle remoto e funcionam.

### Alternativas para usuários Web/Desktop moderno

1. **Use o Plex Desktop/TV no mesmo servidor** (ou outro player compatível) – o skip automático funcionará.
2. **Use AirPlay / Chromecast / Google Cast** para espalhar o playback em um cliente controlável (Apple TV, Google TV, TV box).
3. **Roku / Android TV / Apple TV / Smart TV** – todas compatíveis.

---

## 📄  Licença

MIT – veja `LICENSE`.

---

## 🤝  Suporte / Comunidade

* **Issues** → GitHub Issues (bugs, feature requests).
* **Discussões** → GitHub Discussions.

---

> **Feito com ❤️ para a comunidade Plex.**
> *Gerencie seus marcadores, relaxe e aproveite seus episódios sem interrupções.* 🎬✨
