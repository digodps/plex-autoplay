namespace PlexAutoplay.Infrastructure.Persistence.Repositories;

using Dapper;
using Microsoft.Data.Sqlite;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Domain.Ports;
using System.Data.Common;

/// <summary>Repositório SQLite para catálogo de filmes.</summary>
public class SqliteMovieRepository : IMovieRepository
{
    private readonly string _connectionString;

    public SqliteMovieRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    private DbConnection CreateConnection() => new SqliteConnection(_connectionString);

    public async Task<Movie?> GetByRatingKeyAsync(string ratingKey)
    {
        using var conn = CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<Movie>(
            @"SELECT RatingKey, LibraryRatingKey, Title, Summary, Thumb, DurationSeconds, Genre, AddedAt, UpdatedAt 
              FROM Movie WHERE RatingKey = @RatingKey",
            new { RatingKey = ratingKey });
    }

    public async Task<(IEnumerable<Movie> Items, int Total)> GetByLibraryAsync(string libraryRatingKey, int offset, int limit, string? query)
    {
        using var conn = CreateConnection();
        var sql = "SELECT RatingKey, LibraryRatingKey, Title, Summary, Thumb, DurationSeconds, Genre, AddedAt, UpdatedAt FROM Movie WHERE LibraryRatingKey = @LibraryRatingKey";
        var countSql = "SELECT COUNT(*) FROM Movie WHERE LibraryRatingKey = @LibraryRatingKey";
        var param = new { LibraryRatingKey = libraryRatingKey, Offset = offset, Limit = limit };

        if (!string.IsNullOrWhiteSpace(query))
        {
            sql += " AND Title LIKE @Query";
            countSql += " AND Title LIKE @Query";
            var q = $"%{query}%";
            var items = await conn.QueryAsync<Movie>(sql + " ORDER BY Title LIMIT @Limit OFFSET @Offset", new { LibraryRatingKey = libraryRatingKey, Query = q, Limit = limit, Offset = offset });
            var total = await conn.ExecuteScalarAsync<int>(countSql, new { LibraryRatingKey = libraryRatingKey, Query = q });
            return (items, total);
        }

        var allItems = await conn.QueryAsync<Movie>(sql + " ORDER BY Title LIMIT @Limit OFFSET @Offset", param);
        var totalCount = await conn.ExecuteScalarAsync<int>(countSql, new { LibraryRatingKey = libraryRatingKey });
        return (allItems, totalCount);
    }

    public async Task UpsertAsync(Movie movie)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            @"INSERT INTO Movie (RatingKey, LibraryRatingKey, Title, Summary, Thumb, DurationSeconds, Genre, AddedAt, UpdatedAt)
              VALUES (@RatingKey, @LibraryRatingKey, @Title, @Summary, @Thumb, @DurationSeconds, @Genre, @AddedAt, @UpdatedAt)
              ON CONFLICT(RatingKey) DO UPDATE SET
                LibraryRatingKey = @LibraryRatingKey,
                Title = @Title,
                Summary = @Summary,
                Thumb = @Thumb,
                DurationSeconds = @DurationSeconds,
                Genre = @Genre,
                UpdatedAt = @UpdatedAt",
            movie);
    }

    public async Task DeleteAsync(string ratingKey)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync("DELETE FROM Movie WHERE RatingKey = @RatingKey", new { RatingKey = ratingKey });
    }

    public async Task DeleteByLibraryAsync(string libraryRatingKey)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync("DELETE FROM Movie WHERE LibraryRatingKey = @LibraryRatingKey", new { LibraryRatingKey = libraryRatingKey });
    }

    public async Task<int> GetTotalCountAsync()
    {
        using var conn = CreateConnection();
        return await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Movie");
    }
}