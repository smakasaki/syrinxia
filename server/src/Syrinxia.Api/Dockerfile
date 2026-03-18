# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props ./
COPY src/Syrinxia.Contracts/Syrinxia.Contracts.csproj src/Syrinxia.Contracts/
COPY src/Syrinxia.Api/Syrinxia.Api.csproj src/Syrinxia.Api/

RUN --mount=type=cache,target=/root/.nuget/packages,sharing=locked \
    dotnet restore src/Syrinxia.Api/Syrinxia.Api.csproj

COPY src/Syrinxia.Contracts/ src/Syrinxia.Contracts/
COPY src/Syrinxia.Api/ src/Syrinxia.Api/

RUN --mount=type=cache,target=/root/.nuget/packages,sharing=locked \
    dotnet publish src/Syrinxia.Api/Syrinxia.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "Syrinxia.Api.dll"]
