# Design Document: force-rescan-option

## Architecture Overview

```
Frontend (Vue 3 SPA)                    Backend (.NET API)
┌─────────────────────┐                 ┌─────────────────────┐
│  TraceView.vue       │                 │  PlexEndpoints.cs   │
│  ┌───────────────┐   │  POST           │  /api/sync/run      │
│  │ ScanMode Drop-  │──┼────────────────▶│  SyncRequest        │
│  │ down           │   │                 │  { Mode, ScanMode } │
│  └───────────────┘   │                 └──────────┬──────────┘
│  [Nova Sincronização] │                            │
└─────────────────────┘                            │
                                                   ▼
                                          ┌─────────────────────┐
                                          │ FileSystemAwareSync │
                                          │ UseCase.cs          │
                                          │ RunAsync()          │
                                          │ ──────────────────  │
                                          │ SyncMode enum:      │
                                          │   All               │
                                          │   ForceAll (NEW)    │
                                          │   DeltaOnly (NEW)   │
                                          │   DeltaWithExisting │
                                          │                     │
                                          │ ShouldSkipEpisode() │
                                          │ ──────────────────  │
                                          │ All: skip if both   │
                                          │ ForceAll: never skip│
                                          │ DeltaOnly: skip if  │
                                          │   both exist        │
                                          │ DeltaWithExisting:  │
                                          │   skip if both exist│
                                          │   or neither exists │
                                          └─────────────────────┘
```

## Technology Stack

| Layer | Choice | Rationale |
|-------|--------|-----------|
| Backend | C# enum + switch expression | Clean pattern matching para 4 modos |
| Frontend | Vue 3 select + v-model | Dropdown nativo com i18n |
| API | JSON body extension | Campo opcional, backward compatible |

## Detailed Design

### 1. Backend — Novo enum: ScanForceMode

Separação de responsabilidades: `SyncMode` continua representando o **escopo** (tudo, biblioteca, série, episódio). Um novo enum `ScanForceMode` controla o **comportamento de skip de marcadores**.

```csharp
public enum ScanForceMode
{
    Default,       // Pula se tiver intro E créditos (comportamento atual)
    ForceAll,      // Nunca pula — rescan completo
    DeltaOnly,     // Só processa sem NENHUM marcador
    PartialOnly    // Só processa com marcadores parciais (intro sem créditos OU créditos sem intro)
}
```

### 2. Backend — Skip Logic

Método novo no `FileSystemAwareSyncUseCase`. Sem campo de instância — parâmetro direto:

```csharp
private bool ShouldSkipEpisode(ScanForceMode scanForce, bool hasIntro, bool hasCredits)
{
    return scanForce switch
    {
        // Pula só quem tem AMBOS os marcadores (comportamento atual)
        ScanForceMode.Default => hasIntro && hasCredits,
        // Nunca pula — força detecção em todos
        ScanForceMode.ForceAll => false,
        // Pula quem tem pelo menos um marcador (só processa sem nenhum)
        ScanForceMode.DeltaOnly => hasIntro || hasCredits,
        // Pula quem tem NENHUM ou AMBOS (só processa parcial)
        ScanForceMode.PartialOnly => !(hasIntro ^ hasCredits),
        _ => hasIntro && hasCredits
    };
}
```

### 3. Backend — API Request

```csharp
public record SyncRequest(
    string Mode = "All",
    string? LibraryKey = null,
    string? SeriesKey = null,
    string? EpisodeRatingKey = null,
    string? ScanMode = "Default"); // NEW: Default, ForceAll, DeltaOnly, PartialOnly
```

Mapeamento no `PlexEndpoints.cs` com validação:

```csharp
var scanForce = request.ScanMode switch
{
    "ForceAll" => ScanForceMode.ForceAll,
    "DeltaOnly" => ScanForceMode.DeltaOnly,
    "PartialOnly" => ScanForceMode.PartialOnly,
    _ => ScanForceMode.Default // default seguro
};
```

### 4. Backend — RunAsync integração

O método `RunAsync` recebe o novo parâmetro como valor direto (sem estado mutável):

```csharp
public async Task<ScanSummary> RunAsync(
    SyncRequest request,
    IReadOnlyList<string> mediaRoots,
    CancellationToken ct = default,
    string? jobId = null,
    ScanForceMode scanForce = ScanForceMode.Default)
{
    // scanForce é passado como parâmetro para ShouldSkipEpisode(scanForce, hasIntro, hasCredits)
    // Nenhum campo de instância — thread-safe sob concorrência
    // ... resto do código
}
```

### 4. Frontend — TraceView.vue

Dropdown de modo de scan com label acessível:

```vue
<div class="mb-4">
  <label for="scan-mode" class="label">
    <span class="label-text">{{ t('trace.scanMode.label') }}</span>
  </label>
  <select id="scan-mode" v-model="scanMode" class="input input-bordered input-sm">
    <option value="Default">{{ t('trace.scanMode.default') }}</option>
    <option value="ForceAll">{{ t('trace.scanMode.force') }}</option>
    <option value="DeltaOnly">{{ t('trace.scanMode.delta') }}</option>
    <option value="PartialOnly">{{ t('trace.scanMode.partial') }}</option>
  </select>
</div>
```

O `scanMode` é enviado junto com o request de sync via `api.markers.sync()`.

### 5. Frontend — i18n

```json
{
  "trace": {
    "scanMode": {
      "label": "Modo de scan",
      "default": "Padrão (All)",
      "force": "Forçar tudo (Force)",
      "delta": "Sem marcadores (Delta)",
      "partial": "Marcadores faltantes (Partial)"
    }
  }
}
```

### 6. Frontend — API Integration

`useApi.ts`: adicionar `scanMode` ao request de sync:

```typescript
async sync(mode: string, scanMode?: string) {
  return this.client.post('/api/sync/run', {
    Mode: mode,
    ScanMode: scanMode || 'Default'
  });
}
```

## Edge Cases

- Modo `ForceAll` pode ser lento em bibliotecas grandes — `confirm()` do navegador antes de iniciar.
- Dropdown só aparece quando não há sync em execução.
- Valor default `Default` mantém compatibilidade total com clientes existentes.
- `ForceAll` em biblioteca com 0 episódios — executa e termina sem erro.
- `RateLimitingMiddleware` protege automaticamente contra execuções repetidas.
