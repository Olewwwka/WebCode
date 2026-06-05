FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
RUN apt-get update \
    && apt-get install -y --no-install-recommends bash ca-certificates curl docker.io \
    && curl -Lo /usr/local/bin/minikube https://storage.googleapis.com/minikube/releases/latest/minikube-linux-amd64 \
    && chmod +x /usr/local/bin/minikube \
    && rm -rf /var/lib/apt/lists/*

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY ["services/RunnerService/RunnerService.API/RunnerService.API.csproj", "services/RunnerService/RunnerService.API/"]
COPY ["services/RunnerService/RunnerService.Application/RunnerService.Application.csproj", "services/RunnerService/RunnerService.Application/"]
COPY ["services/RunnerService/RunnerService.Infrastructure/RunnerService.Infrastructure.csproj", "services/RunnerService/RunnerService.Infrastructure/"]
COPY ["services/RunnerService/RunnerService.Core/RunnerService.Core.csproj", "services/RunnerService/RunnerService.Core/"]
COPY ["shared/Shared.Contracts/Shared.Contracts.csproj", "shared/Shared.Contracts/"]
COPY ["shared/Shared.Infrastructure/Shared.Infrastructure.csproj", "shared/Shared.Infrastructure/"]
COPY ["shared/Shared.Core/Shared.Core.csproj", "shared/Shared.Core/"]

RUN --mount=type=cache,target=/root/.nuget/packages \
    --mount=type=cache,target=/root/.local/share/NuGet/v3-cache \
    for i in 1 2 3 4 5; do \
      dotnet restore "services/RunnerService/RunnerService.API/RunnerService.API.csproj" --disable-parallel && exit 0; \
      echo "dotnet restore failed for RunnerService (attempt $i/5), retrying..."; \
      sleep $((i * 5)); \
    done; \
    exit 1

COPY . .
WORKDIR "/src/services/RunnerService/RunnerService.API"
RUN dotnet build "RunnerService.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "RunnerService.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
COPY ["services/RunnerService/RunnerService.API/docker-entrypoint.sh", "/app/docker-entrypoint.sh"]
COPY ["services/RunnerService/docker-images", "/app/runner-images"]
RUN chmod +x /app/docker-entrypoint.sh
ENTRYPOINT ["/app/docker-entrypoint.sh"]
