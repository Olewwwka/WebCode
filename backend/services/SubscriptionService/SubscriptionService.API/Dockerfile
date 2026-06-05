FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY ["services/SubscriptionService/SubscriptionService.API/SubscriptionService.API.csproj", "services/SubscriptionService/SubscriptionService.API/"]
COPY ["services/SubscriptionService/SubscriptionService.Application/SubscriptionService.Application.csproj", "services/SubscriptionService/SubscriptionService.Application/"]
COPY ["services/SubscriptionService/SubscriptionService.Infrastructure/SubscriptionService.Infrastructure.csproj", "services/SubscriptionService/SubscriptionService.Infrastructure/"]
COPY ["services/SubscriptionService/SubscriptionService.Core/SubscriptionService.Core.csproj", "services/SubscriptionService/SubscriptionService.Core/"]
COPY ["shared/Shared.Contracts/Shared.Contracts.csproj", "shared/Shared.Contracts/"]
COPY ["shared/Shared.Infrastructure/Shared.Infrastructure.csproj", "shared/Shared.Infrastructure/"]
COPY ["shared/Shared.Core/Shared.Core.csproj", "shared/Shared.Core/"]

RUN --mount=type=cache,target=/root/.nuget/packages \
    --mount=type=cache,target=/root/.local/share/NuGet/v3-cache \
    for i in 1 2 3 4 5; do \
      dotnet restore "services/SubscriptionService/SubscriptionService.API/SubscriptionService.API.csproj" --disable-parallel && exit 0; \
      echo "dotnet restore failed for SubscriptionService (attempt $i/5), retrying..."; \
      sleep $((i * 5)); \
    done; \
    exit 1

COPY . .
WORKDIR "/src/services/SubscriptionService/SubscriptionService.API"
RUN dotnet build "SubscriptionService.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "SubscriptionService.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "SubscriptionService.API.dll"]
