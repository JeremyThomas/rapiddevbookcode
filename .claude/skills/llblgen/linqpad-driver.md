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
