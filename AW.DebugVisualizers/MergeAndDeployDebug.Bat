@echo off
rem Builds Debug and copies it merged into a single exe
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0..\Ancillary\DeployVisualizer.ps1" -Project "%~dp0AW.DebugVisualizers.csproj" -Configuration Debug -MergedName AW.EnumerableVisualizer %*
pause
