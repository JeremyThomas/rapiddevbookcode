@echo off
rem Builds Debug and copies the separate assemblies, for debugging the visualizer
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0..\Ancillary\DeployVisualizer.ps1" -Project "%~dp0AW.DebugVisualizers.csproj" -Configuration Debug %*
pause
