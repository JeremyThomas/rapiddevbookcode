# RapidDevBookCode

Example code for Joseph Chancellor's book *Rapid C# Windows Development* (2006), grown into a test bed for [LLBLGen Pro](https://www.llblgen.com), with a LINQPad driver, debugger visualizers and WinForms data controls.

The book builds a database-driven WinForms application on the AdventureWorks sample database, using version 1 of LLBLGen Pro. The code here has been moved to later versions, and its queries rewritten in LINQ with the originals kept for comparison.

## What's here

| | Code | User guide |
|---|---|---|
| **LINQPad driver**: use LLBLGen Pro entities in LINQPad 5 | [`AW.LLBLGen.DataContextDriver`](AW.LLBLGen.DataContextDriver/README.md) | [wiki](https://github.com/JeremyThomas/rapiddevbookcode/wiki/LLBL4linqpad) |
| **LINQPad visualizers**: show the controls below in LINQPad's output | [`AW.LinqPadExtensions`](AW.LinqPadExtensions/README.md) | [wiki](https://github.com/JeremyThomas/rapiddevbookcode/wiki/LINQPadCustomVisualizer) |
| **Enumerable visualizer**: view a collection in a grid while debugging | [`AW.DebugVisualizers`](AW.DebugVisualizers/README.md) | [wiki](https://github.com/JeremyThomas/rapiddevbookcode/wiki/EnumerableDebugVisualizer) |
| **Object source visualizer**: view an object as C# code while debugging | `Tools/ObjectSourceVisualizer` | [wiki](https://github.com/JeremyThomas/rapiddevbookcode/wiki/ObjectAsSourceCodeDebuggerVisualizer) |
| **WinForms controls**: data grid editor, hierarchy editor, entity explorer | [`AW.Winforms.Helpers`](AW.Winforms.Helpers/README.md) | [wiki](https://github.com/JeremyThomas/rapiddevbookcode/wiki/Controls) |
| **LLBLGen Entity Browser**: browse and edit a database through its entities | `Tools/LLBLGen.EntityBrowser` | [wiki](https://github.com/JeremyThomas/rapiddevbookcode/wiki/LLBLGen-Entity-Browser) |
| **Designer plug-in**: reset navigator names | [`AW.LLBLGen.Plugins`](AW.LLBLGen.Plugins/README.md) | |
| **The book's application** | `AW.Win` | [wiki](https://github.com/JeremyThomas/rapiddevbookcode/wiki/BookSourceCode) |
| **AdventureWorks model**: SelfServicing | [`AW.Data`](AW.Data/README.md) | |
| **Northwind model and samples**: Adapter | [`Northwind`](Northwind/README.md) | |
| **Sample queries**: for LINQPad and the `QueryRunner` control | [`SampleQueryFiles`](SampleQueryFiles/README.md) | |

The wiki was written for older versions, and some of its downloads and links were on CodePlex, which has closed.

## Branches

There is one branch for each LLBLGen Pro version, such as `LLBL_Pro_v5.0`. Use the one that matches your version. A fix is made on the oldest branch it applies to and merged into the newer ones.

The branches from 5.0 up are being brought up to date for Visual Studio 2026 and .NET Framework 4.8. Older branches still need the Visual Studio of their time.

## Building

You need:

- Visual Studio 2026 with the .NET Framework 4.8 targeting pack
- The LLBLGen Pro designer of the branch's version, but only for the `AW.LLBLGen.Plugins` project or to regenerate code

Open `AW with Everything.sln` and build. In Visual Studio this also installs what it builds: the LINQPad driver and extensions into LINQPad's folders, and the plug-in into the designer if it is there. To build without installing anything, use the command line in [AGENTS.md](AGENTS.md#build).

Smaller solutions cover one part each:

| Solution | For |
|---|---|
| `AW.sln`, `AW-NoTests.sln` | The book's application, with and without tests |
| `AW.LINQPad.sln` | LINQPad driver and visualizers |
| `AW.DebugVisualizers.sln` | Enumerable visualizer |
| `Northwind.sln` | Northwind model and samples, including the service and client projects that aren't in the main solution |

## Databases and tests

The tests use the AdventureWorks and Northwind sample databases on `(localdb)\MSSQLLocalDB`, and change data in them. Microsoft publishes scripts and backups for [AdventureWorks](https://github.com/Microsoft/sql-server-samples/releases/tag/adventureworks) and [Northwind](https://github.com/microsoft/sql-server-samples/tree/master/samples/databases/northwind-pubs). The AdventureWorks model was made from an older release, so a current one may not match it.

[AGENTS.md](AGENTS.md#test) says how to run the tests, and [testing.md](.claude/skills/llblgen/testing.md) lists those that are known to fail.

## Working on the code

- [AGENTS.md](AGENTS.md) has the rules for branches, builds, tests and files. They are for people as well as coding agents.
- [The LLBLGen guide](.claude/skills/llblgen/SKILL.md) covers regenerating code, moving to a new LLBLGen version and writing queries.

## Credits

Thanks to Joseph Chancellor for writing the book and making its code available to this project. The [book is listed here](https://www.e-booksdirectory.com/details.php?ebook=3314). Other code used is listed in [Attributions](https://github.com/JeremyThomas/rapiddevbookcode/wiki/Attributions). The license is in [license.md](license.md).
