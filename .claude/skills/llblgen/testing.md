# Testing

The commands, databases and test DLLs are in `AGENTS.md`. AdventureWorks is case-sensitive.

## AW.Tests

Expected on 5.0 to 5.3: 246 passed, 3 skipped. Compare the names, not only the numbers.

No failures are known on 5.0 to 5.3. When a branch has one that can't be fixed, add a line here that starts with `- ` and the test name in backticks. `Ancillary\Invoke-Tests.ps1` reads those lines.

Tests for bugs in LLBLGen are in the category `LLBLGen bug`. Their `LLBLGen` property has the version the bug was found in, where it is known. A query that still doesn't work is in `LLBLGenBug.AssertStillFails`, so the test passes with the bug and fails on the first version without it. Then check the query's result instead, and update [queries.md](queries.md).

Skipped: `LoadConfigurationTest`, `SerializeSettingsToCSharpTest`, `VisualStudioDataConnectionDialogTest`.

When you fix one, remove it from this list on the same branch.

## AW.Web.Tests

Expect 28 passed. `WcfHostTests` saves and deletes, in a temporary copy of the worktree's Northwind. The others only read.

The generated SQL has the catalog name of the model, so another database in the connection string isn't enough to use a copy. The `App.config` files of the WCF hosts have an empty `sqlServerCatalogNameOverwrites` entry for that. So do the ones of `AW.Test` and `AW.DebugVisualizers.Tests`, and `WebSite.cs` adds it to the copies of the Northwind sites.

## AW.DebugVisualizers.Tests

Expect 46 passed.

The tests in the category `LDAP`, here and in `AW.Tests`, use the public server ldap.forumsys.com. They are skipped when it can't be reached.

## AW.NetStandard.Tests

Only from 5.3. Expect 111 passed. It runs the .NET Standard build of the models and helpers on .NET 10, and compares `AW.Helper/NetStandard/ListBindingHelper.cs` with the one in Windows Forms.

## LINQPad driver

`LPRunTest` runs the `.linq` files in `LPRun` through LINQPad 5's `LPRun.exe`, so it tests the driver in the real host. Expect 25 passed.

- The Northwind connections use the worktree's copy: `LPRunTest` fills in the connection string, and `LPRun/Northwind.config` has the catalog overwrite.
- Each file compares its results with expected values. Some differ by LLBLGen version: see the constants in `LPRunTest.cs`. They conflict when you merge 5.1 into 5.2; keep the 5.2 values.
- Don't put the model DLLs in the same folder as another `LINQPad.exe`. `LPRun` then exits with 0 without running the query.

## LINQPad 8 and 9 driver

Only from 5.3. Expect 55 passed, or 37 passed and 18 skipped without LINQPad 8. `LPRun8Test` and `LPRun9Test` in `AW.LLBLGen.LINQPadDriver.NetCore.Tests` run the same queries as the tests for LINQPad 5, which are in `LPRunTest`. The other classes don't need LINQPad.

- LINQPad 8 can be the [portable version](https://www.linqpad.net/LINQPad8.aspx). Set the environment variable `LINQPad8Folder` to its folder. `LINQPad9Folder` does the same for LINQPad 9.
- The tests are on .NET 9, the last that LINQPad 8 can load.
- `ArrayContains.linq` checks that `Contains` on an array works. See [linqpad-driver.md](linqpad-driver.md#linqpad-8-and-9).
- `LPRun9` can't run LINQPad's own Schema Explorer code or show SQL or a grid, so `Schema.linq`, `SqlTranslation.linq` and `SaveChanges.linq` call the driver directly. `Controls.linq` makes the driver's controls, but gets the data written. Look at those in LINQPad itself when you change them.
