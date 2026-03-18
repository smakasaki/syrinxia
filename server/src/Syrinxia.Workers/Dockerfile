# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props ./
COPY src/Syrinxia.Contracts/Syrinxia.Contracts.csproj src/Syrinxia.Contracts/
COPY src/Syrinxia.Workers/Syrinxia.Workers.csproj src/Syrinxia.Workers/

RUN --mount=type=cache,target=/root/.nuget/packages,sharing=locked \
    dotnet restore src/Syrinxia.Workers/Syrinxia.Workers.csproj

COPY src/Syrinxia.Contracts/ src/Syrinxia.Contracts/
COPY src/Syrinxia.Workers/ src/Syrinxia.Workers/

RUN --mount=type=cache,target=/root/.nuget/packages,sharing=locked \
    dotnet publish src/Syrinxia.Workers/Syrinxia.Workers.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

RUN --mount=type=cache,target=/var/cache/apt,sharing=locked \
    --mount=type=cache,target=/var/lib/apt,sharing=locked \
    apt-get update && apt-get install -y --no-install-recommends ffmpeg

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "Syrinxia.Workers.dll"]
