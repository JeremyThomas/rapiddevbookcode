# LINQPad driver

`AW.LLBLGen.DataContextDriver` builds `AW.LLBLGen.LINQPadDriver.dll`, one LINQPad 5 driver for models of any LLBLGen version from 4.2. Until it replaced them, each version had its own `AW.LLBLGen.DataContextDriver.5N`.

It works because of three rules:

- **Compile it with the oldest version.** `DevDeploy4.bat` therefore only installs builds of `LLBL_Pro_v5.0`. Keep the source the same on every branch, so that the tests there cover it.
- **Don't ship `SD.LLBLGen.Pro.ORMSupportClasses.dll` with it.** Queries use the copy beside the model either way, but the Schema Explorer and the connection dialog would use the one beside the driver. The schema is then empty, without an error.
- **Use only runtime members that are the same in all versions.** This also applies to the `AW.Helper.LLBL` and `AW.Winforms.Helpers.LLBL` code that it calls.

Members that differ:

| Member | Difference | Instead |
|---|---|---|
| `RelationCollection`, `PrefetchPath2`, `SortExpression` | No longer derive from `CollectionBase` from 5.3. Code compiled with 5.0 crashes with an `AccessViolationException` | The interface, such as `IRelationCollection` |
| `LinqUtils.CreateEntityInstanceFromEntityType` | Extra parameter from 5.9 | `EntityHelper.CreateEntity` |
| `RelationCollection.AddRange` | Other parameter type in 4.2 | `Add` in a loop |
| `DataAccessAdapterBase.GetFieldPersistenceInfo` | Gone from 5.8 | `EntityHelper.GetFieldPersistenceInfo`, which falls back to private fields |
| `PrefetchExtensions.With` for `IQueryable` | LLBLGen has its own from 5.7, in the same namespace, so calls are ambiguous | Remove ours in the branches from 5.7 |

LINQPad calls the driver in four kinds of AppDomain, so a query that works doesn't show that the rest does:

| Used for | Base folder | LLBLGen runtime |
|---|---|---|
| Queries | LINQPad's | The model's, any version |
| Schema Explorer and testing a connection | The model's | .NET finds the model's but rejects it if the version differs, so `AddModelAssemblyResolver` returns it |
| Connection dialog | The driver's | None |
| LINQPad's main window, such as `GetIDbConnection` | The driver's | None. Don't load the model's, as that locks its DLLs until LINQPad closes |

To test the schema, use LINQPad's `StaticSchemaNode`, as `Schema.linq` does. Calling `GetSchema` directly uses the wrong AppDomain and passes when the Schema Explorer fails.

In the connection dialog, refer to runtime types by name. LINQPad uses that class before a model is loaded.

In a query, LINQPad uses the `AW.Helper` DLLs beside the model, not the driver's. So the driver can't call a helper method that an older model's copy lacks.

The model's folder must also have the LLBLGen runtime. The output folder of a .NET Standard class library doesn't, so choose the model in the output folder of an application or test project that uses it.

## LINQPad 9

Only from 5.3. `AW.LLBLGen.LINQPad9Driver` is a separate driver on .NET 8, for models of LLBLGen 5.3 and later. It compiles some files of the LINQPad 5 driver too, so a change to those needs the tests of both. The rules for members that differ between versions apply here as well, but the ones about the runtime don't:

- **Ship `SD.LLBLGen.Pro.ORMSupportClasses.dll` with it.** LINQPad 9 uses the highest version of each assembly, so a newer model gets its own.
- **Don't ship `SD.LLBLGen.Pro.DQE.SqlServer.dll`.** LINQPad then used it with the 5.12 runtime of a model, and the SQL had `LIMIT` in it. The driver loads the one beside the model, with its full path, as the name alone can give null.
- The runtime reads no config file on .NET. `LLBLGenConfigurator` gives it the settings, through reflection because the type is in the DQE.
- From LLBLGen 5.7 the driver leaves `AW.Helper.LLBL` out of queries, so that `With` isn't ambiguous.
- C# 14 chooses `MemoryExtensions.Contains` for `array.Contains(x)`, and LLBLGen before 5.12.2 then throws a `NotSupportedException`. The driver gives queries its own `Contains` for arrays (`ArrayExtensions`), which C# prefers. LLBLGen only looks at the name of the method, so it makes an `IN` of it. Other code in C# 14 still has the problem: use a `List` or `Enumerable.Contains` there.
- `LINQPad.Reference` only has reference assemblies. A unit test can't use a type that derives from or has LINQPad's types, so test those through `LPRun9`.
- In the dialog, bind a `ComboBox` to `SelectedValue`. With `SelectedItem` it can show nothing although it has an item.
