# AW.Winforms.Helpers

WinForms controls and helpers for showing and editing data. They are used by the book's application, the LINQPad driver, the debugger visualizers and the entity browser.

This project knows nothing about LLBLGen Pro. Anything that does goes in `AW.Winforms.Helpers.LLBL`, which is also described here.

## Main controls

| Control | Purpose | Guide |
|---|---|---|
| `GridDataEditor` | Paged grid with filtering, sorting, editing and export | [wiki](https://github.com/JeremyThomas/rapiddevbookcode/wiki/GridDataEditor) |
| `HierarchyEditor` | Tree and grid for self-referencing data, such as employees and managers | [wiki](https://github.com/JeremyThomas/rapiddevbookcode/wiki/LINQPadHierarchyEditor) |
| `DataTreeView` | The data-bound tree in `HierarchyEditor` | [wiki](https://github.com/JeremyThomas/rapiddevbookcode/wiki/Controls) |
| `FrmEntityViewer` | Object inspector | [wiki](https://github.com/JeremyThomas/rapiddevbookcode/wiki/ObjectInspector) |
| `QueryRunner` | Runs C# query scripts | [wiki](https://github.com/JeremyThomas/rapiddevbookcode/wiki/Controls) |
| `CSharpEditor` | C# editor with completion | |

In `AW.Winforms.Helpers.LLBL`:

| Control | Purpose | Guide |
|---|---|---|
| `UsrCntrlEntityExplorer` | Browse and edit all the entities of a model | [wiki](https://github.com/JeremyThomas/rapiddevbookcode/wiki/EntityDataBrowser) |
| `FrmEntitiesAndFields` | Tree of a model's entities and fields | |
| `FrmLLBLEntityViewer` | Object inspector with a tab for entity members | |

## Using the grid

```csharp
// View only
FrmDataEditor.CreateDataViewForm(items).ShowDialog();

// Edit SelfServicing entities, 30 to a page
FrmDataEditor.CreateDataEditorForm(customers, new DataEditorLLBLSelfServicingPersister(), 30).ShowDialog();
```

The grid saves through an `IDataEditorPersister`, so it doesn't depend on a data access library. Implementations are in `AW.Helper` (LINQ to SQL) and `AW.Helper.LLBL` (SelfServicing, Adapter and data scopes). To support another library, write one of these rather than changing the grid.

Clicking a column header sorts the current page, not all the data.

## The AdvancedDataGridView DLL

The grid is based on ADGV. The .NET Framework build uses the copy in `Lib`. Don't replace it with the NuGet package:

- It has members that the package doesn't have, such as `DefaultCellBehavior`.
- It is signed. The assemblies here are signed too, and on .NET Framework those can only reference signed ones.

The .NET build, which is there from 5.3, uses the NuGet package of [the ADGV that is still developed](https://github.com/davidegironi/advanceddatagridview). `NetCore/AdvancedDataGridView.cs` gives it the members of the copy in `Lib`.

The two write different filter texts for the same choice. `ObjectListView` understands both, and `FilterTextTests` in `ObjectListView.Test` has examples of them. The package leaves the fraction of a second out of dates and times, so `ObjectListView` compares only whole seconds if the text has no fraction.
