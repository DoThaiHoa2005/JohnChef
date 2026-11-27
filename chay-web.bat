@echo off

cd /d "%~dp0web"

dotnet restore

dotnet run --launch-profile "Web - quan ly"

pause

