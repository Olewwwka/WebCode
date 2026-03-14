# Скрипт для запуска всех микросервисов
# Использование: .\start-all-services.ps1

Write-Host "Запуск всех микросервисов..." -ForegroundColor Green
Write-Host ""

# Путь к корневой директории проекта
$rootPath = Split-Path -Parent $PSScriptRoot
$servicesPath = Join-Path $rootPath "services"

# Массив для хранения процессов
$processes = @()

# Функция для запуска сервиса
function Start-Service {
    param(
        [string]$ServiceName,
        [string]$ProjectPath,
        [string]$Port
    )
    
    Write-Host "Запуск $ServiceName на порту $Port..." -ForegroundColor Yellow
    
    $projectFile = Join-Path $servicesPath $ProjectPath
    
    if (-not (Test-Path $projectFile)) {
        Write-Host "ОШИБКА: Проект не найден: $projectFile" -ForegroundColor Red
        return $null
    }
    
    # Запускаем dotnet run в новом окне PowerShell
    $process = Start-Process powershell -ArgumentList @(
        "-NoExit",
        "-Command",
        "cd '$servicesPath'; Write-Host '=== $ServiceName ===' -ForegroundColor Cyan; dotnet run --project '$ProjectPath'"
    ) -PassThru
    
    Write-Host "  ✓ $ServiceName запущен (PID: $($process.Id))" -ForegroundColor Green
    Start-Sleep -Seconds 2
    
    return $process
}

# Запускаем все сервисы
Write-Host "=== Запуск микросервисов ===" -ForegroundColor Cyan
Write-Host ""

$processes += Start-Service -ServiceName "IdentityService" -ProjectPath "IdentityServiece\IdentityService.API\IdentityService.API.csproj" -Port "5067"
$processes += Start-Service -ServiceName "ChatService" -ProjectPath "ChatService\ChatService.API\ChatService.API.csproj" -Port "5082"
$processes += Start-Service -ServiceName "ProjectService" -ProjectPath "ProjectService\ProjectService.API\ProjectService.API.csproj" -Port "5074"
$processes += Start-Service -ServiceName "FileService" -ProjectPath "FileService\FileService.API\FileService.API.csproj" -Port "63658"
$processes += Start-Service -ServiceName "RunnerService" -ProjectPath "RunnerService\RunnerService.API\RunnerService.API.csproj" -Port "5003"
$processes += Start-Service -ServiceName "NotificationService" -ProjectPath "NotificationService\NotificationService.API\NotificationService.API.csproj" -Port "5004"
$processes += Start-Service -ServiceName "SubscriptionService" -ProjectPath "SubscriptionService\SubscriptionService.API\SubscriptionService.API.csproj" -Port "5080"

Write-Host ""
Write-Host "=== Все сервисы запущены ===" -ForegroundColor Green
Write-Host ""
Write-Host "Запущенные сервисы:" -ForegroundColor Cyan
Write-Host "  - IdentityService:     http://localhost:5067"
Write-Host "  - ChatService:         http://localhost:5082"
Write-Host "  - ProjectService:      http://localhost:5074"
Write-Host "  - FileService:         http://localhost:63658"
Write-Host "  - RunnerService:       http://localhost:5003"
Write-Host "  - NotificationService: http://localhost:5004"
Write-Host "  - SubscriptionService: http://localhost:5080"
Write-Host ""
Write-Host "Для остановки всех сервисов нажмите Ctrl+C или закройте окна PowerShell" -ForegroundColor Yellow
Write-Host ""

# Ждем завершения (Ctrl+C для остановки)
try {
    while ($true) {
        Start-Sleep -Seconds 1
    }
}
finally {
    Write-Host ""
    Write-Host "Остановка всех сервисов..." -ForegroundColor Yellow
    
    foreach ($proc in $processes) {
        if ($proc -and -not $proc.HasExited) {
            Write-Host "Остановка процесса $($proc.Id)..." -ForegroundColor Yellow
            Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue
        }
    }
    
    Write-Host "Все сервисы остановлены" -ForegroundColor Green
}
