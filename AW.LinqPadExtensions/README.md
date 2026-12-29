# AW.LinqPadExtensions

Shows the controls of [AW.Winforms.Helpers](../AW.Winforms.Helpers/README.md) in LINQPad 5's output. It works with any data and doesn't need LLBLGen Pro. For screenshots, see the [wiki](https://github.com/JeremyThomas/rapiddevbookcode/wiki/LINQPadCustomVisualizer).

| Method | Shows |
|---|---|
| `DisplayInGrid` | A paged grid with filtering, sorting, editing and export |
| `DisplayHierarchyInTree` | A tree and grid for self-referencing data, such as employees and managers |
| `Inspect` | The properties of an object and the objects it refers to |

They are extension methods in the `LINQPad` namespace, so queries don't need a `using`. These work with LINQPad's own LINQ to SQL connection to Northwind:

```csharp
Customers.DisplayInGrid();
Customers.Where(c => c.City == "London").DisplayInGrid(this); // "this" lets the grid save changes
Employees.DisplayHierarchyInTree("EmployeeID", "ReportsTo", "FirstName");
Customers.First().Inspect();
```

To save changes in other kinds of data, pass an `IDataEditorPersister`. For LLBLGen entities, use the [LINQPad driver](../AW.LLBLGen.DataContextDriver/README.md). It includes this project and has versions of these methods that save entities.

## Installing

You only need this for connections that don't use the LINQPad driver.

A build runs `DevDeployE.bat`, which copies the DLLs to `Documents\LINQPad Plugins` in your user profile. LINQPad makes the DLLs in its plug-ins folder available to every query.

- Close LINQPad first if it has used the extensions, as it locks the files.
- If Windows keeps your Documents folder somewhere else, such as in OneDrive, LINQPad looks there instead. Copy the DLLs yourself, or set the plug-ins folder in LINQPad's preferences.
- To build without installing, see [AGENTS.md](../AGENTS.md#build).

## Adding a visualizer

Pass any WinForms control to `CustomVisualizers.DisplayControl`, as the methods in `CustomVisualizers.cs` do. If it needs LLBLGen, add it to `CustomVisualizers.cs` in the driver instead.
