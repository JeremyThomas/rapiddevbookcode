@echo off
rem Builds Debug and copies the separate assemblies, for debugging the visualizer
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0..\..\Ancillary\DeployVisualizer.ps1" -Project "%~dp0ObjectAsSourceCodeVisualizer.csproj" -Configuration Debug %*
pause
