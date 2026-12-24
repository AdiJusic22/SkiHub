FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY src/SkiHub.Api/SkiHub.Api.csproj src/SkiHub.Api/
COPY src/SkiHub.Contracts/SkiHub.Contracts.csproj src/SkiHub.Contracts/
RUN dotnet restore src/SkiHub.Api/SkiHub.Api.csproj
COPY src/SkiHub.Contracts/ src/SkiHub.Contracts/
COPY src/SkiHub.Api/ src/SkiHub.Api/
RUN dotnet publish src/SkiHub.Api/SkiHub.Api.csproj -c Release -o /app --no-restore
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
ENTRYPOINT ["dotnet", "SkiHub.Api.dll"]
