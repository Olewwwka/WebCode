FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["services/RunnerService/RunnerService.API/RunnerService.API.csproj", "services/RunnerService/RunnerService.API/"]
COPY ["services/RunnerService/RunnerService.Application/RunnerService.Application.csproj", "services/RunnerService/RunnerService.Application/"]
COPY ["services/RunnerService/RunnerService.Infrastructure/RunnerService.Infrastructure.csproj", "services/RunnerService/RunnerService.Infrastructure/"]
COPY ["services/RunnerService/RunnerService.Core/RunnerService.Core.csproj", "services/RunnerService/RunnerService.Core/"]
COPY ["shared/Shared.Contracts/Shared.Contracts.csproj", "shared/Shared.Contracts/"]
COPY ["shared/Shared.Infrastructure/Shared.Infrastructure.csproj", "shared/Shared.Infrastructure/"]
COPY ["shared/Shared.Core/Shared.Core.csproj", "shared/Shared.Core/"]

RUN dotnet restore "services/RunnerService/RunnerService.API/RunnerService.API.csproj"

COPY . .
WORKDIR "/src/services/RunnerService/RunnerService.API"
RUN dotnet build "RunnerService.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "RunnerService.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "RunnerService.API.dll"]
