FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY ["services/ProjectService/ProjectService.API/ProjectService.API.csproj", "services/ProjectService/ProjectService.API/"]
COPY ["services/ProjectService/ProjectService.Application/ProjectService.Application.csproj", "services/ProjectService/ProjectService.Application/"]
COPY ["services/ProjectService/ProjectService.Infrastructure/ProjectService.Infrastructure.csproj", "services/ProjectService/ProjectService.Infrastructure/"]
COPY ["services/ProjectService/ProjectService.Core/ProjectService.Core.csproj", "services/ProjectService/ProjectService.Core/"]
COPY ["shared/Shared.Contracts/Shared.Contracts.csproj", "shared/Shared.Contracts/"]
COPY ["shared/Shared.Infrastructure/Shared.Infrastructure.csproj", "shared/Shared.Infrastructure/"]
COPY ["shared/Shared.Core/Shared.Core.csproj", "shared/Shared.Core/"]

RUN --mount=type=cache,target=/root/.nuget/packages \
    --mount=type=cache,target=/root/.local/share/NuGet/v3-cache \
    for i in 1 2 3 4 5; do \
      dotnet restore "services/ProjectService/ProjectService.API/ProjectService.API.csproj" --disable-parallel && exit 0; \
      echo "dotnet restore failed for ProjectService (attempt $i/5), retrying..."; \
      sleep $((i * 5)); \
    done; \
    exit 1

COPY . .
WORKDIR "/src/services/ProjectService/ProjectService.API"
RUN dotnet build "ProjectService.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "ProjectService.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ProjectService.API.dll"]
