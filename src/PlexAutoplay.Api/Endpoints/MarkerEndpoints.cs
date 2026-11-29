using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using PlexAutoplay.Application;
using PlexAutoplay.Application.DTOs;
using PlexAutoplay.Application.UseCases;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Domain.Ports;

namespace PlexAutoplay.Api.Endpoints;

/// <summary>
/// Endpoints de CRUD de marcadores (intro/créditos) por RatingKey e reprocessamento em massa.
/// </summary>
public static class MarkerEndpoints
{
    public static void MapMarkerEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/markers", async ([FromServices] GetMarkersQuery markersQuery) =>
        {
            var markers = await markersQuery.GetAllAsync();
            return Results.Ok(markers.Select(m => new { m.RatingKey, m.Kind, m.StartMs, m.EndMs, m.Origin }));
        });

        // Static routes MUST come before parameterized routes to avoid 405 conflicts
        app.MapPost("/api/markers/sync", async (
            [FromServices] GetSeriesQuery seriesQuery,
            [FromServices] IPlexApiClient plexClient,
            [FromServices] LibraryScanUseCase libraryScan,
            [FromServices] IMarkerRepository markerRepository,
            [FromServices] ISeriesEpisodeRepository episodeRepository,
            [FromServices] IAppSettingsStore settings) =>
        {
            // Busca todas as bibliotecas (seções) de TV
            var librariesResult = await plexClient.GetLibrariesAsync();
            if (librariesResult.Failed)
            {
                return Results.Problem(librariesResult.ErrorMessage ?? "Falha ao buscar bibliotecas do Plex.", statusCode: 502);
            }

            var tvLibraries = librariesResult.Libraries.Where(l => l.Type == "show").ToList();
            if (tvLibraries.Count == 0)
            {
                return Results.Ok(new { processed = 0, skipped = 0, total = 0, message = "Nenhuma biblioteca de TV encontrada" });
            }

            var currentSettings = await settings.GetAsync();
            int totalEpisodes = 0;
            int processedMarkers = 0;
            int skippedMarkers = 0;

            foreach (var lib in tvLibraries)
            {
                var (seriesItems, _) = await seriesQuery.ListAsync(lib.Key, 0, int.MaxValue, null);
                var seriesList = seriesItems.ToList();

                foreach (var series in seriesList)
                {
                    var episodesResult = await plexClient.GetSeriesEpisodesAsync(series.RatingKey);
                    if (episodesResult.Failed)
                    {
                        continue;
                    }

                    var episodes = episodesResult.Episodes.ToList();
                    totalEpisodes += episodes.Count;

                    // Persist episodes to local DB
                    foreach (var ep in episodes)
                    {
                        await episodeRepository.UpsertAsync(new SeriesEpisode
                        {
                            RatingKey = ep.RatingKey,
                            SeriesRatingKey = series.RatingKey,
                            SeasonNumber = ep.ParentIndex,
                            EpisodeNumber = ep.Index,
                            Title = ep.Title,
                            Summary = "",
                            Thumb = ep.Thumb ?? "",
                            DurationSeconds = 0,
                            Watched = false,
                            WatchProgress = 0,
                            AddedAt = DateTime.UtcNow,
                            UpdatedAt = DateTime.UtcNow
                        });

                        await markerRepository.DeleteAsync(ep.RatingKey, "intro");
                        await markerRepository.DeleteAsync(ep.RatingKey, "credits");
                    }

                    var seeds = episodes.Select(e => new EpisodeSeed(
                                e.RatingKey,
                                e.ParentRatingKey,
                                e.ParentIndex,
                                e.Index,
                                e.Title,
                                e.FilePath));
                    var summary = await libraryScan.ScanLibraryAsync(seeds, currentSettings.MediaRoots, origin: "detected");
                    processedMarkers += summary.Processed;
                    skippedMarkers += summary.Skipped;
                }
            }

            return Results.Ok(new { processed = processedMarkers, skipped = skippedMarkers, total = totalEpisodes, libraries = tvLibraries.Count });
        });

        app.MapGet("/api/markers/{**ratingKey}", async (string ratingKey, [FromServices] GetMarkersQuery markersQuery) =>
        {
            var markers = await markersQuery.GetByRatingKeyAsync(ratingKey);
            return Results.Ok(markers.Select(m => new { m.RatingKey, m.Kind, m.StartMs, m.EndMs, m.Origin }));
        });

        app.MapPost("/api/markers", async (
            HttpContext context,
            [FromServices] SaveMarkerUseCase saveMarker,
            [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] SaveMarkerRequest? body) =>
        {
            // Prefer query string (works with Playwright), fallback to JSON body (Vue form)
            var ratingKey = context.Request.Query["RatingKey"].FirstOrDefault();
            var kind = context.Request.Query["Kind"].FirstOrDefault();

            SaveMarkerRequest effective;
            if (!string.IsNullOrEmpty(ratingKey))
            {
                effective = new SaveMarkerRequest
                {
                    RatingKey = ratingKey!,
                    Kind = kind ?? "",
                    StartMs = long.TryParse(context.Request.Query["StartMs"].FirstOrDefault(), out var qStart) ? qStart : 0,
                    EndMs = long.TryParse(context.Request.Query["EndMs"].FirstOrDefault(), out var qEnd) ? qEnd : 0
                };
            }
            else
            {
                effective = body ?? new SaveMarkerRequest();
            }

            if (string.IsNullOrEmpty(effective.RatingKey))
            {
                return Results.BadRequest(new { error = "Missing RatingKey" });
            }

            var result = await saveMarker.AddMarkerAsync(
                effective.RatingKey, effective.Kind ?? "", effective.StartMs ?? 0, effective.EndMs ?? 0);

            if (result == SaveMarkerResult.AlreadyExists)
            {
                return Results.Conflict(new { error = "Marker already exists" });
            }

            return Results.Created($"/api/markers/{effective.RatingKey}", new
            {
                ratingKey = effective.RatingKey,
                kind = effective.Kind ?? "",
                startMs = effective.StartMs ?? 0,
                endMs = effective.EndMs ?? 0,
                origin = "manual"
            });
        });

        app.MapPut("/api/markers/{kind}/{**ratingKey}", async (
            string ratingKey,
            string kind,
            HttpContext context,
            [FromServices] SaveMarkerUseCase saveMarker,
            [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] SaveMarkerRequest? body) =>
        {
            long? startMs = null;
            long? endMs = null;

            // Aceita body JSON (StartMs/EndMs) e também query string (consistência com o POST)
            if (long.TryParse(context.Request.Query["StartMs"].FirstOrDefault(), out var qsStart))
                startMs = qsStart;
            if (long.TryParse(context.Request.Query["EndMs"].FirstOrDefault(), out var qsEnd))
                endMs = qsEnd;

            if (startMs is null) startMs = body?.StartMs;
            if (endMs is null) endMs = body?.EndMs;

            if (startMs is null || endMs is null)
            {
                return Results.BadRequest(new { error = "Missing StartMs/EndMs" });
            }

            var updated = await saveMarker.UpdateMarkerAsync(ratingKey, kind, startMs.Value, endMs.Value);
            if (updated is null)
            {
                return Results.NotFound(new { error = "Marker not found" });
            }

            return Results.Ok(new { ratingKey, kind, startMs, endMs, origin = updated.Origin });
        });

        // DELETE removes from SQLite only - custom.json is no longer present
        app.MapDelete("/api/markers/{kind}/{**ratingKey}", async (
            string ratingKey,
            string kind,
            [FromServices] SaveMarkerUseCase saveMarker) =>
        {
            await saveMarker.RemoveMarkerAsync(ratingKey, kind);
            return Results.Ok();
        });

        app.MapPost("/api/markers/reprocess/{seriesKey}", async (
            string seriesKey,
            [FromServices] IPlexApiClient plexClient,
            [FromServices] LibraryScanUseCase libraryScan,
            [FromServices] IMarkerRepository markerRepository,
            [FromServices] IAppSettingsStore settings) =>
        {
            var episodesResult = await plexClient.GetSeriesEpisodesAsync(seriesKey);
            if (episodesResult.Failed)
            {
                return Results.Problem(episodesResult.ErrorMessage ?? "Falha ao buscar episódios da série.", statusCode: 502);
            }

            var episodes = episodesResult.Episodes.ToList();
            foreach (var ep in episodes)
            {
                await markerRepository.DeleteAsync(ep.RatingKey, "intro");
                await markerRepository.DeleteAsync(ep.RatingKey, "credits");
            }

            var currentSettings = await settings.GetAsync();
            var seeds = episodes.Select(e => new EpisodeSeed(
                                e.RatingKey,
                                e.ParentRatingKey,
                                e.ParentIndex,
                                e.Index,
                                e.Title,
                                e.FilePath));
            var summary = await libraryScan.ScanLibraryAsync(seeds, currentSettings.MediaRoots, origin: "detected");

            return Results.Ok(new { processed = summary.Processed, skipped = summary.Skipped, total = episodes.Count });
        });

        app.MapPost("/api/markers/reprocess/episode/{**ratingKey}", async (
            string ratingKey,
            [FromServices] IPlexApiClient plexClient,
            [FromServices] LibraryScanUseCase libraryScan,
            [FromServices] IMarkerRepository markerRepository,
            [FromServices] ISeriesEpisodeRepository episodeRepository,
            [FromServices] IAppSettingsStore settings) =>
        {
            await markerRepository.DeleteAsync(ratingKey, "intro");
            await markerRepository.DeleteAsync(ratingKey, "credits");

            var localEp = await episodeRepository.GetByRatingKeyAsync(ratingKey);
            if (localEp == null)
            {
                return Results.Problem("Episódio não encontrado localmente. Rode o sync de marcadores primeiro.", statusCode: 404);
            }

            var episodesResult = await plexClient.GetSeriesEpisodesAsync(localEp.SeriesRatingKey);
            if (episodesResult.Failed)
            {
                return Results.Problem(episodesResult.ErrorMessage ?? "Falha ao buscar episódios da série.", statusCode: 502);
            }

            var ep = episodesResult.Episodes.FirstOrDefault(e => e.RatingKey == ratingKey);
            if (ep == null)
            {
                return Results.Problem("Episódio não encontrado no Plex.", statusCode: 404);
            }

            var currentSettings = await settings.GetAsync();
            var seed = new EpisodeSeed(
                    ep.RatingKey,
                    ep.ParentRatingKey,
                    ep.ParentIndex,
                    ep.Index,
                    ep.Title,
                    ep.FilePath);
            var summary = await libraryScan.ScanLibraryAsync(new[] { seed }, currentSettings.MediaRoots, origin: "detected");

            return Results.Ok(new { processed = summary.Processed, skipped = summary.Skipped, total = 1 });
        });

        app.MapPost("/api/markers/reprocess-library/{sectionKey}", async (
            string sectionKey,
            [FromServices] GetSeriesQuery seriesQuery,
            [FromServices] IPlexApiClient plexClient,
            [FromServices] LibraryScanUseCase libraryScan,
            [FromServices] IMarkerRepository markerRepository,
            [FromServices] IAppSettingsStore settings) =>
        {
            // Busca todas as séries da biblioteca local
            var (seriesItems, _) = await seriesQuery.ListAsync(sectionKey, 0, int.MaxValue, null);
            var seriesList = seriesItems.ToList();

            if (seriesList.Count == 0)
            {
                return Results.Ok(new { processed = 0, skipped = 0, total = 0, message = "Nenhuma série encontrada nesta biblioteca" });
            }

            var currentSettings = await settings.GetAsync();
            int totalEpisodes = 0;
            int processedMarkers = 0;
            int skippedMarkers = 0;

            foreach (var series in seriesList)
            {
                var episodesResult = await plexClient.GetSeriesEpisodesAsync(series.RatingKey);
                if (episodesResult.Failed)
                {
                    continue; // skip failed series
                }

                var episodes = episodesResult.Episodes.ToList();
                totalEpisodes += episodes.Count;

                foreach (var ep in episodes)
                {
                    await markerRepository.DeleteAsync(ep.RatingKey, "intro");
                    await markerRepository.DeleteAsync(ep.RatingKey, "credits");
                }

                var seeds = episodes.Select(e => new EpisodeSeed(
                                e.RatingKey,
                                e.ParentRatingKey,
                                e.ParentIndex,
                                e.Index,
                                e.Title,
                                e.FilePath));
                var summary = await libraryScan.ScanLibraryAsync(seeds, currentSettings.MediaRoots, origin: "detected");
                processedMarkers += summary.Processed;
                skippedMarkers += summary.Skipped;
            }

            return Results.Ok(new { processed = processedMarkers, skipped = skippedMarkers, total = totalEpisodes, series = seriesList.Count });
        });
    }
}