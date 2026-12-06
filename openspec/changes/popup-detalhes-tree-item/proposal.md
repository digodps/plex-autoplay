# Proposal

## Why

A visualização de trace (`TraceView.vue`) exibe itens de sincronização (episódios processados/detectados/erros) mas não permite inspecionar os detalhes de cada item individualmente. Ao clicar num item da lista (timeline), nada acontece — o usuário precisa depender apenas do resumo visível (status, título, tempo relativo).

Para melhorar a experiência de diagnóstico e monitoramento, ao clicar em qualquer item do trace, deve abrir um **popup** mostrando:
- Detalhes completos do episódio (título, temporada, episódio, biblioteca, série)
- Marcadores detectados (intro, credits) com timestamps e durações
- Detalhes do erro, se o item tiver falhado

## What Changes

- **Popup de detalhes no TraceView**: Ao clicar num item da timeline (`.bg-bg-secondary.rounded-lg`), abre um modal/popup com as seções: detalhes do episódio, marcadores e erro (se aplicável)
- **Componente `TraceItemPopup.vue`**: novo componente reutilizável com as três seções, estilizado conforme o tema
- **Composable `useTraceItemDetail`**: extração da lógica de parsing de marcadores e formatação de detalhes para reuso
- **Integração**: `TraceView.vue` passa a emitir `itemClick` e renderiza o popup

## Capabilities

### Modified Capabilities
- `trace-monitoring`: Adiciona popup de detalhes ao clicar em itens do trace

### New Capabilities
- (nenhuma — melhoria na capacidade existente)

## Impact

- **Novos arquivos**: `src/PlexAutoplay.Web/src/components/TraceItemPopup.vue`, `src/PlexAutoplay.Web/src/composables/useTraceItemDetail.ts`, `src/PlexAutoplay.Web/src/composables/useStatusBadge.ts`
- **Arquivos alterados**: `src/PlexAutoplay.Web/src/views/TraceView.vue` (adiciona `@click` nos items da timeline e renderiza popup)
- **Traduções**: `pt-BR.json`, `en.json`, `es.json` (adiciona strings do popup)
- **Dependências**: Nenhuma nova dependência
- **Sistemas afetados**: apenas SPA Vue 3 (frontend) — camada de API inalterada
