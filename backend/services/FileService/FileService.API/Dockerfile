FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY ["services/FileService/FileService.API/FileService.API.csproj", "services/FileService/FileService.API/"]
COPY ["services/FileService/FileService.Application/FileService.Application.csproj", "services/FileService/FileService.Application/"]
COPY ["services/FileService/FileService.Infrastructure/FileService.Infrastructure.csproj", "services/FileService/FileService.Infrastructure/"]
COPY ["services/FileService/FileService.Core/FileService.Core.csproj", "services/FileService/FileService.Core/"]
COPY ["shared/Shared.Contracts/Shared.Contracts.csproj", "shared/Shared.Contracts/"]
COPY ["shared/Shared.Infrastructure/Shared.Infrastructure.csproj", "shared/Shared.Infrastructure/"]
COPY ["shared/Shared.Core/Shared.Core.csproj", "shared/Shared.Core/"]

RUN --mount=type=cache,target=/root/.nuget/packages \
    --mount=type=cache,target=/root/.local/share/NuGet/v3-cache \
    for i in 1 2 3 4 5; do \
      dotnet restore "services/FileService/FileService.API/FileService.API.csproj" --disable-parallel && exit 0; \
      echo "dotnet restore failed for FileService (attempt $i/5), retrying..."; \
      sleep $((i * 5)); \
    done; \
    exit 1

COPY . .
WORKDIR "/src/services/FileService/FileService.API"
RUN dotnet build "FileService.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "FileService.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "FileService.API.dll"]
