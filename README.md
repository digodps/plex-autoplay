# Plex‑Autoplay  <img src="https://img.shields.io/badge/Plex%20Autoplay-100%25%20Free-%23E5A00D?style=for-the-badge&logo=plex" alt="Plex Autoplay badge">

> **Dashboard web para gerenciar marcadores de intro/créditos no Plex via API oficial** – gera `SQLite marker database` para o **PlexAutoSkip** (embutido) que envia comandos de *seek* aos players compatíveis.

---

## 🎯  Visão geral

| Funcionalidade | Status |
|----------------|--------|
| **Descoberta de bibliotecas** | ✅ Consulta `GET /library/sections` no Plex e apresenta cards com capa, título e tipo. |
| **Geração de marcadores** | ✅ Scanner manual via UI: grava marcadores no `SQLite marker database` (formato PlexAutoSkip). |
| **Edição manual de marcadores** | ✅ UI para criar/editar/remover marcadores de intro e créditos por episódio. |
| **PlexAutoSkip embutido** | ✅ Lê `SQLite marker database` e serve WebSocket na porta 8081 para players compatíveis. |
| **Interface Web** | ✅ Dashboard web (Vue 3 + Tailwind, oMLX style): auth JWT, Plex config, bibliotecas, scan, logs. |
| **Infraestrutura** | ✅ Container único (.NET 10): ASP.NET Core Web API + Vue SPA (Vite build) + SQLite. |
| **Testes E2E** | ✅ Executor de testes dentro do Docker com Playwright + captura de artefatos de falha. |
| **Observabilidade** | ✅ OpenTelemetry (traces + métricas Prometheus) + Serilog. |

> ⚠️ **Auto-skip/auto-next server-side NÃO está implementado**. O skip funciona apenas via **PlexAutoSkip** nos players compatíveis.

---

## 📦  Requisitos

| Item | Versão mínima |
|------|---------------|
| Docker Engine | 24.x |
| Docker Compose (plugin) | 2.x |
| Plex Media Server | ≥ 1.22 (API de *markers* nativa) |
| Conta Plex com **Owner / Admin** | – |

---

## 🚀  Início rápido (TL;DR)

```bash
# 1️⃣  Clone o repositório
git clone https://github.com/seu-usuario/plex-autoplay.git
cd plex-autoplay

# 2️⃣  Crie o arquivo .env com variáveis bootstrap
cp infra/.env.example .env
# Edite .env: PLEX_URL, PLEX_TOKEN, ADMIN_PASSWORD, MEDIA_ROOTS
# JWT_SECRET é auto-gerado no primeiro start; porta interna é 80.

# 3️⃣  Build + up
./scripts/start.sh --detach

# 4️⃣  Acesse o dashboard
# HTTP : http://localhost:8080
# WebSocket (PlexAutoSkip): ws://localhost:8081 (interno ao container)

# 5️⃣  Crie o usuário admin → Conclua o setup → Em ⚙ Configurações salve URL/Token do Plex
#     → Em ▤ Bibliotecas → veja os cards das bibliotecas do Plex
```

---

## 🔑  Obtendo o **Plex Token** (Owner / Admin)

1. Abra o **Plex Web App** em um navegador.
2. Faça login com a conta **Owner** do servidor (ou uma conta *Admin* convidada).
3. Vá em **Configurações → Conta → Token de autenticação** (ou acesse `https://plex.tv/claim`).
4. Copie o token (`XXXXXXXXXXXXXXXXXXXX`).
5. Cole o token na página **⚙ Configurações** (não no `.env`).

> **Importante:** o token **precisa ter permissão de escrita** (`addMarker` / `removeMarker`). Tokens de contas *restritas* (Home, Managed Users) **não funcionam**.

---

## ⚙️  Configuração

Configurações operacionais são persistidas no SQLite e editadas em **⚙ Configurações**:
`PLEX_URL`, `PLEX_TOKEN`, `MEDIA_ROOTS` (lista de diretórios), `SYNC_INTERVAL_MINUTES` e
`SYNC_CATALOG_INTERVAL_MINUTES`. No primeiro start, valores existentes no
ambiente são copiados para o banco; depois disso, o banco é a fonte de verdade.

Variáveis abaixo são apenas bootstrap e continuam vindo do `.env`/ambiente:

| Variável | Descrição | Padrão |
|----------|-----------|--------|
| `WS_PORT` | Porta WebSocket do PlexAutoSkip (interno ao container) | 8081 |
| `ASPNETCORE_ENVIRONMENT` | Ambiente ASP.NET Core | Development |
| `LOG_LEVEL` | Nível de log (`DEBUG`, `INFO`, `WARN`, `ERROR`) | Information |
| `ALLOWED_HOSTS` | Hosts permitidos | * |
| `OTEL_EXPORTER` | Exportador de telemetria: `console` ou `otlp` | console |
| `OTEL_ENDPOINT` | Endpoint OTLP (apenas quando `OTEL_EXPORTER=otlp`) | vazio |
| `OTEL_SERVICE_NAME` | Nome do serviço para identificação nos traces/métricas | plex-autoplay |

**Já não são necessárias** (valores padrão ou auto-gerados):
- `JWT_SECRET` → gerado automaticamente no primeiro start, salvo no SQLite
- `WEB_PORT` → porta interna fixa em 80 (`ASPNETCORE_URLS=http://+:80`)
- `SQLITE_CONNECTION_STRING` → default `Data Source=/data/app.db`
- `APP_CONFIG_PATH` → default `/data/app-config.json`

Todas as variáveis são lidas exclusivamente de variáveis de ambiente. O arquivo `app-config.json` não é usado para configuração (consulte o spec `config-env`).

---

## 🐳  Docker – detalhes do container

O container roda .NET 10 ASP.NET Core Web API + Vue SPA + SQLite em modo HTTPS-only.

```text
+--------------------------------------------------+
|  Container único (PID 1 = .NET 10)               |
|  ├─ Kestrel :80 (HTTP API + Vue SPA)             |
|  ├─ Kestrel :8081 (WS PlexAutoSkip)              |
|  ├─ OpenTelemetry (traces + métricas Prometheus) |
|  └─ SQLite (/data/app.db)                        |
+--------------------------------------------------+
```

- **HTTP** na porta 80 do container (mapeada para 8080 no host).
- **WebSocket (PlexAutoSkip)** na porta 8081 interno (texto plano `ws://`).
- **TLS/HTTPS** é responsabilidade da infraestrutura do usuário (reverse proxy: NGINX, Traefik, Caddy, ou load balancer cloud).
- **Volumes**: `plex-data` (`/data` - SQLite, SQLite marker database) e bind mounts de mídia (um ou mais caminhos, configurados em `MEDIA_ROOTS`).

---

## 📚  Endpoints da API (autenticados – CSRF)

| Método | Rota | Descrição | Auth |
|--------|------|-----------|------|
| `POST` | `/auth/login` | Login com senha admin, retorna JWT | Não |
| `GET` | `/api/plex/libraries` | Lista bibliotecas de séries | Sim |
| `POST` | `/api/plex/scan` | Inicia escaneamento de marcadores | Sim |
| `GET` | `/api/sync/status/{jobId}` | Status do scan | Sim |
| `GET` | `/api/sync/log/stream/{jobId}` | Progresso via SSE | Sim |
| `POST` | `/api/sync/cancel/{jobId}` | Cancela scan em execução | Sim |
| `GET/POST/DELETE` | `/api/markers` | CRUD de marcadores | Sim |
| `GET` | `/api/images/thumb/{ratingKey}` | Proxy de imagens do Plex | Sim |
| `GET` | `/api/status` | Status do último job + métricas | Sim |
| `GET/PUT` | `/api/settings` | Configurações operacionais persistidas no banco | Sim |
| `GET` | `/libraries` | Página “Bibliotecas” – renderiza cards do Plex | Sim |
| `GET` | `/library/<section_key>` | Visualização de biblioteca com séries e episódios | Sim |
| `GET` | `/` | Dashboard – visão geral + último job | Sim |
| `WS` | `/ws` | WebSocket PlexAutoSkip (porta 8081) | Não |

> Todas as rotas mutantes exigem sessão de admin + token CSRF.

---

## 🔄  Fluxo de varredura (manual via UI)

1. Usuário clica **“Escanear”** em uma biblioteca no dashboard.
2. `POST /api/plex/scan { "section_key": "1" }` → cria job assíncrono.
3. `PlexLibraryScanner` processa a seção e salva marcadores no `SQLite marker database`.
4. UI exibe progresso via **Server‑Sent Events** (`/api/sync/log/stream/{jobId}`).
5. Botão **“Cancelar”** interrompe o job quase instantaneamente.
6. **PlexAutoSkip** lê o `SQLite marker database` atualizado e envia comandos de *seek* aos players compatíveis.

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

### GitHub Actions

O workflow `.github/workflows/test.yml` roda o executor de testes com Plex mockado para CI/CD.

---

## 🧑‍💻  Desenvolvimento

### Pré-requisitos
- .NET 10 SDK
- Node.js 20+
- Docker Engine 24.x+
- Docker Compose 2.x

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
│   ├── PlexAutoplay.Web/          # .NET 10 ASP.NET Core Web API + Vue SPA
│   ├── PlexAutoplay.Application/  # Casos de uso (Application layer)
│   ├── PlexAutoplay.Domain/       # Entidades e portas (Domain layer)
│   └── PlexAutoplay.Infrastructure/  # Implementações (Infrastructure layer)
├── tests/
│   └── e2e/                       # Testes Playwright + mock Plex
├── scripts/
│   ├── start.sh                   # Sobe o container
│   ├── stop.sh                    # Para o container
│   ├── logs.sh                    # Visualiza logs
│   ├── build.sh                   # Build completo (frontend + .NET + Docker)
│   └── run-e2e-tests.sh           # Executor de testes e2e dentro do Docker
├── infra/
│   ├── docker-compose.yml         # Stack de produção
│   ├── docker-compose.test.yml    # Stack de testes (isolado)
│   ├── Dockerfile                 # Imagem .NET 10
│   ├── Dockerfile.test-executor   # Imagem Node + Playwright
│   └── .env.example               # Template de variáveis de ambiente
├── docs/
│   ├── DEVELOPMENT_GUIDE.md       # Guia de desenvolvimento
│   ├── designs/                   # Documentos de design
│   ├── pc-build-recommendation.md # Recomendações de hardware
│   └── skills-lock.json           # Lock de skills TypeUI
├── tools/
│   ├── qa-ui-check.mjs            # Validação UI (tema, menus)
│   └── test-sync-fix.mjs          # Sincronização de testes
├── openspec/                      # Especificações OpenSpec
├── README.md
├── LICENSE
├── .gitignore
├── .gitattributes
├── .dockerignore
├── .env
├── .env.example
├── PlexAutoplay.slnx
├── package.json
├── package-lock.json
├── eslint.config.js
├── .prettierrc.json
├── .prettierignore
├── .pre-commit-config.yaml
└── opencode.json
```

---

## 🛡  Segurança

* **TLS/HTTPS** deve ser terminado por um reverse proxy (NGINX, Traefik, Caddy) ou load balancer cloud na frente do container. A aplicação serve apenas HTTP na porta 80.
* **CSRF** em todas as rotas `POST/PUT/DELETE` sob `/api/` (cabeçalho `X-CSRF-TOKEN`).
* **Webhook** protegido por HMAC (`WEBHOOK_SECRET`).
* Token Plex **nunca** escrito nos logs (mascarado na UI).
* Container roda com privilégios mínimos.

---

## 📈  Observabilidade

* Logs estruturados (`JSON`‑ready) – `LOG_LEVEL` controla verbosidade.
* **OpenTelemetry**: traces distribuídos e métricas Prometheus.
* Métricas de processo expostas em `/api/status` (CPU, RAM, rede, disco).
* Endpoint `/metrics` (Prometheus).

---

## ⚠️  Limitações conhecidas – iOS / Web

> **Importante:** O PlexAutoSkip **não funciona** para controle remoto via **app iOS do Plex** nem via **Plex Web App** no navegador.

### Por que não funciona

O PlexAutoSkip depende do protocolo **Plex Companion** para enviar comandos de *seek* diretamente ao player. A partir de 2023, a Plex **descontinuou oficialmente** o protocolo Companion:

- O app **iOS** redesenhado não expõe mais o endpoint de controle remoto local.
- O **Plex Web App** no navegador também não expõe mais essa API.

### Clientes que **FUNCIONAM** com PlexAutoSkip

| Cliente | Status |
|---------|--------|
| **Plex Desktop App** (Windows/Mac/Linux) | ✅ Funciona |
| **Plex para Android TV / Google TV** | ✅ Funciona |
| **Plex para Apple TV** | ✅ Funciona |
| **Plex Home Theater** (legado) | ✅ Funciona |
| **Plex para Android (Mobile)** | ⚠️ Parcial |
| **Plex para iOS (iPhone/iPad)** | ❌ Não funciona |
| **Plex Web App** (navegador) | ❌ Não funciona |

### Alternativas para usuários iOS/Web

1. **Use o app Plex Desktop** – o skip automático funcionará.
2. **Use AirPlay** do iOS para Apple TV.
3. **Use Chromecast / Google Cast** do navegador/Android para TV.
4. **Plex Desktop App** no mesmo servidor – funciona como player controlável.

---

## 📄  Licença

MIT – veja `LICENSE`.

---

## 🤝  Suporte / Comunidade

* **Issues** → GitHub Issues (bugs, feature requests).
* **Discussões** → GitHub Discussions.
* **Discord** → (link opcional) para ajuda rápida.

---

> **Feito com ❤️ para a comunidade Plex.**
> *Gerencie seus marcadores, relaxe e aproveite seus episódios sem interrupções.* 🎬✨