FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["services/IdentityServiece/IdentityService.API/IdentityService.API.csproj", "services/IdentityServiece/IdentityService.API/"]
COPY ["services/IdentityServiece/IdentityService.Application/IdentityService.Application.csproj", "services/IdentityServiece/IdentityService.Application/"]
COPY ["services/IdentityServiece/IdentityService.Infrastructure/IdentityService.Infrastructure.csproj", "services/IdentityServiece/IdentityService.Infrastructure/"]
COPY ["services/IdentityServiece/IdentityService.Core/IdentityService.Core.csproj", "services/IdentityServiece/IdentityService.Core/"]
COPY ["shared/Shared.Contracts/Shared.Contracts.csproj", "shared/Shared.Contracts/"]
COPY ["shared/Shared.Infrastructure/Shared.Infrastructure.csproj", "shared/Shared.Infrastructure/"]
COPY ["shared/Shared.Core/Shared.Core.csproj", "shared/Shared.Core/"]

RUN dotnet restore "services/IdentityServiece/IdentityService.API/IdentityService.API.csproj"

COPY . .
WORKDIR "/src/services/IdentityServiece/IdentityService.API"
RUN dotnet build "IdentityService.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "IdentityService.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "IdentityService.API.dll"]
