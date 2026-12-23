# ─── Stage 1: Build ───────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Restore dependencies first (layer-cache friendly)
COPY ImageCompressApi.csproj .
RUN dotnet restore ImageCompressApi.csproj

# Copy the rest of the source and publish
COPY . .
RUN dotnet publish ImageCompressApi.csproj -c Release -o /app/publish --no-restore

# ─── Stage 2: Runtime ─────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

# Install Ghostscript — required by Magick.NET for PDF → image conversion
RUN apt-get update && \
    apt-get install -y --no-install-recommends ghostscript curl && \
    rm -rf /var/lib/apt/lists/*

# Create the upload/output directories with correct permissions
RUN mkdir -p /app/wwwroot/images /app/wwwroot/webp && \
    chmod -R 755 /app/wwwroot

COPY --from=build /app/publish .

# Expose HTTP port (HTTPS termination is handled by the reverse proxy in prod)
EXPOSE 8080

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

ENTRYPOINT ["dotnet", "ImageCompressApi.dll"]
