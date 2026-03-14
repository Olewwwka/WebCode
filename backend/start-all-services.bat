@echo off
REM Скрипт для запуска всех микросервисов
REM Использование: start-all-services.bat

echo Запуск всех микросервисов...
echo.

cd /d "%~dp0"

REM Запускаем API Gateway первым
start "ApiGateway" powershell -NoExit -Command "cd '%~dp0services\ApiGateway\ApiGateway'; Write-Host '=== ApiGateway (порт 5000) ===' -ForegroundColor Green; dotnet run"
timeout /t 2 /nobreak >nul

REM Запускаем каждый сервис в отдельном окне
start "IdentityService" powershell -NoExit -Command "cd '%~dp0services\IdentityServiece\IdentityService.API'; Write-Host '=== IdentityService (порт 5001) ===' -ForegroundColor Cyan; dotnet run"
timeout /t 2 /nobreak >nul

start "ProjectService" powershell -NoExit -Command "cd '%~dp0services\ProjectService\ProjectService.API'; Write-Host '=== ProjectService (порт 5002) ===' -ForegroundColor Cyan; dotnet run"
timeout /t 2 /nobreak >nul

start "FileService" powershell -NoExit -Command "cd '%~dp0services\FileService\FileService.API'; Write-Host '=== FileService (порт 5003) ===' -ForegroundColor Cyan; dotnet run"
timeout /t 2 /nobreak >nul

start "RunnerService" powershell -NoExit -Command "cd '%~dp0services\RunnerService\RunnerService.API'; Write-Host '=== RunnerService (порт 5004) ===' -ForegroundColor Cyan; dotnet run"
timeout /t 2 /nobreak >nul

start "NotificationService" powershell -NoExit -Command "cd '%~dp0services\NotificationService\NotificationService.API'; Write-Host '=== NotificationService (порт 5005) ===' -ForegroundColor Cyan; dotnet run"
timeout /t 2 /nobreak >nul

start "ChatService" powershell -NoExit -Command "cd '%~dp0services\ChatService\ChatService.API'; Write-Host '=== ChatService (порт 5006) ===' -ForegroundColor Cyan; dotnet run"
timeout /t 2 /nobreak >nul

start "SubscriptionService" powershell -NoExit -Command "cd '%~dp0services\SubscriptionService\SubscriptionService.API'; Write-Host '=== SubscriptionService (порт 5007) ===' -ForegroundColor Cyan; dotnet run"
timeout /t 2 /nobreak >nul

echo.
echo === Все сервисы запущены ===
echo.
echo Запущенные сервисы:
echo   - ApiGateway:          http://localhost:5000  (точка входа)
echo   - IdentityService:     http://localhost:5001
echo   - ProjectService:      http://localhost:5002
echo   - FileService:         http://localhost:5003
echo   - RunnerService:       http://localhost:5004
echo   - NotificationService: http://localhost:5005
echo   - ChatService:         http://localhost:5006
echo   - SubscriptionService: http://localhost:5007
echo.
echo Фронтенд должен обращаться к http://localhost:5000
echo.
echo Для остановки закройте окна PowerShell
echo.
pause
