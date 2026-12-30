<#
.SYNOPSIS
  Runs the test projects one after another and compares the failures with the known ones.
.DESCRIPTION
  Build first. The known failures, if any, are the list in .claude\skills\llblgen\testing.md.
  Exits with 1 if a test fails that isn't in the list, or if a run gives no results or doesn't finish.
  Otherwise exits with 0.
.PARAMETER Project
  The projects to test. The default is all that the branch has.
.PARAMETER Filter
  A vstest filter, such as 'TestCategory=Winforms' or 'Name=GetMasterNodeTest'.
.PARAMETER NoDatabase
  Runs only the tests that need no database.
.PARAMETER Northwind
  With -NoDatabase: also runs the tests that need only the Northwind database, as the build on GitHub does.
.EXAMPLE
  Ancillary\Invoke-Tests.ps1 -Project AW.Test -Filter 'TestCategory=LLBLGen bug'
#>
[CmdletBinding()]
param(
  [ValidateSet('AW.Test', 'AW.Win.Tests', 'AW.Web.Tests', 'AW.LLBLGen.DataContextDriver.Tests', 'AW.LLBLGen.LINQPadDriver.NetCore.Tests', 'AW.DebugVisualizers.Tests', 'AW.NetStandard.Tests', 'ObjectListView.Test')]
  [string[]]$Project = @('AW.Test', 'AW.Win.Tests', 'AW.Web.Tests', 'AW.LLBLGen.DataContextDriver.Tests', 'AW.LLBLGen.LINQPadDriver.NetCore.Tests', 'AW.DebugVisualizers.Tests', 'AW.NetStandard.Tests', 'ObjectListView.Test'),
  [string]$Filter,
  [switch]$NoDatabase,
  [switch]$Northwind,
  [string]$Configuration = 'Debug',
  [string]$ResultsDirectory = (Join-Path ([IO.Path]::GetTempPath()) "rapiddevbookcode-tests-$PID")
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
if ($Northwind -and -not $NoDatabase) { throw 'Use -Northwind with -NoDatabase. Without them all the tests run.' }
if (-not $PSBoundParameters.ContainsKey('Project')) {
  # Only the branches from 5.3 have AW.LLBLGen.LINQPadDriver.NetCore.Tests and AW.NetStandard.Tests
  $Project = @($Project | Where-Object { Test-Path (Join-Path $root "$_\*.csproj") })
}
$categories = if ($Northwind) { '(TestCategory=No database|TestCategory=Northwind)' } else { 'TestCategory=No database' }

if ($NoDatabase) {
  # The others all need a database
  $Project = @($Project | Where-Object { $_ -in 'AW.Test', 'AW.Web.Tests', 'AW.LLBLGen.LINQPadDriver.NetCore.Tests', 'AW.DebugVisualizers.Tests', 'AW.NetStandard.Tests', 'ObjectListView.Test' })
}

$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$vstest = & $vswhere -latest -prerelease -version '[18.0,' -find 'Common7\IDE\CommonExtensions\Microsoft\TestWindow\vstest.console.exe' | Select-Object -First 1
if (-not $vstest) { throw 'Visual Studio 2026 with the test tools is not installed.' }

$known = @(Select-String -Path (Join-Path $root '.claude\skills\llblgen\testing.md') -Pattern '^- `(\w+)`' | ForEach-Object { $_.Matches[0].Groups[1].Value })

$failed = $false
foreach ($name in $Project) {
  $assembly = if ($name -eq 'AW.Test') { 'AW.Tests' } else { $name }
  $dll = Join-Path $root "$name\bin\$Configuration\$assembly.dll"
  if (-not (Test-Path $dll)) { throw "$dll doesn't exist. Build the solution first." }
  $trx = Join-Path $ResultsDirectory "$name.trx"
  if (Test-Path $trx) { Remove-Item $trx }

  # Without /InIsolation MSTest 4 gives the tests no AppDomain of their own, so they don't find their app.config
  $arguments = @($dll, '/InIsolation', "/ResultsDirectory:$ResultsDirectory", "/Logger:trx;LogFileName=$name.trx")
  # None of the ObjectListView tests need a database, so they don't have the category
  $filters = @(if ($NoDatabase -and $name -ne 'ObjectListView.Test') { $categories }; if ($Filter) { "($Filter)" })
  if ($filters) { $arguments += "/TestCaseFilter:$($filters -join '&')" }
  Push-Location (Split-Path $dll)
  # vstest writes to stderr when a test fails, and Windows PowerShell would stop at that
  $ErrorActionPreference = 'Continue'
  try { $output = & $vstest @arguments 2>&1 } finally { Pop-Location; $ErrorActionPreference = 'Stop' }

  $run = if (Test-Path $trx) { ([xml](Get-Content $trx -Raw -Encoding UTF8)).TestRun }
  $results = @($run.Results.UnitTestResult | Where-Object { $_ })
  # Such as a crash of the test host. The file then only has the tests that ran before it
  $runErrors = @($run.ResultSummary.RunInfos.RunInfo | Where-Object outcome -EQ 'Error')
  foreach ($runError in $runErrors) {
    $failed = $true
    "${name}: the run didn't finish. $($runError.Text)"
  }
  if (-not $results) {
    # Some projects have no test that matches a filter, but all of them have tests without one
    if ($Filter -and $run -and -not $runErrors) { "${name}: no matching tests"; continue }
    $output
    "${name}: no results"
    $failed = $true
    continue
  }
  $failures = @($results | Where-Object outcome -NotIn 'Passed', 'NotExecuted')
  $unexpected = @($failures | Where-Object testName -NotIn $known)
  $counts = "$(@($results | Where-Object outcome -EQ 'Passed').Count) passed, $($failures.Count) failed ($($unexpected.Count) not known), $(@($results | Where-Object outcome -EQ 'NotExecuted').Count) skipped"
  "${name}: $counts"
  foreach ($test in $unexpected) {
    $failed = $true
    "  $($test.testName): $($test.Output.ErrorInfo.Message)"
  }
}
"Results: $ResultsDirectory"
# Always set, as the exit code would otherwise be that of vstest, which is 1 for the known failures too
exit [int]$failed
