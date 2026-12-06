# Spec: Episode Filtering in Sync

## S-01: EpisodeRatingKey Filtration

When the sync is executed with `SyncMode.DeltaEpisode` and an `EpisodeRatingKey` is provided:

- **Given** a series with multiple episodes on disk
- **And** a sync request with `mode=DeltaEpisode` and `episodeRatingKey=S01E05`
- **When** the sync iterates over all episodes found on disk
- **Then** only the episode whose Plex RatingKey matches `episodeRatingKey` is processed
- **And** all other episodes are skipped without running FFprobe
- **And** markers are detected only for the target episode

## S-02: DeltaEpisode Mode Rename

- **Given** the old `SyncMode.Episode` enum value exists
- **When** the code is updated
- **Then** `SyncMode.Episode` is renamed to `SyncMode.DeltaEpisode`
- **And** all references to `SyncMode.Episode` are removed
- **And** the build compiles without errors

## S-03: Job Deduplication for DeltaEpisode

- **Given** a pending job in the queue with `SyncMode.DeltaEpisode`
- **And** another pending job in the queue for the same series
- **When** the first job starts executing
- **Then** the second job is removed from the queue
- **And** jobs from different sources (watcher, websocket, manual) are deduped
- **And** jobs for different series are NOT affected
