# --- build ---
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first so package layers cache independently of source changes.
COPY Bastion.Server.csproj ./
RUN dotnet restore

COPY . ./
RUN dotnet publish -c Release -o /app --no-restore

# --- run ---
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# curl for the container healthcheck (not present in the base image).
RUN apt-get update && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

# SQLite database lives here when the default provider is used.
# Mount a volume (or a Render disk) at /app/data to persist it.
RUN mkdir -p /app/data
VOLUME /app/data

COPY --from=build /app ./

# Run unprivileged.
RUN chown -R app:app /app || true
USER app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

# Health check matches the /health endpoint (no API key required).
HEALTHCHECK --interval=30s --timeout=5s --start-period=10s --retries=3 \
    CMD [ "/bin/sh", "-c", "curl -fsS http://localhost:8080/health || exit 1" ]

ENTRYPOINT ["dotnet", "Bastion.Server.dll"]
