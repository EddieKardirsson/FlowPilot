# ── Build ──────────────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Kopiera csproj-filer och återställ beroenden (cache-lager)
COPY FlowPilot.Core/FlowPilot.Core.csproj          FlowPilot.Core/
COPY FlowPilot.Infrastructure/FlowPilot.Infrastructure.csproj FlowPilot.Infrastructure/
COPY FlowPilot.Api/FlowPilot.Api.csproj             FlowPilot.Api/
RUN dotnet restore FlowPilot.Api/FlowPilot.Api.csproj

# Kopiera källkod och publicera
COPY . .
RUN dotnet publish FlowPilot.Api/FlowPilot.Api.csproj \
    -c Release -o /app/publish --no-restore

# ── Runtime ────────────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Skapa mapp för inspelningar (monteras som volym i docker-compose)
RUN mkdir -p /recordings

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "FlowPilot.Api.dll"]
