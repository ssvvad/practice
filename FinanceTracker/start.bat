@echo off
cd /d "%~dp0"
where dotnet >nul 2>&1 || (echo Install .NET 10 SDK from https://dotnet.microsoft.com/download/dotnet/10.0 & pause & exit /b 1)
echo Open http://localhost:5080 in your browser.
dotnet run --project FinanceTracker.Api --launch-profile FinanceTracker.Api
pause
