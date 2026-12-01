# syntax=docker/dockerfile:1

# Image unique de JobTracker-AI : l'API ASP.NET Core sert aussi l'application Angular compilée (wwwroot).
# Construction : docker build -t jobtracker-ai .   (les tests sont exécutés par la CI, pas ici)

# ---------------------------------------------------------------------------
# Étape 1 : build de production du frontend Angular
# ---------------------------------------------------------------------------
FROM node:22-alpine AS frontend
WORKDIR /src/frontend
ENV NG_CLI_ANALYTICS=false

# Dépendances d'abord : cette couche reste en cache tant que package*.json ne change pas.
COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci --no-audit --no-fund

COPY frontend/ ./
RUN npx ng build --configuration production

# ---------------------------------------------------------------------------
# Étape 2 : restauration et publication de l'API .NET
# ---------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS backend
WORKDIR /src

# Fichiers de projet d'abord, pour mettre en cache la restauration NuGet.
COPY global.json Directory.Build.props ./
COPY src/JobTracker.Domain/JobTracker.Domain.csproj src/JobTracker.Domain/
COPY src/JobTracker.Application/JobTracker.Application.csproj src/JobTracker.Application/
COPY src/JobTracker.Infrastructure/JobTracker.Infrastructure.csproj src/JobTracker.Infrastructure/
COPY src/JobTracker.Api/JobTracker.Api.csproj src/JobTracker.Api/
RUN dotnet restore src/JobTracker.Api/JobTracker.Api.csproj

COPY src/ src/
RUN dotnet publish src/JobTracker.Api/JobTracker.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    -p:UseAppHost=false

# ---------------------------------------------------------------------------
# Étape 3 : image d'exécution (runtime ASP.NET Core seulement, utilisateur non root)
# ---------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# HTTP seulement : TLS est terminé en amont (Azure App Service, proxy inverse).
# TZ : « aujourd'hui » (relances dues, récapitulatif) est la date du Québec, pas la date UTC du conteneur.
ENV ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_NOLOGO=true \
    TZ=America/Toronto

COPY --from=backend /app/publish ./
COPY --from=frontend /src/frontend/dist/frontend/browser ./wwwroot/

# Utilisateur « app » non privilégié, défini par les images officielles .NET 8+ (UID 1654).
# Les fichiers copiés appartiennent à root : l'application peut les lire, pas les modifier.
USER $APP_UID
EXPOSE 8080

# Pas de HEALTHCHECK ici : l'image aspnet ne contient ni curl ni wget. Le point /health est sondé par
# l'orchestrateur (docker compose, Azure App Service) ou par la CI.
ENTRYPOINT ["dotnet", "JobTracker.Api.dll"]
