<#
.SYNOPSIS
  Builds a debugger visualizer and copies it to the user's VS 2026 Visualizers folder.
.DESCRIPTION
  Called by the DebugDeploy and MergeAndDeploy batch files of the visualizer projects.
  Since VS 2019 the debugger side is loaded from Visualizers, but the side that runs in the .NET Framework program being
  debugged is loaded from Visualizers\net2.0. Both sides are in the same assembly, so it is copied to both folders.
  See https://learn.microsoft.com/visualstudio/debugger/how-to-install-a-visualizer
.PARAMETER MergedName
  Merge the visualizer and its dependencies (except CSScriptLibrary) into a single exe with this name. Without it the files are copied separately.
.PARAMETER VisualizersDir
  Overrides the destination, e.g. for testing.
#>
param(
  [Parameter(Mandatory = $true)] [string] $Project,
  [string] $Configuration = 'Release',
  [string] $MergedName,
  [string] $VisualizersDir
)
$ErrorActionPreference = 'Stop'
$vsMajorVersion = 18 # VS 2026

# Not listed: Microsoft.VisualStudio.DebuggerVisualizers, which VS supplies, and ReportViewer, which is only used for reports.
$dependencies = 'AW.Helper', 'AW.Winforms.Helpers', 'Dynamic', 'ObjectListView', 'sliver.Windows.Forms.StateBrowser', 'Humanizer',
  'AdvancedDataGridView', 'FastColoredTextBox'
# Used to run scripts in the query runner. Can't be merged because it references Mono.Posix, which it doesn't come with.
$unmergeable = 'CSScriptLibrary'

$root = Split-Path $PSScriptRoot
$Project = (Resolve-Path $Project).Path

if (-not $VisualizersDir) {
  # Not %USERPROFILE%\Documents, because Documents can be redirected, e.g. to OneDrive
  $userDir = Join-Path ([Environment]::GetFolderPath('MyDocuments')) "Visual Studio $vsMajorVersion"
  if (-not (Test-Path $userDir)) { throw "$userDir not found. Has VS 2026 been run?" }
  $VisualizersDir = Join-Path $userDir 'Visualizers'
}

$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$msbuild = & $vswhere -version "[$vsMajorVersion.0,$($vsMajorVersion + 1).0)" -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\Current\Bin\MSBuild.exe' | Select-Object -First 1
if (-not $msbuild) { throw 'VS 2026 MSBuild not found' }

# The trailing backslash is doubled so that it doesn't escape the closing quote
$properties = "-p:Configuration=$Configuration", "-p:SolutionDir=$root\\"
& $msbuild $Project -restore -p:RestorePackagesConfig=true @properties -v:minimal -nologo
if ($LASTEXITCODE) { throw "Build failed: $LASTEXITCODE" }
$target = (& $msbuild $Project -getProperty:TargetPath @properties | Out-String).Trim()
$outputDir = Split-Path $target

$dependencyFiles = $dependencies | ForEach-Object { Join-Path $outputDir "$_.dll" }
$unmergeableFile = Join-Path $outputDir "$unmergeable.dll"
if ($MergedName) {
  $merged = Join-Path $outputDir "$MergedName.exe"
  $ilMerge = Get-ChildItem (Join-Path $root 'packages\ILMerge.*\tools') -Recurse -Filter ILMerge.exe | Select-Object -Last 1
  if (-not $ilMerge) { throw 'The ILMerge package was not found' }
  $framework = Join-Path ${env:ProgramFiles(x86)} 'Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
  & $ilMerge.FullName "/out:$merged" "/targetplatform:v4,$framework" "/lib:$outputDir" "/keyfile:$PSScriptRoot\AdventureWorks.snk" $target @dependencyFiles
  if ($LASTEXITCODE) { throw "ILMerge failed: $LASTEXITCODE" }
  $files = @($merged, $unmergeableFile)
}
else {
  $files = @($target) + $dependencyFiles + $unmergeableFile
  $files += $files | ForEach-Object { [IO.Path]::ChangeExtension($_, 'pdb') } | Where-Object { Test-Path $_ }
}

# The debugger would list the visualizers of both
if ($MergedName -and (Test-Path (Join-Path $VisualizersDir (Split-Path $target -Leaf)))) {
  Write-Warning "The separate files from DebugDeploy are also in $VisualizersDir, so the visualizer will be listed twice"
}

foreach ($dir in $VisualizersDir, (Join-Path $VisualizersDir 'net2.0')) {
  New-Item -ItemType Directory -Force $dir | Out-Null
  try { Copy-Item $files $dir -Force }
  catch [IO.IOException] { throw "Could not copy to $dir. Close Visual Studio if it has used the visualizer. $_" }
  Write-Host "Copied $($files.Count) file(s) to $dir"
}
