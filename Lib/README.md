# DLLs that aren't NuGet packages

Everything else comes from NuGet, with its version in `Directory.Packages.props`. We looked for packages for the DLLs here in December 2026, and these are the reasons to keep them.

| DLL | Version | Used by |
|---|---|---|
| `AdvancedDataGridView.dll` | 0.1.0.10 | The WinForms helpers and `AW.Win`, on .NET Framework |
| `KorzhEasyQuery/*.dll` | 3.4.0.35, demo version | `AW.Win` |
| `SD.LLBLGen.Pro.ODataSupportClasses.dll` | 4.2 | `Northwind.DAL.Services` and its WCF host |

## AdvancedDataGridView

A build with changes of our own, signed because the assemblies that use it are. The NuGet package `DG.AdvancedDataGridView` isn't signed and has another API. Only the .NET build of the helpers uses that, from 5.3. See `AW.Winforms.Helpers/README.md`.

## EasyQuery

`FrmEasyQuery`, `FrmOrderSearch` and `FrmOrderSearch2` use it to let the user build a query, and `LinqQueryBuilder` makes an LLBLGen `IQueryable` of that. We tried version 7.5.1 of the `Korzh.EasyQuery` packages in a test program with the AdventureWorks model, on LLBLGen 5.0:

| | 3.4 | 7.5.1 |
|---|---|---|
| Load the model from `LinqMetaData` | Works | `ArgumentException`: An item with the same key has already been added |
| Load a class with one `IQueryable` of an entity | Not tried | Not finished after 12 seconds |
| Query one table | Works | Works, with plain classes that are selected from the entities |
| Join two tables | Works | Can't find connection between the two plain classes |

We don't know the cause of these errors, and didn't look for a way to make the join work.

Moving to it also means:

- Porting the three forms. The panels have other names and `DbColumn`, `DbSimpleCondition` and similar classes are gone. LINQ is in a separate package, `Korzh.EasyQuery.Linq`.
- Writing tests first, as no test opens these forms.
- Accepting the licence. Without a key it is for non-commercial use only, and may show a nag screen or have fewer features.

There is no 3.x package with the WinForms controls. The version matters more if `AW.Win` ever moves to .NET, as 7.5.1 has a build for that. A filter panel of our own may be less work then.

## SD.LLBLGen.Pro.ODataSupportClasses

We found no package for it. It was built for LLBLGen 4.2 and works with the later versions through a binding redirect for `ORMSupportClasses`.
