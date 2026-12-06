# Spec: trace-monitoring

## Requirements

### TRC-01: Ordenação por status no TraceView

Os itens do trace em `TraceView.vue` devem ser ordenados por status de criticidade antes de timestamp, de forma que erros apareçam primeiro.

**Ordem de prioridade:**
1. `error` → itens com falha
2. `processing` / `running` → itens em andamento
3. `detected` → itens processados com sucesso
4. `skipped` → itens ignorados
5. Outros (`queued`, `completed`, etc.)

**Comportamento:** Dentro do mesmo nível de status, ordenar por `timestamp` descending (mais recente primeiro).

**Aceitação:**
- Ao carregar 25 entradas, os primeiros itens são sempre `error` (se houver)
- A ordenação persiste durante streaming SSE (novos itens inseridos corretamente)
- O comportamento é configurável: botão "ordenar por status" ativo por padrão

### TRC-02: Auto-scroll no TraceView timeline

O painel de timeline em `TraceView.vue` deve ter auto-scroll automático quando novos itens chegam via SSE.

**Requisitos:**
- Auto-scroll ativo por padrão durante streaming
- Se o usuário rolar para cima (>50px do bottom), auto-scroll pausa
- Botão "Retomar auto-scroll" reaparece quando pausado
- Quando o usuário rola de volta ao bottom, auto-scroll retoma automaticamente
- Usa `requestAnimationFrame` para performance (mesmo padrão do `ConsolePanel.vue`)

**Aceitação:**
- Novos itens SSE fazem a lista rolar automaticamente para o bottom
- Scroll manual pausa auto-follow, com indicador visual de "auto-scroll pausado"
- Ao recarregar a página, auto-scroll inicia ativo

### TRC-03: Filtro por tipo de evento/teste no FilterBar

O `FilterBar.vue` deve incluir um filtro por tipo de evento (`EventType`) para filtrar itens do trace.

**Opções do filtro:**
- `Todos` (default)
- `processing` — itens sendo processados
- `detected` — marcadores detectados com sucesso
- `skipped` — itens ignorados
- `error` — itens com erro

**Comportamento:**
- Filtro aplica em tempo real (sem debounce)
- Filtro combina com filtros existentes (level, traceId, text, data)
- Contador de resultados atualiza ao filtrar
- Botão "Limpar" remove filtro de tipo de evento junto

**Aceitação:**
- Selecionar `error` mostra apenas itens com `status === 'error'`
- Filtro de tipo combina com filtros de nível (ex.: error + ERROR)
- Reset limpa todos os filtros incluindo tipo de evento

### TRC-04: Ordenação de itens na tabela de logs

O `TablePanel.vue` deve permitir ordenação adicional por status, além de timestamp e nível.

**Comportamento:**
- Terceira coluna de ordenação: Status
- Ciclo: sem ordenação → por status (error → processing → detected → skipped) → por timestamp desc → por nível → loop
- Ordenação por status é estável (dentro do mesmo status, mantém ordem de chegada)

**Aceitação:**
- Clique na coluna "Status" ordena por criticidade
- Segunda clique inverte direção
- Ordenação persiste durante atualizações de logs
