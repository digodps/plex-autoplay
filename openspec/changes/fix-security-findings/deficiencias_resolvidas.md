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
