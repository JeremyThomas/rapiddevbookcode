# LINQPad 9 driver

Query an LLBLGen Pro model in LINQPad 9. The driver works with models of LLBLGen 5.3 and later, both SelfServicing and Adapter, on SQL Server. It has been tried with 5.3 and 5.12. For LINQPad 5, or older models, use the [LINQPad 5 driver](../AW.LLBLGen.DataContextDriver/README.md).

It doesn't have everything the LINQPad 5 driver has:

- No entity explorer, `DisplayHierarchyInTree`, `Inspect` or paged grid. To edit entities, it uses LINQPad's own grid.
- No other databases than SQL Server, and only through `System.Data.SqlClient`.
- There is no release yet.

## Installing

Build the `.lpx6` file, in `bin\Release`:

```powershell
MSBuild AW.LLBLGen.LINQPad9Driver.csproj -restore -t:PackDriver -p:Configuration=Release
```

In LINQPad 9, choose **Add connection**, **View more drivers**, **Install driver from .LPX6 file**, and select it. You can also copy the content of `bin\Debug` to `%LOCALAPPDATA%\LINQPad\Drivers\DataContext\NetCore\AW.LLBLGen.LINQPad9Driver`.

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

To edit entities, show them in LINQPad's grid, with the grid button on LINQPad's toolbar or with `DisplayInGrid`:

```csharp
Customer.Where(c => c.City == "London").DisplayInGrid()
```

You can change, add and delete rows after you click `Edit Data` above the grid. LINQPad only allows that in its Premium edition; in the others the grid is read-only. This needs whole entities, as LLBLGen can't save a projection such as `select new {...}`. The edits are saved on a connection of their own, and not in a transaction of your query.

## Code

The driver shares the schema, SQL and settings code with the LINQPad 5 driver: see the linked files in the project file. What is different is here:

| File | What |
|---|---|
| `LLBLGenStaticDriver.cs` | The driver: what LINQPad calls |
| `ConnectionDialog.xaml`, `ConnectionViewModel.cs` | The connection dialog |
| `ModelInspector.cs` | Finds the types in a model, in an `AssemblyLoadContext` |
| `EntitySaveChangesAdapter.cs`, `GridExtensions.cs` | Save what is edited in LINQPad's grid, and `DisplayInGrid` |
| `ArrayExtensions.cs` | Makes `Contains` on an array work in queries, for LLBLGen before 5.12.2 |
| `LLBLGenSettings.cs`, `LLBLGenConfigurator.cs` | Read the config file, and give the settings to LLBLGen |

Before you change the driver, read [linqpad-driver.md](../.claude/skills/llblgen/linqpad-driver.md#linqpad-9). The tests are in `AW.LLBLGen.LINQPad9Driver.Tests`: see [testing.md](../.claude/skills/llblgen/testing.md#linqpad-9-driver).
