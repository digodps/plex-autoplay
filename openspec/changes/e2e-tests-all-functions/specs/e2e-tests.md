# Spec: E2E Tests - All Functions

## Scope

Testes end-to-end da SPA Vue 3 usando Playwright, navegando na UI real com mocks controlados para Plex API e filesystem.

## Actors

- **Test Runner**: Playwright (Chromium) no container Docker
- **Mock Plex Server**: Simula respostas da API Plex (`/identity`, `/libraries`, `/sections/{id}/all`, `/library/metadata/{id}`)
- **Mock Filesystem**: Simula `/api/filesystem/directories` para seletor de mídia
- **SPA Vue**: Aplicação real servida via API .NET (wwwroot)

## Capabilities

### e2e-mock-plex
Mock server que responde às chamadas da API Plex feitas pela SPA.

#### Endpoints Mockados
| Método | Caminho | Descrição |
|--------|---------|-----------|
| GET | `/identity` | Retorna `machineIdentifier`, `friendlyName`, `version` |
| GET | `/library/sections` | Lista bibliotecas (type=show) com `key`, `title`, `agent`, `updatedAt` |
| GET | `/library/sections/{id}/all` | Lista séries da biblioteca (paginado) |
| GET | `/library/metadata/{id}` | Detalhes de série/episódios |
| GET | `/photo/:/transcode?url=...` | Proxy de imagens (retorna placeholder) |

#### Cenários
- **Sucesso**: Conexão válida, bibliotecas populadas
- **Erro**: Token inválido, URL inalcançável, biblioteca vazia
- **Vazio**: Nenhuma biblioteca de TV configurada

### e2e-mock-filesystem
Mock do endpoint `/api/filesystem/directories` para o seletor de pastas nas configurações Plex.

#### Endpoints Mockados
| Método | Caminho | Descrição |
|--------|---------|-----------|
| GET | `/api/filesystem/directories?path=/` | Raiz com pastas `media`, `tv`, `movies` |
| GET | `/api/filesystem/directories?path=/media/tv` | Subpastas de séries |

#### Cenários
- Navegação normal (expande/collapse)
- Permissão negada (403)
- Diretório não encontrado (404)

### e2e-auth-flow
Fluxo completo de autenticação single-admin.

#### Cenários
| ID | Cenário | Pré-condição | Passos | Resultado Esperado |
|----|---------|--------------|--------|-------------------|
| AUTH-01 | Setup inicial | DB vazio (sem senha) | Acessar `/` → redirect `/setup` → preencher senha `@admin123` → submit | Redirect `/`, JWT cookie setado, `localStorage` auth |
| AUTH-02 | Login existente | Senha já configurada | Acessar `/` → redirect `/login` → preencher senha `@admin123` → submit | Redirect `/`, dashboard visível |
| AUTH-03 | Senha incorreta | Senha configurada | `/login` → senha errada → submit | Toast erro, permanece em `/login` |
| AUTH-04 | Troca de senha | Logado | `/settings` → aba Advanced → change password → atual → nova → confirmar | Toast sucesso, logout automático, redirect `/login` |
| AUTH-05 | Logout | Logado | Navbar → user menu → Logout | Redirect `/login`, cookie limpo |
| AUTH-06 | Persistência tema/locale | Logado, tema dark + en | Reload page | Tema dark mantido, locale en mantido |

### e2e-dashboard
Painel principal com estatísticas e ações rápidas.

#### Cenários
| ID | Cenário | Verificações |
|----|---------|--------------|
| DASH-01 | Cards de estatísticas | Libraries=2, Series=15, Episodes=120, Markers=45 |
| DASH-02 | Sessões ativas | Tabela com colunas: User, Player, Title, Progress, Location |
| DASH-03 | Último processamento | Status=completed, Processed=10, Skipped=2, Errors=0 |
| DASH-04 | Botões ação rápida | "Escanear bibliotecas", "Sincronizar marcadores" navegam corretamente |

### e2e-libraries
Gerenciamento de bibliotecas Plex e sincronização.

#### Cenários
| ID | Cenário | Verificações |
|----|---------|--------------|
| LIB-01 | Lista bibliotecas | 2 cards: "TV Shows" (15 séries), "Anime" (8 séries) |
| LIB-02 | Scan manual | Clicar "Escanear" → toast "Scan iniciado" → status badge "running" |
| LIB-03 | Sync status | Badge mostra "completed" / "running" / "failed" com timestamp |
| LIB-04 | Sync logs | Clicar "Ver logs" → drawer com logs paginados, filtro por nível |

### e2e-series
Catálogo de séries, episódios, progresso e autoplay.

#### Cenários
| ID | Cenário | Verificações |
|----|---------|--------------|
| SER-01 | Lista paginada | 24 séries por página, busca por título funciona |
| SER-02 | Detalhe episódios | Clicar série → drawer com episódios, season/episode, watched, progress |
| SER-03 | Marcar assistido | Toggle watched → API called → UI atualiza |
| SER-04 | Progresso | Slider watch progress → salva → recarrega mantém valor |
| SER-05 | Autoplay toggle | Settings → autoplay on/off → persiste |

### e2e-markers
CRUD de marcadores (intro/credits) + sync em massa + reprocess.

#### Cenários
| ID | Cenário | Verificações |
|----|---------|--------------|
| MRK-01 | Lista marcadores | Tabela: RatingKey, Kind, Start, End, Origin |
| MRK-02 | Criar marker | Botão "Novo" → modal → preencher → salvar → aparece na tabela |
| MRK-03 | Editar marker | Clicar editar → alterar timestamps → salvar → atualizado |
| MRK-04 | Deletar marker | Clicar delete → confirm modal → removido da tabela |
| MRK-05 | Sync markers | Botão "Sincronizar marcadores" → job criado → completed → contadores |
| MRK-06 | Reprocess série | Botão "Reprocessar" na série → job → markers detectados |
| MRK-07 | Reprocess library | Botão "Reprocessar biblioteca" → todas séries processadas |

### e2e-settings
Configurações em abas: General, Plex, Theme, Advanced.

#### Cenários
| ID | Cenário | Verificações |
|----|---------|--------------|
| SET-01 | General | App name, language selector (pt-BR/en/es) persistem |
| SET-02 | Plex | URL + Token salvos → validação via `/api/plex/identity` → sucesso/erro toast |
| SET-03 | Theme | Dropdown Auto/Light/Dark → aplica imediatamente → persiste reload |
| SET-04 | Advanced | Logs viewer, debug toggle, change password link funciona |

## Acceptance Criteria

1. **Todos os 30+ cenários passam** em execução sequencial e paralela
2. **Tempo total < 120s** (Playwright parallel workers)
3. **Zero flakiness** — re-executar 3x sem falhas
4. **Relatório HTML** gerado com screenshots/video on failure
5. **Mocks isolados** — testes não dependem de Plex real ou filesystem real
6. **Auth state reuse** — login feito uma vez, reusado via storageState

## Non-Functional

- Testes rodam no `docker-compose.test.yml` existente
- BaseURL via env `PLAYWRIGHT_BASE_URL` (default `http://plex-autoplay.dns.podman:80`)
- Artefatos em `./test-artifacts/`