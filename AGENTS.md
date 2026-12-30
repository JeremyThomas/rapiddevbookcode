# RapidDevBookCode

Example code for the book *Rapid C# Windows Development*, grown into a test bed for LLBLGen Pro: a LINQPad driver, debugger visualizers, an entity browser and WinForms controls. .NET Framework 4.8, MSTest 4. Supported tools are Visual Studio 2026, LINQPad 5 and, from 5.3, LINQPad 8 and 9.

## Branches

- There is one long-lived branch per LLBLGen Pro version, such as `LLBL_Pro_v5.2`. They differ only in what the LLBLGen version requires.
- Make a fix on the oldest branch it applies to, then merge upwards one version at a time (5.0 into 5.1, 5.1 into 5.2, and so on). Never merge a newer branch into an older one.
- When a merge conflicts on version numbers or generated code, keep the newer branch's side.
- Keep this file and `.claude/skills` the same on every branch. Say which versions a fact applies to instead of writing it for one branch.

## Projects

| Folder | Contents |
|---|---|
| `AW.Data` | AdventureWorks model, SelfServicing. Mostly generated |
| `Northwind/DAL` | Northwind model, Adapter. Mostly generated |
| `AW.Helper`, `AW.Helper.LLBL` | General and LLBLGen helpers |
| `AW.Winforms.Helpers`, `AW.Winforms.Helpers.LLBL` | Controls, grid editor, entity browser |
| `AW.LLBLGen.DataContextDriver` | LINQPad 5 driver |
| `AW.LLBLGen.LINQPadDriver.NetCore` | From 5.3: LINQPad 8 and 9 driver, on .NET 8 |
| `AW.LLBLGen.Plugins` | LLBLGen designer plug-in |
| `AW.DebugVisualizers` | Visual Studio debugger visualizers |
| `AW.Win` | The book's application |
| `AW.Web.Tests` | Playwright tests of the web applications, and tests of the Northwind WCF hosts |
| `AW.NetStandard.Tests` | From 5.3: tests of the .NET Standard build of the models and helpers, on .NET 10 |

The projects in the solutions are SDK-style:

- `Directory.Build.props` has the shared settings, `Directory.Build.targets` tells Visual Studio which projects have no tests, `Directory.Packages.props` has the package versions and the LLBLGen version (`LLBLGenVersion`). A `PackageReference` in a project has no version.
- New source files are part of the build without being listed. To leave one out, use `Compile Remove`.
- From 5.3, the helpers and the SQL Server models also target `netstandard2.0`, as LLBLGen does from that version. That build is in `bin\Debug\netstandard2.0`, and the .NET Framework one stays in `bin\Debug`. What it leaves out is in the project files.
- From 5.3, `ObjectListView` and the WinForms helpers also target `net8.0-windows`, for the LINQPad 8 and 9 driver. `AW.Winforms.Helpers/NetCore` has replacements for what .NET doesn't have.
- `AW.Helper/NetStandard` has replacements for what .NET Standard doesn't have. They are empty in the .NET Framework build. The source of the helpers is the same on every branch, except that `NumericConverters.cs` has one more class from 5.2, so change it on the oldest one, even for .NET Standard.
- The web applications use the community `MSBuild.SDK.SystemWeb`, with its version in `global.json`. List new static files, scripts and views as `Content` if a pattern in the project doesn't cover them, or they aren't published.
- `AW.WebDbEditor` is a website without a project file, and has a `packages.config`.
- `AW.Business` is old-style and in no solution, so nothing builds it.
- `Lib/Test/NUnitForms.dll` is a modified build. Its source was in `nunitforms`, which is only in the Git history since December 2026.

Before you change a model, regenerate code, move to another LLBLGen version or write an LLBLGen query, read the skill in `.claude/skills/llblgen`.

## Build

In Git Bash, set `MSYS2_ARG_CONV_EXCL='*'` first. `MSBuild.exe` is the one from Visual Studio 2026.

```
MSBuild "AW with Everything.slnx" -t:Restore -p:RestorePackagesConfig=true
MSBuild "AW with Everything.slnx" -m -p:DeployPlugin=false
```

- `DeployPlugin=false` stops the build from installing the LINQPad driver, the LINQPad extensions and the designer plug-in on your machine.
- `RestorePackagesConfig` is for the `AW.WebDbEditor` website.
- `Directory.Solution.targets` restores the packages of the `AW.WebDbEditor` website and copies its `.refresh` DLLs. Visual Studio does that itself and ignores the file.
- `AW.LLBLGen.Plugins` needs the LLBLGen Pro designer of the branch's version. Without it the project builds an empty assembly and gives a warning, or only a message with `-p:DeployPlugin=false`.
- The solutions build without warnings. The GitHub build treats warnings as errors.
- `.github/workflows/build.yml` builds that solution on GitHub and runs the tests that need no database or only Northwind.

## Test

Build with MSBuild, as `dotnet build` can't build the projects. Then:

```
Ancillary\Invoke-Tests.ps1
Ancillary\Invoke-Tests.ps1 -NoDatabase
Ancillary\Invoke-Tests.ps1 -NoDatabase -Northwind
Ancillary\Invoke-Tests.ps1 -Project AW.Test -Filter 'TestCategory=LLBLGen bug'
```

It runs the DLLs one at a time and only fails for a test that isn't a known failure. If you run `vstest.console.exe` yourself, use `/InIsolation`, or the tests can't find their `app.config` and most of them fail. `dotnet test <project> --no-build` works too.


| Project | DLL | Needs |
|---|---|---|
| `AW.Test` | `AW.Tests.dll` | AdventureWorks, Northwind |
| `AW.Win.Tests` | `AW.Win.Tests.dll` | AdventureWorks |
| `AW.Web.Tests` | `AW.Web.Tests.dll` | AdventureWorks, Northwind, IIS Express, Edge |
| `AW.LLBLGen.DataContextDriver.Tests` | `AW.LLBLGen.DataContextDriver.Tests.dll` | AdventureWorks, Northwind, LINQPad 5 |
| `AW.LLBLGen.LINQPadDriver.NetCore.Tests` (from 5.3) | `AW.LLBLGen.LINQPadDriver.NetCore.Tests.dll` | AdventureWorks, Northwind, LINQPad 9, and LINQPad 8 if it is there |
| `AW.DebugVisualizers.Tests` | `AW.DebugVisualizers.Tests.dll` | AdventureWorks, Northwind |
| `AW.NetStandard.Tests` (from 5.3) | `AW.NetStandard.Tests.dll` | AdventureWorks, Northwind |
| `ObjectListView.Test` (NUnit) | `ObjectListView.Test.dll` | |

- The databases are on `(localdb)\MSSQLLocalDB`. Run one test DLL at a time, also across worktrees, as they share AdventureWorks.
- Each worktree has its own Northwind for the tests, `Databases/Local/NORTHWND.MDF`. `NorthwindDatabase` in `AW.Test.Helper` copies it from `Databases/NORTHWND.MDF` if it isn't there, and Git ignores it. Never attach the original, as LocalDB upgrades it. No test uses the shared database `Northwind`.
- To start again with a new Northwind, run `DROP DATABASE [<full path of the file>]` on LocalDB, which deletes the file too.
- No test is known to fail on 5.0 to 5.3. `.claude/skills/llblgen/testing.md` has the expected results, and how the tests for LLBLGen bugs work.
- `AW.Web.Tests` runs copies of the sites, in its `bin\Debug\Sites`, with the connection string changed to LocalDB. It runs copies of the Northwind WCF hosts too.
- Put `[TestCategory("No database")]` on a test class or method that needs no database, so that the build on GitHub runs it. Use `Northwind` for one that needs only that database, and get the connection string from `NorthwindDatabase`. Tests fall back to any LocalDB instance they can find, so passing with a wrong connection string proves nothing.
- Tests must not wait for a person. Show dialogs through `ModalFormRunner` in `AW.Test.Helper`.

## Files

- `/Ancillary` is ignored by Git, but files in it are tracked. Add a new one with `git add -f`.
- `Lib/AdvancedDataGridView.dll` is a custom signed build. Don't replace it with the NuGet package, which only the .NET build uses.
- Keep a file's line endings. Some project files have mixed ones, so use `sed -b` on Windows.
- This repository is public: no passwords, private server names or code from an employer.
