<#
.SYNOPSIS
  Regenerates the AW.Data and Northwind code with the LLBLGen Pro command line generator.
.DESCRIPTION
  Generates in place, then restores the App.config files, which the generator overwrites, and the project files. It
  adds every generated file to those, but the SDK already includes them and fails on duplicates.
  Review the result with git diff.
.PARAMETER Version
  The LLBLGen Pro version of the branch, such as 5.3. That designer has to be installed, and opened once to license it.
.PARAMETER Root
  The working folder to generate in. Default: the one this script is in.
.EXAMPLE
  .\Invoke-LLBLGen.ps1 -Version 5.3
#>
[CmdletBinding()]
param(
  [Parameter(Mandatory)][ValidatePattern('^\d+\.\d+$')][string]$Version,
  [string]$Root = (Join-Path $PSScriptRoot '..\..\..\..')
)
$ErrorActionPreference = 'Stop'
$Root = (Resolve-Path $Root).ProviderPath.TrimEnd('\')

$generator = Join-Path ${env:ProgramFiles(x86)} "Solutions Design\LLBLGen Pro v$Version\CliGenerator.exe"
if (-not (Test-Path $generator)) { throw "LLBLGen Pro $Version isn't installed: $generator" }

# The projects load type converters and enums from these folders, so the solution has to be built first.
$typeFiles = 'AW.Data\bin\Debug\AW.Data.dll', 'AW.Data\bin\Debug\Enums.typeimports',
  'Northwind\Dynamic Data\bin\Northwind.DAL.dll', 'Northwind\Dynamic Data\bin\Enums.typeimports'
$missing = $typeFiles | Where-Object { -not (Test-Path (Join-Path $Root $_)) }
if ($missing) { throw "Build the solution first. Missing: $($missing -join ', ')" }

# The projects name their enums by full assembly name. With the wrong version the mappings fail validation.
$references = @{ 'Ancillary\AW.llblgenproj' = $typeFiles[0]; 'Northwind\DAL\Northwind.llblgenproj' = $typeFiles[2] }
foreach ($project in $references.Keys) {
  $built = [Reflection.AssemblyName]::GetAssemblyName((Join-Path $Root $references[$project]))
  $text = [IO.File]::ReadAllText((Join-Path $Root $project))
  $wrong = [regex]::Matches($text, [regex]::Escape($built.Name) + ', Version=([\d.]+)') |
    ForEach-Object { $_.Groups[1].Value } | Where-Object { $_ -ne "$($built.Version)" } | Select-Object -Unique
  if ($wrong) { throw "$project refers to $($built.Name) version $wrong, but the built one is $($built.Version)" }
}

$restoredFiles = 'AW.Data/App.config', 'Northwind/DAL/Oracle (ODP.NET)/App.config', 'Northwind/DAL/SQL Server (SqlClient)/App.config',
  'AW.Data/AW.Data.csproj', 'Northwind/DAL/Northwind.DAL.csproj',
  'Northwind/DAL/Oracle (ODP.NET)/Northwind.DAL.Oracle.csproj', 'Northwind/DAL/SQL Server (SqlClient)/Northwind.DAL.SqlServer.csproj'
$changedFiles = git -C $Root status --porcelain -- $restoredFiles
if ($LASTEXITCODE) { throw "git status failed in $Root" }
if ($changedFiles) { throw "Commit or undo these first, as they get restored: $changedFiles" }

# An empty model name is the entity model. Dm is the derived model, which starts at 5.2.
$runs = @(
  @{ Project = 'Ancillary\AW.llblgenproj'; Models = @("m=;d=$Root\AW.Data") }
  @{ Project = 'Northwind\DAL\Northwind.llblgenproj'; Models = @("m=;d=$Root\Northwind\DAL") }
)
if (Test-Path (Join-Path $Root 'Northwind\Dm')) { $runs[1].Models += "m=Dm;d=$Root\Northwind" }

try {
  # One at a time, as the generator uses a temporary file with a fixed name.
  foreach ($run in $runs) {
    $arguments = @('-p', (Join-Path $Root $run.Project)) + ($run.Models | ForEach-Object { '-m', $_ })
    Write-Host "Generating $($run.Project)"
    $output = & $generator $arguments
    if ($LASTEXITCODE) { throw "CliGenerator failed on $($run.Project):`n$($output -join "`n")" }
  }
}
finally {
  git -C $Root checkout --quiet -- $restoredFiles
}
git -C $Root --no-pager diff --shortstat
git -C $Root status --short | Where-Object { $_ -match '^\?\?' }
