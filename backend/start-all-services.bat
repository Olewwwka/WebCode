@echo off
REM Starts all backend microservices in separate PowerShell windows.

echo Starting all DevCloud services...
echo.

cd /d "%~dp0"

start "ApiGateway" powershell -NoExit -Command "cd '%~dp0services\ApiGateway\ApiGateway'; Write-Host '=== ApiGateway (port 5000) ===' -ForegroundColor Green; dotnet run"
timeout /t 2 /nobreak >nul

start "IdentityService" powershell -NoExit -Command "cd '%~dp0services\IdentityServiece\IdentityService.API'; Write-Host '=== IdentityService (port 5001) ===' -ForegroundColor Cyan; dotnet run"
timeout /t 2 /nobreak >nul

start "ProjectService" powershell -NoExit -Command "cd '%~dp0services\ProjectService\ProjectService.API'; Write-Host '=== ProjectService (port 5002) ===' -ForegroundColor Cyan; dotnet run"
timeout /t 2 /nobreak >nul

start "FileService" powershell -NoExit -Command "cd '%~dp0services\FileService\FileService.API'; Write-Host '=== FileService (port 5003) ===' -ForegroundColor Cyan; dotnet run"
timeout /t 2 /nobreak >nul

start "RunnerService" powershell -NoExit -Command "cd '%~dp0services\RunnerService\RunnerService.API'; Write-Host '=== RunnerService (port 5004) ===' -ForegroundColor Cyan; dotnet run"
timeout /t 2 /nobreak >nul

start "ChatService" powershell -NoExit -Command "cd '%~dp0services\ChatService\ChatService.API'; Write-Host '=== ChatService (port 5005) ===' -ForegroundColor Cyan; dotnet run"
timeout /t 2 /nobreak >nul

start "NotificationService" powershell -NoExit -Command "cd '%~dp0services\NotificationService\NotificationService.API'; Write-Host '=== NotificationService (port 5006) ===' -ForegroundColor Cyan; dotnet run"
timeout /t 2 /nobreak >nul

start "SubscriptionService" powershell -NoExit -Command "cd '%~dp0services\SubscriptionService\SubscriptionService.API'; Write-Host '=== SubscriptionService (port 5007) ===' -ForegroundColor Cyan; dotnet run"
timeout /t 2 /nobreak >nul

echo.
echo === Services started ===
echo.
echo   - ApiGateway:          http://localhost:5000
echo   - IdentityService:     http://localhost:5001
echo   - ProjectService:      http://localhost:5002
echo   - FileService:         http://localhost:5003
echo   - RunnerService:       http://localhost:5004
echo   - ChatService:         http://localhost:5005
echo   - NotificationService: http://localhost:5006
echo   - SubscriptionService: http://localhost:5007
echo.
echo Frontend should call http://localhost:5000
echo Close the PowerShell windows to stop services.
echo.
pause
