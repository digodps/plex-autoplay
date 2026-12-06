# Spec: Episode Filtering in Sync

## ADDED Requirements

### Requirement: S-01: EpisodeRatingKey Filtration

The system SHALL filter episodes when `SyncMode.DeltaEpisode` is used with an `EpisodeRatingKey`, processing only the matching episode.

#### Scenario: DeltaEpisode filters by EpisodeRatingKey
- **GIVEN** a series with episodes S01E01 through S01E10
- **AND** a sync request with mode=DeltaEpisode, episodeRatingKey="12345" (matching S01E05)
- **WHEN** the sync runs
- **THEN** only S01E05 SHALL be processed by FFprobe
- **AND** episodes S01E01-S01E04, S01E06-S01E10 SHALL be skipped

### Requirement: S-02: DeltaEpisode Mode Rename

The system SHALL rename `SyncMode.Episode` to `SyncMode.DeltaEpisode` with backward compatibility.

#### Scenario: SyncMode.DeltaEpisode used in code
- **GIVEN** the enum SyncMode has value DeltaEpisode
- **AND** Episode is marked [Obsolete] with alias to DeltaEpisode
- **WHEN** code references SyncMode.DeltaEpisode
- **THEN** it SHALL compile successfully

### Requirement: S-03: Job Deduplication for DeltaEpisode

The system SHALL deduplicate pending DeltaEpisode jobs for the same series.

#### Scenario: DeltaEpisode jobs deduped by series
- **GIVEN** a pending websocket job for series "123" (mode=DeltaEpisode)
- **AND** a pending watcher job for the same series "123" (mode=DeltaEpisode)
- **WHEN** the first job starts executing
- **THEN** the second job SHALL be removed from the queue
- **AND** jobs for series "456" SHALL remain unaffected
