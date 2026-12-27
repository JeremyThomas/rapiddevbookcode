@echo off
rem Builds Release and copies it merged into a single exe
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0..\..\Ancillary\DeployVisualizer.ps1" -Project "%~dp0ObjectAsSourceCodeVisualizer.csproj" -MergedName AW.ObjectSourceVisualizer %*
pause
