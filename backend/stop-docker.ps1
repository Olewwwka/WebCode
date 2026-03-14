# Остановка всех Docker контейнеров

Write-Host "=== Остановка DevCloud Docker ===" -ForegroundColor Cyan

Write-Host "Остановка микросервисов..." -ForegroundColor Yellow
docker-compose -f docker-compose.services.yml down

Write-Host "Остановка инфраструктуры..." -ForegroundColor Yellow
docker-compose -f infrastructure/docker-compose.yml down

Write-Host "`n=== Готово! ===" -ForegroundColor Green
