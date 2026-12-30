# LINQPad 8 and 9 driver

Query an LLBLGen Pro model in LINQPad 8 or 9, on Windows. The driver works with models of LLBLGen 5.3 and later, both SelfServicing and Adapter, on SQL Server. It has been tried with 5.3 and 5.12. For LINQPad 5, or older models, use the [LINQPad 5 driver](../AW.LLBLGen.DataContextDriver/README.md).

It doesn't have everything the LINQPad 5 driver has:

- In the grid, no printing and no query runner. **View as C#** shows the code as text.
- No other databases than SQL Server, and only through `System.Data.SqlClient`.
- Not in LINQPad's list of drivers yet.

## Installing

Get the `.lpx6` file from the [releases](https://github.com/JeremyThomas/rapiddevbookcode/releases), if there is one, or build it. It is then in `bin\Release`:

```powershell
MSBuild AW.LLBLGen.LINQPadDriver.NetCore.csproj -restore -t:PackDriver -p:Configuration=Release
```

In LINQPad, choose **Add connection**, **View more drivers**, **Install driver from .LPX6 file**, and select it. LINQPad then asks to download the packages that the driver needs. One is the LLBLGen runtime, which isn't in the file because of its licence.

You can also copy the content of `bin\Debug` to `%LOCALAPPDATA%\LINQPad\Drivers\DataContext\NetCore\AW.LLBLGen.LINQPadDriver.NetCore`.

## Adding a connection

In LINQPad, choose **Add connection**, then **LLBLGen Pro 5.3 and later (AW)**:

1. Choose the assembly with your `LinqMetaData` class. SelfServicing needs no other assembly.
2. For Adapter, also choose the assembly with your `DataAccessAdapter`, or a class with a static method that makes an adapter from a connection string.
3. Enter a connection string, or choose the application's config file that has it.

Choose the model **in the output folder of a .NET application or test project**. The folder must also have the LLBLGen runtime and `SD.LLBLGen.Pro.DQE.SqlServer.dll`. The output folder of a class library often doesn't, and a .NET Framework build doesn't work.

LLBLGen doesn't read config files on .NET, so the driver does. From a `.config` file it uses the connection strings and the catalog and schema name overwrites for SQL Server, and from a JSON file only the connection strings.

## Using it

Query the entities as in any LINQPad connection:

```csharp
Customer.Where(c => c.City == "London")
```

To edit entities, show them in a grid, with the grid button on LINQPad's toolbar or with `DisplayInGrid`:

```csharp
Customer.Where(c => c.City == "London").DisplayInGrid()
```

This needs whole entities, as LLBLGen can't save a projection such as `select new {...}`. The edits aren't in a transaction of your query. In the connection dialog you choose the grid for LINQPad's grid button, and `DisplayInGrid` always uses the driver's:

| Grid | Editing |
|---|---|
| The driver's, which is the default | In every edition of LINQPad. Choose **Save** on its toolbar |
| LINQPad's | Only in the Premium edition, after you click **Edit Data** |

You can also show:

| Query | Shows |
|---|---|
| `this.Explore()` | All entities in a tree, with their rows in a grid |
| `Employee.ToList().DisplayHierarchyInTree("EmployeeId", "ReportsTo", "LastName")` | Rows that have a parent, in a tree |
| `Customer.First().Inspect()` | The properties of an object, and the objects it refers to |

These need Windows, and LINQPad's window: `LPRun` writes the data instead.

## Code

The driver shares the schema, SQL, settings and grid code with the LINQPad 5 driver: see the linked files in the project file. What is different is here:

| File | What |
|---|---|
| `LLBLGenStaticDriver.cs` | The driver: what LINQPad calls |
| `ConnectionDialog.xaml`, `ConnectionViewModel.cs` | The connection dialog |
| `ModelInspector.cs` | Finds the types in a model, in an `AssemblyLoadContext` |
| `EntitySaveChangesAdapter.cs` | Saves what is edited in LINQPad's own grid |
| `ArrayExtensions.cs` | Makes `Contains` on an array work in queries, for LLBLGen before 5.12.2 |
| `LLBLGenSettings.cs`, `LLBLGenConfigurator.cs` | Read the config file, and give the settings to LLBLGen |

Before you change the driver, read [linqpad-driver.md](../.claude/skills/llblgen/linqpad-driver.md#linqpad-8-and-9). The tests are in `AW.LLBLGen.LINQPadDriver.NetCore.Tests`: see [testing.md](../.claude/skills/llblgen/testing.md#linqpad-8-and-9-driver).
