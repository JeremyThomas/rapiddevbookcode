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

## LINQPad's documentation

Read the page before you decompile LINQPad or decide that it can't do something.

| Page | Read it for |
|---|---|
| [Driver guide for LINQPad 6 and later](https://www.linqpad.net/DataContextDrivers8.docx) | Every method a driver can override. Written for LINQPad 8, there is none for 9. It says that everything works in the free edition, but editing in the grid doesn't |
| [Driver guide that includes LINQPad 5](https://www.linqpad.net/DataContextDrivers6.docx) | The LINQPad 5 driver |
| [Extensibility](https://www.linqpad.net/Extensibility.aspx) | Newer versions of the guides, and a sample driver |
| [Custom visualizers](https://www.linqpad.net/CustomVisualizers.aspx) | Our own controls in the results, `PanelManager` |
| [Customizing Dump](https://www.linqpad.net/CustomizingDump.aspx) | Which members are shown, `ToDump` |
| [LPRun](https://www.linqpad.net/lprun.aspx) | The command line that the tests use |
| [Editions](https://www.linqpad.net/Purchase.aspx) | What needs a licence. Check it before you build on a feature |
| [What's new in LINQPad 9](https://www.linqpad.net/LINQPad9.aspx) | Changes since the guides |

## LINQPad 8 and 9

Only from 5.3. `AW.LLBLGen.LINQPadDriver.NetCore` is a separate driver on .NET 8, for models of LLBLGen 5.3 and later. It works in LINQPad 8 and 9: LINQPad 7 has no .NET 8, and LINQPad 6 only has .NET 5. It compiles some files of the LINQPad 5 driver too, so a change to those needs the tests of both. The rules for members that differ between versions apply here as well, but the ones about the runtime don't:

- **Reference the oldest `SD.LLBLGen.Pro.ORMSupportClasses`, but don't put it in the `.lpx6` file**, as its licence is commercial. LINQPad gets it from NuGet, as it is in the driver's `.deps.json` file, and asks the user first. It uses the highest version of each assembly, so a newer model gets its own.
- **Don't ship `SD.LLBLGen.Pro.DQE.SqlServer.dll`.** LINQPad then used it with the 5.12 runtime of a model, and the SQL had `LIMIT` in it. The driver loads the one beside the model, with its full path, as the name alone can give null.
- The runtime reads no config file on .NET. `LLBLGenConfigurator` gives it the settings, through reflection because the type is in the DQE.
- From LLBLGen 5.7 the driver leaves `AW.Helper.LLBL` out of queries, so that `With` isn't ambiguous.
- C# 14 chooses `MemoryExtensions.Contains` for `array.Contains(x)`, and LLBLGen before 5.12.2 then throws a `NotSupportedException`. The driver gives queries its own `Contains` for arrays (`ArrayExtensions`), which C# prefers. LLBLGen only looks at the name of the method, so it makes an `IN` of it. Other code in C# 14 still has the problem: use a `List` or `Enumerable.Contains` there.
- A WinForms or WPF control that a query or driver dumps gets a panel of its own, also in the free edition. But when LINQPad's grid button is on, `Dump` shows the properties of the control in a grid. `PanelManager` always shows the control. It is in `LINQPad.Runtime.UI.dll` and not in the `LINQPad.Reference` package, so the driver calls it through reflection. `Dump` shows a `Form` as a window, so put it in a `Panel`.
- `LINQPad.CustomVisualizers.ShowInPanel` shows the controls of both drivers. `LPRun9` has no window (`Util.HostWindowHandle` is zero) and would write a control's properties, so the method writes the data there. Test the controls themselves in LINQPad, with the grid button on and off. In a `.linq` file the button is `<Output>DataGrids</Output>`, after `</Connection>`.
- The driver has the grid, tree and entity explorer of the LINQPad 5 driver, from the .NET 8 build of the WinForms helpers. That build uses the package `DG.AdvancedDataGridView`, as .NET 9 and later can't read the images in `Lib/AdvancedDataGridView.dll`. The classes in `AW.Winforms.Helpers/NetCore` give the package the names of that DLL.
- In that grid, `ObjectListView` handles the filters. LINQPad 5 has the ADGV from `Lib` and LINQPad 8 and 9 the NuGet package, and they write different filter texts. When a filter fails, add its text to `FilterTextTests` in `ObjectListView.Test`.
- LINQPad's own grid can edit entities, through `EntitySaveChangesAdapter`, but only in the Premium edition. The tests don't show that, as they call the adapter themselves. LINQPad 5 has such an adapter too, but only for LINQ to SQL, and a driver can't give it another.
- The grid is still there when the query has ended and its `DataAccessAdapter` is disposed. `EntitySaveChangesAdapter` makes a new one from the connection for each save. The driver's own grid uses the disposed one, which opens its connection again.
- An Adapter entity can't be read after a save, unless it is fetched again or the model sets `MarkSavedEntitiesAsFetched`. The Northwind model does set it, so try changes to saving with another model too.
- An entity that was added in the grid can only be edited or deleted there if the model knows its key. `AddressType` has a key from the database that isn't mapped as an identity, so run the query again first.
- `LINQPad.Reference` only has reference assemblies. A unit test can't use a type that derives from or has LINQPad's types, so test those through `LPRun9`.
- A portable copy of LINQPad has its own drivers, but shows the connections of the user.
- To release it, raise `Version` in the project and push the tag `netcore-driver-v` with that version. GitHub makes a draft. Don't let it become the latest release, as LINQPad's link to the LINQPad 5 driver needs that. A new DLL must be in `ThirdPartyNotices.txt`, or it isn't packed.
- LINQPad keeps the assembly name in each connection, so don't change it.
- In the dialog, bind a `ComboBox` to `SelectedValue`. With `SelectedItem` it can show nothing although it has an item.
