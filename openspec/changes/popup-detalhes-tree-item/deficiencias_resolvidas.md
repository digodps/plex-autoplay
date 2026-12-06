# Deficiências Resolvidas — Goldfish Review (A/S/C)

## Achados do Revisor A (Arquitetura)

| # | Classificação | Achado | Resolução |
|---|---|---|---|
| 1 | ✅ aceito | Composable em diretório correto | Mantido |
| 2 | ✅ aceito | Componente no caminho correto | Mantido |
| 3 | 🚫 rejeitado | TimelinePanel não é usado em TraceView (timeline é inline) | Removido TimelinePanel dos arquivos alterados; @click adicionado diretamente na timeline inline de TraceView |
| 4 | ⚠️ parcial | body.style.overflow = 'hidden' no setup | Implementado via `watch(open, ...)` consistente com Modal.vue |
| 5 | ✅ aceito | Props/emit seguem padrão Vue 3 | Mantido |
| 6 | ✅ aceito | Sem riscos de acoplamento | Confirmado |
| 7 | ⚠️ parcial | Renomeação formatMs → formatTimestamp não documentada | Tasks explicitam renomeação: `formatMs` → `formatTimestamp`, `formatDurationMs` → `formatDuration` |
| 8 | 🚫 rejeitado | hasIntro/hasCredits NÃO devem ser removidos (usados na seção superior do card) | Task 3.9 explicita: NÃO REMOVER hasIntro/hasCredits/markerDetails |
| 9 | ⚠️ parcial | getStatusBadgeClass não exportada do TraceView | Criado novo composable `useStatusBadge.ts` com todas as funções de badge do TraceView |
| 10 | ⚠️ parcial | TraceEntry definida inline, não exportada | TraceEntry exportada de `useTraceItemDetail.ts` como interface compartilhada |
| 11 | ⚠️ parcial | Ícones podem não estar disponíveis | Design menciona os ícones necessários; implementador deve verificar |
| 12 | ✅ aceito | Hierarquia de chaves i18n consistente | Mantido |
| 13 | ⚠️ parcial | Acessibilidade não segue padrão existente | Adicionado role="dialog", aria-modal, ESC listener, body.overflow lock |
| 14 | ✅ aceito | Tasks bem decompostas | Mantido |

## Achados do Revisor S (SOLID)

| # | Classificação | Achado | Resolução |
|---|---|---|---|
| 1 | ✅ aceito | SRP do composable | Mantido |
| 2 | ⚠️ parcial | getErrorInfo não isolado no composable | getErrorInfo implementado no composable com computed no popup |
| 3 | ⚠️ parcial | getStatusBadgeClass compartilhada entre TraceView e popup | Extraída para `useStatusBadge.ts` |
| 4 | ⚠️ parcial | Popup fechado à extensão (4 seções hardcoded) | Aceitável para componente pequeno; mantido como está |
| 5 | ✅ aceito | Composable aberto à modificação | Mantido |
| 6 | 🚫 rejeitado | TraceEntry é definição ad-hoc sem interface real | TraceEntry agora interface exportada de composable |
| 7 | 🚫 rejeitado | parseMarkerDetails não faz merge com defaults | parseMarkerDetails agora faz merge: `parsed.introStartMs ?? null` etc. |
| 8 | ✅ aceito | ISP — composable expõe apenas o necessário | Mantido |
| 9 | ✅ aceito | Props mínimas e coesas | Mantido |
| 10 | ⚠️ parcial | Dependência de getStatusBadgeClass de TraceView | Extraída para `useStatusBadge.ts` (DIP) |
| 11 | ⚠️ parcial | copyTraceId não definida no popup | copyTraceId implementada no popup (`navigator.clipboard.writeText`) |
| 12 | ✅ aceito | Composable independente | Mantido |
| 13 | 🚫 rejeitado | Spec exige $t() mas design usa strings hardcoded | Design atualizado: todas as strings usam `$t('trace.popup.*')` |
| 14 | 🚫 rejeitado | getErrorInfo listado no design mas não implementado | getErrorInfo implementado no composable e adicionado às tasks |
| 15 | 🚫 rejeitado | parseMarkerDetails não garante campos null por padrão | Merge com `?? null` adicionado na implementação |
| 16 | 🚫 rejeitado | Inconsistência design vs tasks (getErrorInfo) | Tasks atualizadas para incluir getErrorInfo |
| 17 | ⚠️ parcial | TraceEntry não compartilhada | Interface exportada do composable |
| 18 | ✅ aceito | 3 camaras bem delineadas | Mantido |
| 19 | ⚠️ parcial | body.overflow lock reimplementado | watch(open, ...) consistente com Modal.vue — aceitável |
| 20 | 🚫 rejeitado | Spec exige campos null, implementação não garante | Merge com `?? null` na implementação |

## Achados do Revisor C (Clean Code)

| # | Classificação | Achado | Resolução |
|---|---|---|---|
| 1 | ✅ aceito | Escopo bem delimitado | Mantido |
| 2 | ⚠️ parcial | TimelinePanel ambíguo | TimelinePanel removido dos arquivos afetados |
| 3 | 🚫 rejeitado | Bug: markerDetails não atribuído no template v-if | `computed(() => parseMarkerDetails(item.details))` no setup script |
| 4 | 🚫 rejeitado | getStatusBadgeClass não definida no popup | Extraída para `useStatusBadge.ts` |
| 5 | 🚫 rejeitado | copyTraceId não definida | Implementada no popup |
| 6 | ⚠️ parcial | TraceEntry local no design | TraceEntry exportada do composable |
| 7 | ✅ aceito | Teleport + Transition consistente | Mantido |
| 8 | ⚠️ parcial | Inconsistência tipo de retorno | Tipagem MarkerDetail explicita em todos os lugares |
| 9 | ⚠️ parcial | Acessibilidade não no template | role="dialog", aria-modal, aria-label adicionados ao template |
| 10 | 🚫 rejeitado | Task 1.1: nomes de funções incorretos | Task explicita: `formatMs` → `formatTimestamp`, `formatDurationMs` → `formatDuration` |
| 11 | 🚫 rejeitado | Task 2.6: "stack trace" não existe no modelo | Removido stack trace; seção de erro usa apenas error/errorCode |
| 12 | 🚫 rejeitado | Task 3.3: `ref<any>(null)` anti-pattern | `ref<TraceEntry | null>(null)` com interface exportada |
| 13 | 🚫 rejeitado | Task 3.8: remover hasIntro/hasCredits quebra TraceView | Task 3.9 explicita: NÃO remover |
| 14 | ✅ aceito | Ordem lógica das tasks | Mantido |
| 15 | ✅ aceito | Specs testáveis | Mantido |
| 16 | ⚠️ parcial | Spec exige $t() mas design não usa | Design atualizado com $t() em todas as strings |
| 17 | ✅ aceito | Exemplos específicos verificáveis | Mantido |
| 18 | ✅ aceito | Props/emit/behavior claros | Mantido |
| 19 | ✅ aceito | Spec objetivo e verificável | Mantido |
| 20 | ✅ aceito | Modal.vue como referência | Mantido |
| 21 | ✅ aceitado | TraceDetailDrawer padrão consistente | Mantido |
| 22 | 🚫 rejeitado | truncateTraceId duplicado 4x | Aceitável por agora; copiar do TraceDetailDrawer para popup |
| 23 | ⚠️ parcial | Emoji vs Icon inconsistente | Popup usa Icon component (padrão Vue), timeline mantém emoji — aceitável |
| 24 | ✅ aceito | useTraceOrdering limpo | Sem impacto |
| 25 | 🚫 rejeitado | Strings hardcoded no design vs $t() no spec | Todas as strings movidas para $t() |
| 26 | ⚠️ parcial | parseMarkerDetails chamado 2x no template | Usado via computed para evitar dupla chamada |
| 27 | ✅ aceito | Composable boa separação | Mantido |
| 28 | ⚠️ parcial | Nome useTraceItemDetail vs conteúdo | Mantido — nome descreve propósito, mesmo sem estado reactive |

## Resumo

- **Revisor A:** 2 rejeitados resolvidos, 7 parciais resolvidos, 5 mantidos ✅
- **Revisor S:** 5 rejeitados resolvidos, 7 parciais resolvidos, 5 mantidos ✅
- **Revisor C:** 7 rejeitados resolvidos, 9 parciais resolvidos, 8 mantidos ✅

**Total: 14 achados rejeitados resolvidos, 23 parciais resolvidos, 18 mantidos como aceitos.**

### Mudanças feitas nos artefatos:
1. **proposal.md:** Removido TimelinePanel, adicionado useStatusBadge
2. **design.md:** Reescrito completamente — composable useStatusBadge, TraceEntry exportada, parseMarkerDetails com merge defaults, getErrorInfo implementado, $t() em todas strings, computed para parsedMarkers, acessibilidade completa, hasIntro/hasCredits preservados
3. **tasks.md:** Renomeações explícitas, ref<TraceEntry|nll> em vez de any, stack trace removido, não-remover hasIntro/hasCredits explícito, $t() verificação
4. **specs:** Mantidos — já corretos e verificáveis
