# RapidDevBookCode

Example code for the book *Rapid C# Windows Development*, grown into a test bed for LLBLGen Pro: a LINQPad driver, debugger visualizers, an entity browser and WinForms controls. .NET Framework 4.8, MSTest 4. Supported tools are Visual Studio 2026 and LINQPad 5.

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
| `AW.LLBLGen.Plugins` | LLBLGen designer plug-in |
| `AW.DebugVisualizers` | Visual Studio debugger visualizers |
| `AW.Win` | The book's application |

The projects in `AW with Everything.sln` are SDK-style:

- `Directory.Build.props` has the shared settings, `Directory.Packages.props` the package versions and the LLBLGen version (`LLBLGenVersion`). A `PackageReference` in a project has no version.
- New source files are part of the build without being listed. To leave one out, use `Compile Remove`.
- The web applications use the community `MSBuild.SDK.SystemWeb`, with its version in `global.json`. List new static files, scripts and views as `Content` if a pattern in the project doesn't cover them, or they aren't published.
- `AW.WebDbEditor` is a website without a project file, and has a `packages.config`.
- Some projects are old-style and in no solution, or in `Northwind.sln`, which doesn't build: `AW.Business`, `EnumerableVisualizerVSPackage`, `nunitforms`, and `Business`, `Clients` and `DAL/Services.WCF.Host` in `Northwind`.

Before you change a model, regenerate code, move to another LLBLGen version or write an LLBLGen query, read the skill in `.claude/skills/llblgen`.

## Build

In Git Bash, set `MSYS2_ARG_CONV_EXCL='*'` first. `MSBuild.exe` is the one from Visual Studio 2026.

```
MSBuild "AW with Everything.sln" -t:Restore -p:RestorePackagesConfig=true
MSBuild "AW with Everything.sln" -m -p:DeployPlugin=false
```

- `DeployPlugin=false` stops the build from installing the LINQPad driver, the LINQPad extensions and the designer plug-in on your machine.
- `RestorePackagesConfig` is for the `AW.WebDbEditor` website.
- The `AW.WebDbEditor` website doesn't build from the command line in a fresh clone: MSBuild doesn't restore its ReportViewer package or copy its `.refresh` DLLs.

## Test

Run the test DLLs in `bin\Debug` with `vstest.console.exe /InIsolation`, or use `dotnet test <project> --no-build`. Without `/InIsolation` the tests can't find their `app.config` and most of them fail. `dotnet build` can't build the projects, so use MSBuild.

| Project | DLL | Needs |
|---|---|---|
| `AW.Test` | `AW.Tests.dll` | AdventureWorks |
| `AW.Win.Tests` | `AW.Win.Tests.dll` | AdventureWorks |
| `AW.LLBLGen.DataContextDriver.Tests` | `AW.LLBLGen.DataContextDriver.Tests.dll` | AdventureWorks, Northwind, LINQPad 5 |
| `AW.DebugVisualizers.Tests` | `AW.DebugVisualizers.Tests.dll` | |

- The databases are on `(localdb)\MSSQLLocalDB`. Run one test DLL at a time, as they share them.
- 14 tests in `AW.Tests` are known to fail. Compare with the list in `.claude/skills/llblgen/testing.md` before you look into a failure.
- Tests must not wait for a person. Show dialogs through `ModalFormRunner` in `AW.Test.Helper`.

## Files

- `/Ancillary` is ignored by Git, but files in it are tracked. Add a new one with `git add -f`.
- `Lib/AdvancedDataGridView.dll` is a custom signed build. Don't replace it with the NuGet package.
- Keep a file's line endings. Some project files have mixed ones, so use `sed -b` on Windows.
- This repository is public: no passwords, private server names or code from an employer.
