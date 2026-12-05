# Telemetry API Spec

## ADDED Requirements

### API-1: Paginated Log Query

**Requisito:** O endpoint `GET /api/telemetry/logs` retorna logs do sistema com paginação offset-based e filtros. Cada log inclui traceId e spanId do OpenTelemetry (injetados via `Activity.Current`).

Retorna logs do sistema com paginação offset-based e filtros. Cada log inclui traceId e spanId do OpenTelemetry (injetados via `Activity.Current`).

**Query Parameters:**
- `level` (string, optional): Filtro por nível (Debug, Information, Warning, Error, Fatal)
- `traceId` (string, optional): Filtro por trace ID do OpenTelemetry (prefix match)
- `text` (string, optional): Busca por texto na mensagem
- `page` (int, default: 1): Número da página (>= 1)
- `pageSize` (int, default: 50, max: 500): Itens por página

**Response (200):**
```json
{
  "logs": [
    {
      "timestamp": "2025-12-05T10:30:01.1234567Z",
      "level": "Information",
      "message": "Request completed successfully",
      "traceId": "8f3e2a1b4c5d6e7f8a9b0c1d2e3f4a5b",
      "spanId": "00a1b2c3d4e5f600",
      "properties": {
        "DurationMs": 42,
        "StatusCode": 200,
        "HttpMethod": "GET"
      }
    }
  ],
  "total": 150,
  "page": 1,
  "pageSize": 50
}
```

**Código HTTP:**
- `200`: Sucesso
- `400`: Parâmetros inválidos (page < 1, pageSize > 500)

**Requisitos:**
1. O endpoint **deve** retornar `traceId` e `spanId` em cada log, mesmo que sejam null
2. O endpoint **deve** usar paginação offset-based (`page`/`pageSize`)
3. O endpoint **deve** filtrar por nível, traceId e texto simultaneamente
4. A resposta **deve** incluir `total` (count total) e `page`/`pageSize` para navegação
5. O endpoint **deve** ordenar logs por timestamp descendente (mais recente primeiro)

### GET /api/telemetry/logs/stream (SSE)

Streaming em tempo real de logs via Server-Sent Events.

**Query Parameters:**
- `level` (string, optional): Filtro por nível mínimo (ex: "Warning" inclui Warning, Error, Fatal)
- `since` (string, optional): ISO timestamp para catch-up — recupera logs posteriores a este momento na reconexão

**Eventos:**
- `connected`: Evento inicial com mensagem de conexão
- `log`: Evento com novo log (JSON — DTO completo, mesmo formato do REST)
- `heartbeat`: Heartbeat a cada 15s se nenhum log novo

**Formato do evento `log`:**
```json
{
  "type": "log",
  "data": {
    "timestamp": "2025-12-05T10:30:01.1234567Z",
    "level": "Error",
    "message": "Database connection failed",
    "traceId": "8f3e2a1b4c5d6e7f8a9b0c1d2e3f4a5b",
    "spanId": "00a1b2c3d4e5f600",
    "properties": {
      "DurationMs": 42,
      "StatusCode": 500
    }
  }
}
```

**Comportamento SSE:**
- Bounded queue (capacity 5000): quando cheio, producer é blocking (drop mais antigo)
- Catch-up: se `since` fornecido, envia logs históricos antes do stream em tempo real
- Cleanup: subscriber removido automaticamente quando `HttpContext.RequestAborted`
- Reconexão: cliente usa reconnect nativo do EventSource (delay 1-2s)

**Requisitos:**
1. O endpoint **deve** enviar evento `connected` imediatamente após conexão
2. O endpoint **deve** enviar logs em tempo real conforme são escritos
3. O endpoint **deve** enviar heartbeat a cada 15s para manter conexão
4. O endpoint **deve** respeitar filtro de nível mínimo
5. O endpoint **deve** suportar catch-up com `since` para recuperação pós-reconexão
6. O evento `log` **deve** usar o mesmo DTO do endpoint REST (campos `traceId`, `spanId`, `properties` completos)
7. O endpoint **deve** remover subscriber ao Abort do contexto HTTP (cleanup imediato)
