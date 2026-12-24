FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY src/SkiHub.Contracts/SkiHub.Contracts.csproj src/SkiHub.Contracts/
COPY src/SkiHub.Worker/SkiHub.Worker.csproj src/SkiHub.Worker/
RUN dotnet restore src/SkiHub.Worker/SkiHub.Worker.csproj
COPY src/SkiHub.Contracts/ src/SkiHub.Contracts/
COPY src/SkiHub.Worker/ src/SkiHub.Worker/
RUN dotnet publish src/SkiHub.Worker/SkiHub.Worker.csproj -c Release -o /app --no-restore
FROM mcr.microsoft.com/dotnet/runtime:8.0
WORKDIR /app
COPY --from=build /app .
ENTRYPOINT ["dotnet", "SkiHub.Worker.dll"]
