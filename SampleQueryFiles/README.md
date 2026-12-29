# Sample queries

Two kinds of files:

- `.linq` files are for LINQPad.
- `.cs` files are scripts for the `QueryRunner` control in [AW.Winforms.Helpers](../AW.Winforms.Helpers/README.md).

They use databases on `(localdb)\MSSQLLocalDB`: AdventureWorks, Northwind, or the Nutshell database that comes with LINQPad. Queries that run as tests are in `AW.LLBLGen.DataContextDriver.Tests/LPRun`.

## Using a LINQPad sample

Build the solution first (Debug), as samples use DLLs from the `bin` folders.

| Samples | Need |
|---|---|
| `LLBL_*`, `ShowEntitiesAndFields`, `EditInDataGridView - Northwind - Contacts` | The [LINQPad driver](../AW.LLBLGen.DataContextDriver/README.md) and a connection to the LLBLGen model |
| `LINQToSQL_*`, `EditInDataGridView AddressType`, the other Northwind ones | [AW.LinqPadExtensions](../AW.LinqPadExtensions/README.md) |
| `NutShell` | AW.LinqPadExtensions. LINQPad creates the database file, `%APPDATA%\LINQPad\Nutshell.mdf`, when it starts |
| `LLBL Project Entity Table Mapping` | Nothing else. It reads [`AW.llblgenproj`](../Ancillary/AW.llblgenproj) as XML |
| `LLBL Project Inspector` | AW.LinqPadExtensions, and the LLBLGen Pro v5.0 designer installed in its default folder. It loads the project with the designer's classes |

- **LLBLGen connections have full paths**, so the one saved in a sample only works if your clone is in the same folder. Otherwise choose your own connection at the top of the query.
- **LocalDB upgrades `Nutshell.mdf`** when it attaches the file, even if you only compile the query. An older SQL Server can't open it after that. To get the original back, detach the database, delete `Nutshell.mdf` and `Nutshell_log.ldf`, and restart LINQPad.

Samples from elsewhere may use old method names: `ShowInGrid` and `ShowSelfServicingInGrid` are now `DisplayInGrid`, and `ShowHierarchyInTree` is `DisplayHierarchyInTree`.

## Using a script

A script has a static method that returns the rows to show, or `null` if it opens its own window. `QueryRunner` runs the first static method it finds.

Scripts use the assemblies and connection string of the program that hosts the control. The `Northwind` ones need a host that has `Northwind.DAL`.

## Adding a sample

LINQPad saves the connection in the file, and this repository is public. Before you commit a sample, open it in a text editor and check that it has no password, private server name or employer's code.
