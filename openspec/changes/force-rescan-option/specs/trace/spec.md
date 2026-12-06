# Spec: trace scan modes

## Requirements

### REQ-1: Scan Mode Dropdown

O usuário deve poder selecionar o modo de scan antes de iniciar uma sincronização na tela Trace.

- Dado que estou na tela Trace com nenhum sync em execução
- Quando eu olhar a interface
- Então devo ver um dropdown com o label "Modo de scan"
- E as opções: "Padrão (All)", "Forçar tudo (Force)", "Apenas novos (Delta)", "Marcadores faltantes"
- E o valor default deve ser "Padrão (All)"

### REQ-2: Default Mode (Default)

O modo padrão mantém comportamento atual: processa tudo, pula episódios com ambos os marcadores.

- Dado que o modo selecionado é "Padrão (All)"
- Quando o sync começa
- Então todos os episódios são processados
- Exceto aqueles que já têm intro E créditos marcados (são pulados)

### REQ-3: Force All Mode

O modo Forçar tudo ignora marcadores existentes e reprocessa todos os episódios.

- Dado que o modo selecionado é "Forçar tudo (Force)"
- Quando o sync começa
- Então TODOS os episódios são processados (detecção de marcadores)
- Marcadores existentes são ignorados (não causam skip)

### REQ-4: Delta Only Mode

O modo Apenas novos processa apenas episódios sem nenhum marcador.

- Dado que o modo selecionado é "Apenas novos (Delta)"
- Quando o sync começa
- Então apenas episódios SEM intro E SEM créditos são processados
- Episódios com intro OU créditos (parcial) são pulados
- Episódios com ambos são pulados

### REQ-5: Partial Only Mode

O modo Marcadores faltantes processa apenas episódios com marcadores parciais.

- Dado que o modo selecionado é "Marcadores faltantes (Partial)"
- Quando o sync começa
- Então apenas episódios com intro SEM créditos OU créditos SEM intro são processados
- Episódios sem nenhum marcador são pulados
- Episódios com ambos os marcadores são pulados

### REQ-6: API Contract

O endpoint `POST /api/sync/run` aceita um campo `ScanMode` no corpo da requisição.

- Dado uma requisição POST para `/api/sync/run`
- Quando o corpo contém `{"Mode": "All", "ScanMode": "ForceAll"}`
- Então o sync é executado no modo ForceAll
- Se `ScanMode` não é fornecido, o comportamento é idêntico a `Default` (backward compatible)

### REQ-7: Dropdown Disabled During Sync

O dropdown de modo de scan fica invisível durante a execução de um sync.

- Dado que um sync está em execução
- Quando eu olhar a interface
- Então o dropdown "Modo de scan" não deve ser visível
