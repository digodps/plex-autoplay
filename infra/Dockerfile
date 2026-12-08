# Build do frontend (Node 20+ + pnpm) + publicação .NET API, tudo em uma imagem.
ARG FRONTEND_CACHE_BUST=1
FROM node:20-slim AS frontend
WORKDIR /app/web
RUN corepack enable pnpm
COPY src/PlexAutoplay.Web/package*.json src/PlexAutoplay.Web/pnpm-lock.yaml ./
RUN pnpm approve-builds esbuild && pnpm install --frozen-lockfile
ARG FRONTEND_CACHE_BUST
RUN echo "Cache bust: $FRONTEND_CACHE_BUST" > /tmp/cache_bust.txt
COPY src/PlexAutoplay.Web/ ./
RUN pnpm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS dotnet
WORKDIR /src
COPY PlexAutoplay.slnx ./
COPY src/PlexAutoplay.Domain/ ./src/PlexAutoplay.Domain/
COPY src/PlexAutoplay.Application/ ./src/PlexAutoplay.Application/
COPY src/PlexAutoplay.Infrastructure/ ./src/PlexAutoplay.Infrastructure/
COPY src/PlexAutoplay.Api/ ./src/PlexAutoplay.Api/
RUN dotnet publish src/PlexAutoplay.Api/PlexAutoplay.Api.csproj -c Release -o /app/publish /p:UseAppHost=false
COPY --from=frontend /app/web/dist/ /app/publish/wwwroot/

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
ARG GIT_COMMIT=local
LABEL org.opencontainers.image.revision=$GIT_COMMIT

# Create non-root user (UID 1001 to avoid conflicts with base image)
RUN groupadd -r appgroup && useradd -r -g appgroup -u 1001 -m -d /home/appuser appuser

# Install runtime dependencies (ffmpeg + chromaprint-tools/fpcalc para audio fingerprinting)
RUN apt-get update && apt-get install -y --no-install-recommends curl ffmpeg libchromaprint-tools && rm -rf /var/lib/apt/lists/*

WORKDIR /app
COPY --from=dotnet /app/publish .

# Create data directories with correct permissions
RUN mkdir -p /data /tmp && chown -R appuser:appgroup /data /tmp /app

# Switch to non-root user
USER appuser

EXPOSE 80
ENV ASPNETCORE_URLS=http://+:80 \
    LOG_LEVEL=Information \
    REDIS_CONNECTION_STRING="" \
    REDIS_QUEUE_MAX_SIZE=5000 \
    SYNC_EVENT_MAX_RETRIES=3
ENTRYPOINT ["dotnet", "PlexAutoplay.Api.dll"]