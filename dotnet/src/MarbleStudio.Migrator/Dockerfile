# Image of the shared migration runner. Built from dotnet/ (the release workflow does it):
#   docker build --file src/MarbleStudio.Migrator/Dockerfile .
# An app starts from this image and copies its scripts:
#   FROM ghcr.io/etienneamiche/marblestudio-migrator:<version>
#   COPY backend/db/migrations/ /migrations/
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src/dotnet
COPY global.json Directory.Build.props Directory.Packages.props ./
# Directory.Build.props reads the analyzer rules of the harness from ../.harness, outside this build context:
# the release workflow has already run the analyzers, so the image build uses an empty rule file.
RUN mkdir -p ../.harness/modules/dotnet && touch ../.harness/modules/dotnet/analyzers.globalconfig
COPY src/MarbleStudio.Migrator/MarbleStudio.Migrator.csproj src/MarbleStudio.Migrator/
RUN dotnet restore src/MarbleStudio.Migrator/MarbleStudio.Migrator.csproj
COPY src/MarbleStudio.Migrator/ src/MarbleStudio.Migrator/
RUN dotnet publish src/MarbleStudio.Migrator/MarbleStudio.Migrator.csproj --configuration Release --no-restore --output /app

FROM mcr.microsoft.com/dotnet/runtime:11.0-alpine
WORKDIR /app
COPY --from=build /app ./
ENV MIGRATOR_SCRIPTS=/migrations
USER $APP_UID
ENTRYPOINT ["dotnet", "MarbleStudio.Migrator.dll"]
