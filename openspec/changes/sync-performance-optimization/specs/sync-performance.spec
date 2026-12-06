# Spec: Sync Performance

## Requirements

### REQ-001: Bulk DB Queries
O sistema deve usar queries bulk ao invés de N queries individuais para verificar marcadores existentes.

- **Given** uma lista de rating keys de episódios para processar
- **When** o sync precisa verificar marcadores existentes
- **Then** deve usar uma única query SQL com `WHERE RatingKey IN (...)` ao invés de N `SELECT COUNT(*)` individuais
- **Then** queries maiores que 500 keys devem ser divididas em chunks

### REQ-002: FFmpeg Fast Path
O detector de marcadores deve evitar execução desnecessária de ffprobe/ffmpeg quando capítulos já fornecem intro e credits.

- **Given** um arquivo de vídeo com metadados de capítulo contendo intro E credits
- **When** `FfmpegMarkerDetector.Detect()` é chamado
- **Then** deve retornar marcadores dos capítulos sem executar silencedetect ou loudness analysis
- **Then** o telemetry deve registrar `intro.source=chapter` e `credits.source=chapter`

### REQ-003: Bulk Plex API
O sistema deve buscar episódios de uma seção inteira de uma vez ao invés de por série individual.

- **Given** múltiplas séries em uma biblioteca
- **When** o sync precisa buscar episódios
- **Then** deve usar `/library/sections/{key}/all?type=4` (GetEpisodesAsync) e filtrar localmente por ParentRatingKey
- **Then** deve evitar `GetSeriesEpisodesAsync` por série quando possível

### REQ-004: WebSocket Event-Driven Sync
O sistema deve usar eventos do Plex WebSocket para trigger syncs delta ao invés de full scan.

- **Given** `USE_WEBSOCKET_SYNC=true` configurado
- **When** um novo episódio é adicionado ao Plex
- **Then** `PlexWebSocketListener` deve capturar o evento timeline e enqueue delta sync
- **Then** delta sync deve processar apenas o episódio alterado

### REQ-005: File Hash Cache
O sistema deve evitar re-detecção de marcadores quando arquivos não mudaram.

- **Given** um episódio já processado com markers detectados
- **When** o mesmo arquivo é scaneado novamente e mtime/size unchanged
- **Then** o detector deve pular ffprobe e retornar skippado
- **Then** entries expiradas (>24h) devem ser ignoradas

### REQ-006: Performance Target
O processo de sincronismo deve atingir redução de tempo.

- **Given** uma biblioteca grande (>500 episódios)
- **When** full sync é executado
- **Then** o tempo total deve ser inferior a 5 minutos (vs 18min+ atual)
- **Given** um novo episódio adicionado
- **When** delta sync é executado
- **Then** o tempo total deve ser inferior a 30 segundos
