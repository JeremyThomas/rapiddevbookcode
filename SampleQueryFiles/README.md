# Sample queries

Two kinds of files:

- `.linq` files are for LINQPad.
- `.cs` files are scripts for the `QueryRunner` control in [AW.Winforms.Helpers](../AW.Winforms.Helpers/README.md).

> **Most of these are old.** They were written for LLBLGen Pro 2.6 and 3, and show what is possible rather than run as they are. For queries that are tested, see `AW.LLBLGen.DataContextDriver.Tests/LPRun`.

## Using a LINQPad sample

1. Install the [LINQPad driver](../AW.LLBLGen.DataContextDriver/README.md) and add a connection to the model. Samples starting with `LLBL_AW` use [AdventureWorks](../AW.Data/README.md).
2. Open the sample and choose your connection, as the one saved in the file has paths of another computer.
3. In the query's properties, remove references to DLLs that aren't found. The driver adds the ones it needs.
4. Replace methods that have been renamed:

| In the sample | Now |
|---|---|
| `ShowInGrid`, `ShowSelfServicingInGrid` | `DisplayInGrid` |
| `ShowHierarchyInTree` | `DisplayHierarchyInTree` |

These are described in [AW.LinqPadExtensions](../AW.LinqPadExtensions/README.md).

The two `LLBL Project` samples read a model with the designer's DLLs instead of querying a database. They are for the `.lgp` files of LLBLGen Pro 2.6.

## Adding a sample

LINQPad saves the connection in the file, and this repository is public. Before you commit a sample, open it in a text editor and check that it has no password, private server name or employer's code.
