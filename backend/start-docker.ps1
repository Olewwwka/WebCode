# Запуск всех сервисов в Docker
# Использует network_mode: host - все работает на localhost

Write-Host "=== DevCloud Docker Startup ===" -ForegroundColor Cyan

# 1. Запуск инфраструктуры (БД, RabbitMQ, Redis, MinIO)
Write-Host "`n[1/3] Запуск инфраструктуры..." -ForegroundColor Yellow
docker-compose -f infrastructure/docker-compose.yml up -d

Write-Host "Ожидание готовности инфраструктуры (30 сек)..." -ForegroundColor Gray
Start-Sleep -Seconds 30

# 2. Сборка и запуск микросервисов
Write-Host "`n[2/3] Сборка и запуск микросервисов..." -ForegroundColor Yellow
docker-compose -f docker-compose.services.yml build
docker-compose -f docker-compose.services.yml up -d

# 3. Проверка статуса
Write-Host "`n[3/3] Проверка статуса..." -ForegroundColor Yellow
docker-compose -f infrastructure/docker-compose.yml ps
docker-compose -f docker-compose.services.yml ps

Write-Host "`n=== Готово! ===" -ForegroundColor Green
Write-Host "API Gateway: http://localhost:5000" -ForegroundColor Cyan
Write-Host "Frontend: http://localhost:4200" -ForegroundColor Cyan
Write-Host "RabbitMQ UI: http://localhost:15672" -ForegroundColor Cyan
Write-Host "MinIO Console: http://localhost:9001" -ForegroundColor Cyan
