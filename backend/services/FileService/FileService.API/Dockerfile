FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["services/FileService/FileService.API/FileService.API.csproj", "services/FileService/FileService.API/"]
COPY ["services/FileService/FileService.Application/FileService.Application.csproj", "services/FileService/FileService.Application/"]
COPY ["services/FileService/FileService.Infrastructure/FileService.Infrastructure.csproj", "services/FileService/FileService.Infrastructure/"]
COPY ["services/FileService/FileService.Core/FileService.Core.csproj", "services/FileService/FileService.Core/"]
COPY ["shared/Shared.Contracts/Shared.Contracts.csproj", "shared/Shared.Contracts/"]
COPY ["shared/Shared.Infrastructure/Shared.Infrastructure.csproj", "shared/Shared.Infrastructure/"]
COPY ["shared/Shared.Core/Shared.Core.csproj", "shared/Shared.Core/"]

RUN dotnet restore "services/FileService/FileService.API/FileService.API.csproj"

COPY . .
WORKDIR "/src/services/FileService/FileService.API"
RUN dotnet build "FileService.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "FileService.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "FileService.API.dll"]
