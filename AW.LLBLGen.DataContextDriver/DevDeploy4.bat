@echo off
rem  Installs the driver for LINQPad 5. Runs after each build, in the output folder.
rem
rem  One driver serves every LLBLGen version, and it has to be compiled with the oldest one. So a build
rem  with any other version, on the branches after LLBL_Pro_v5.0, doesn't replace the installed driver.
setlocal
set RUNTIME=SD.LLBLGen.Pro.ORMSupportClasses
set OLDEST=5.0
set TARGET=%LOCALAPPDATA%\LINQPad\Drivers\DataContext\4.6\AW.LLBLGen.LINQPadDriver (4ed8595102af593c)

powershell -NoProfile -Command "$v = [Reflection.AssemblyName]::GetAssemblyName((Resolve-Path '%RUNTIME%.dll')).Version; exit [int](\"$($v.Major).$($v.Minor)\" -ne '%OLDEST%')"
if errorlevel 1 (
  echo The LINQPad driver was not installed, as this build is not for LLBLGen %OLDEST%
  exit /b 0
)

rem  Don't install the LLBLGen runtime. LINQPad would load it in place of the model's own version.
if not exist "%TARGET%" mkdir "%TARGET%"
if exist "%TARGET%\%RUNTIME%.dll" del "%TARGET%\%RUNTIME%.dll"
set FAILED=
rem  Remove what an earlier build installed and this one doesn't have. del doesn't report a file that is in use.
for %%f in ("%TARGET%\*.dll" "%TARGET%\*.pdb") do if not exist "%%~nxf" (
  del "%%f"
  if exist "%%f" set FAILED=1
)
for %%f in (*.dll *.pdb) do if /i not "%%~nf"=="%RUNTIME%" copy /y "%%f" "%TARGET%" >nul || set FAILED=1
if defined FAILED (
  rem  In this format Visual Studio shows it as a build warning
  echo DevDeploy4.bat : warning AW0001: The LINQPad driver was not fully installed. Close LINQPad and build again.
  exit /b 0
)
echo Installed the LINQPad driver in %TARGET%
