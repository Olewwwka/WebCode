@echo off
echo Запуск API для работы по локальной сети...

cd WebCode.API
set ASPNETCORE_URLS=http://0.0.0.0:5123
dotnet run

pause

