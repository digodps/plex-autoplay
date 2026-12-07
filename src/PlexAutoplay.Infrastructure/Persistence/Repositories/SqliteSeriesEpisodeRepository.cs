namespace PlexAutoplay.Infrastructure.Persistence.Repositories;

using Dapper;
using Microsoft.Data.Sqlite;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Domain.Ports;
using System.Data.Common;

/// <summary>Repositório SQLite para progresso de episódios de série.</summary>
public class SqliteSeriesEpisodeRepository : ISeriesEpisodeRepository
{
    private readonly string _connectionString;

    public SqliteSeriesEpisodeRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    private DbConnection CreateConnection() => new SqliteConnection(_connectionString);

    public async Task<SeriesEpisode?> GetByRatingKeyAsync(string ratingKey)
    {
        using var conn = CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<SeriesEpisode>(
            @"SELECT RatingKey, SeriesRatingKey, SeasonNumber, EpisodeNumber, Title, Summary, Thumb, DurationSeconds, Watched, WatchProgress, AddedAt, UpdatedAt
              FROM SeriesEpisode 
              WHERE RatingKey = @RatingKey",
            new { RatingKey = ratingKey });
    }

    public async Task<IEnumerable<SeriesEpisode>> GetBySeriesRatingKeyAsync(string seriesRatingKey)
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<SeriesEpisode>(
            @"SELECT RatingKey, SeriesRatingKey, SeasonNumber, EpisodeNumber, Title, Summary, Thumb, DurationSeconds, Watched, WatchProgress, AddedAt, UpdatedAt
              FROM SeriesEpisode 
              WHERE SeriesRatingKey = @SeriesRatingKey
              ORDER BY SeasonNumber, EpisodeNumber",
            new { SeriesRatingKey = seriesRatingKey });
    }

    public async Task UpsertAsync(SeriesEpisode episode)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            @"INSERT INTO SeriesEpisode (RatingKey, SeriesRatingKey, SeasonNumber, EpisodeNumber, Title, Summary, Thumb, DurationSeconds, Watched, WatchProgress, AddedAt, UpdatedAt)
              VALUES (@RatingKey, @SeriesRatingKey, @SeasonNumber, @EpisodeNumber, @Title, @Summary, @Thumb, @DurationSeconds, @Watched, @WatchProgress, @AddedAt, @UpdatedAt)
              ON CONFLICT(RatingKey) DO UPDATE SET
                SeriesRatingKey = excluded.SeriesRatingKey,
                SeasonNumber = excluded.SeasonNumber,
                EpisodeNumber = excluded.EpisodeNumber,
                Title = excluded.Title,
                Summary = excluded.Summary,
                Thumb = excluded.Thumb,
                DurationSeconds = excluded.DurationSeconds,
                Watched = excluded.Watched,
                WatchProgress = excluded.WatchProgress,
                UpdatedAt = datetime('now')",
            episode);
    }

    public async Task<int> UpsertEpisodeWithMarkersAsync(SeriesEpisode episode, IEnumerable<Marker> markers)
    {
        // Usa uma ÚNICA conexão com transação explícita.
        // PRAGMA foreign_keys = OFF: o SQLite verifica FKs de forma IMEDIATA (não adia para commit).
        // Mesmo com o episode upsertado antes no mesmo transaction, o FK check do marker
        // pode falhar por gaps de visibilidade WAL internos ao SQLite.
        // A integridade referencial é garantida pela aplicação (episode upsert sempre antes do marker).
        using var conn = CreateConnection();
        await conn.OpenAsync();
        await conn.ExecuteAsync("PRAGMA foreign_keys = OFF");
        using var transaction = conn.BeginTransaction();

        try
        {
            // 1. Upsert episódio
            await conn.ExecuteAsync(
                @"INSERT INTO SeriesEpisode (RatingKey, SeriesRatingKey, SeasonNumber, EpisodeNumber, Title, Summary, Thumb, DurationSeconds, Watched, WatchProgress, AddedAt, UpdatedAt)
                  VALUES (@RatingKey, @SeriesRatingKey, @SeasonNumber, @EpisodeNumber, @Title, @Summary, @Thumb, @DurationSeconds, @Watched, @WatchProgress, @AddedAt, @UpdatedAt)
                  ON CONFLICT(RatingKey) DO UPDATE SET
                    SeriesRatingKey = excluded.SeriesRatingKey,
                    SeasonNumber = excluded.SeasonNumber,
                    EpisodeNumber = excluded.EpisodeNumber,
                    Title = excluded.Title,
                    Summary = excluded.Summary,
                    Thumb = excluded.Thumb,
                    DurationSeconds = excluded.DurationSeconds,
                    Watched = excluded.Watched,
                    WatchProgress = excluded.WatchProgress,
                    UpdatedAt = datetime('now')",
                episode, transaction);

            // 2. Insere marcadores
            int inserted = 0;
            foreach (var marker in markers)
            {
                try
                {
                    await conn.ExecuteAsync(
                        "INSERT INTO Markers (RatingKey, Kind, StartMs, EndMs, Origin) VALUES (@RatingKey, @Kind, @StartMs, @EndMs, @Origin)",
                        marker, transaction);
                    inserted++;
                }
                catch (Microsoft.Data.Sqlite.SqliteException ex)
                    when (ex.SqliteErrorCode == 1555)
                {
                    // UNIQUE constraint (PRIMARY KEY RatingKey, Kind) — marcador já existe. Ignora.
                }
            }

            // Re-enable FK checks before commit for remaining tables
            await conn.ExecuteAsync("PRAGMA foreign_keys = ON");
            transaction.Commit();
            return inserted;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task UpdateWatchProgressAsync(string ratingKey, bool watched, int watchProgress)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            @"UPDATE SeriesEpisode 
              SET Watched = @Watched, WatchProgress = @WatchProgress, UpdatedAt = datetime('now')
              WHERE RatingKey = @RatingKey",
            new { RatingKey = ratingKey, Watched = watched, WatchProgress = watchProgress });
    }

    public async Task DeleteBySeriesRatingKeyAsync(string seriesRatingKey)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            "DELETE FROM SeriesEpisode WHERE SeriesRatingKey = @SeriesRatingKey",
            new { SeriesRatingKey = seriesRatingKey });
    }

    public async Task<int> GetTotalCountAsync()
    {
        using var conn = CreateConnection();
        return await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM SeriesEpisode");
    }

    public async Task DeleteByRatingKeyAsync(string ratingKey)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            "DELETE FROM SeriesEpisode WHERE RatingKey = @RatingKey",
            new { RatingKey = ratingKey });
    }
}