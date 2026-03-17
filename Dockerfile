# ─── Stage 1: Build ───────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy project files and restore (layer-cached)
COPY SalesFunnel.Core/SalesFunnel.Core.csproj             SalesFunnel.Core/
COPY SalesFunnel.Infrastructure/SalesFunnel.Infrastructure.csproj  SalesFunnel.Infrastructure/
COPY SalesFunnel.API/SalesFunnel.API.csproj               SalesFunnel.API/
RUN dotnet restore SalesFunnel.API/SalesFunnel.API.csproj

# Copy everything else and build
COPY . .
RUN dotnet publish SalesFunnel.API/SalesFunnel.API.csproj \
    -c Release -o /app/publish --no-restore

# ─── Stage 2: Runtime ─────────────────────────────────────────────────────────
# Use ASP.NET runtime (smaller than SDK image — ~200 MB vs ~700 MB)
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Create persistent data directory for SQLite
RUN mkdir -p /app/data && mkdir -p /app/logs

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

ENTRYPOINT ["dotnet", "SalesFunnel.API.dll"]
