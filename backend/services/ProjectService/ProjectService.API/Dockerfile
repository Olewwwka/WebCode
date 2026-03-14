FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["services/ProjectService/ProjectService.API/ProjectService.API.csproj", "services/ProjectService/ProjectService.API/"]
COPY ["services/ProjectService/ProjectService.Application/ProjectService.Application.csproj", "services/ProjectService/ProjectService.Application/"]
COPY ["services/ProjectService/ProjectService.Infrastructure/ProjectService.Infrastructure.csproj", "services/ProjectService/ProjectService.Infrastructure/"]
COPY ["services/ProjectService/ProjectService.Core/ProjectService.Core.csproj", "services/ProjectService/ProjectService.Core/"]
COPY ["shared/Shared.Contracts/Shared.Contracts.csproj", "shared/Shared.Contracts/"]
COPY ["shared/Shared.Infrastructure/Shared.Infrastructure.csproj", "shared/Shared.Infrastructure/"]
COPY ["shared/Shared.Core/Shared.Core.csproj", "shared/Shared.Core/"]

RUN dotnet restore "services/ProjectService/ProjectService.API/ProjectService.API.csproj"

COPY . .
WORKDIR "/src/services/ProjectService/ProjectService.API"
RUN dotnet build "ProjectService.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "ProjectService.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ProjectService.API.dll"]
