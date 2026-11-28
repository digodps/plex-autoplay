# Build stage - Node + .NET SDK
FROM node:20-alpine AS node-builder
WORKDIR /app/frontend
COPY frontend/package.json frontend/pnpm-lock.yaml ./
RUN corepack enable pnpm && pnpm install --frozen-lockfile
COPY frontend/ ./
RUN pnpm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS dotnet-builder
WORKDIR /src
COPY . .
WORKDIR /src/PlexAutoplay.Api
RUN dotnet publish -c Release -o /app/publish

# Runtime stage - ASP.NET Core
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8000

# Copy published app
COPY --from=dotnet-builder /app/publish ./

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=10s --retries=3 \
    CMD wget --no-verbose --tries=1 --spider http://localhost:8000/health || exit 1

ENTRYPOINT ["dotnet", "PlexAutoplay.Api.dll"]