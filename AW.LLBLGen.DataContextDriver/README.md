# LINQPad driver

Query an LLBLGen Pro model in LINQPad 5. One driver works with models of any LLBLGen version from 4.2 to 5.13, both SelfServicing and Adapter, though 5.5 to 5.7 have not been tried. For screenshots, see the [wiki](https://github.com/JeremyThomas/rapiddevbookcode/wiki/LLBL4linqpad), which was written for older versions.

The project builds `AW.LLBLGen.LINQPadDriver.dll`. The folder and namespace still have the driver's old name, `AW.LLBLGen.DataContextDriver`.

## Installing

Download the `.lpx` file from the [releases](https://github.com/JeremyThomas/rapiddevbookcode/releases). In LINQPad 5, choose **Add connection**, **View more drivers**, **Browse**, and select the file.

### From the source

Build the project on the `LLBL_Pro_v5.0` branch with LINQPad closed. The build runs `DevDeploy4.bat`, which copies the driver to `%LOCALAPPDATA%\LINQPad\Drivers\DataContext\4.6` and removes DLL and PDB files there that the build no longer has.

- Builds of the later branches don't install it, because the driver has to be compiled with the oldest version.
- If LINQPad is open, its files are locked. The build then gives warning AW0001.
- To build without installing, see [AGENTS.md](../AGENTS.md#build).

### Releasing

Push a tag that starts with `driver-v`, such as `driver-v4.0.0`, on a commit of the `LLBL_Pro_v5.0` branch. GitHub builds the `.lpx` file and makes a draft release with it. Run the driver tests yourself before you publish it, because the ones that need LINQPad and the databases don't run on GitHub.

The file includes `ThirdPartyNotices.txt`, with the licences of the DLLs and source code that the driver comes with. When you add a DLL to the driver, add it there too, or packing fails.

Each build on GitHub also has the file, as the artifact `linqpad-driver`. To make it yourself, in `bin\Release`:

```powershell
MSBuild AW.LLBLGen.DataContextDriver.csproj -t:PackDriver -p:DeployPlugin=false -p:Configuration=Release
```

## Adding a connection

In LINQPad, choose **Add connection**, then **LLBLGen Pro, any version (AW)**:

1. Choose the assembly with your `LinqMetaData` class. SelfServicing needs no other assembly.
2. For Adapter, also choose the assembly with your `DataAccessAdapter`, or a factory method that creates one.
3. Enter a connection string, or choose the application config file that has it.

Choose the model **in the output folder of an application or test project**. The folder must also have the LLBLGen runtime, `SD.LLBLGen.Pro.ORMSupportClasses.dll`. The output folder of a .NET Standard class library doesn't.

## Using it

Query the entities as in any LINQPad connection:

```csharp
Customer.Where(c => c.City == "London")
```

You can also show results in the grids and trees of [AW.LinqPadExtensions](../AW.LinqPadExtensions/README.md), which come with the driver:

```csharp
Customer.Where(c => c.City == "London").DisplayInGrid();
this.Explore(); // browse and edit all the entities
```

To use the editable grid for all of LINQPad's data grid output, choose it on the **User Interface** tab of the connection dialog. Changes you save there go to the database.

From LLBLGen 5.7, `With(...)` can give an "ambiguous call" error, as LLBLGen then has its own version of it. Use `WithPath(...)` instead.

## Code

| Where | What |
|---|---|
| `Static/LLBLGenStaticDriver.cs` | The driver: what LINQPad calls |
| `Static/ConnectionDialog.xaml` | The connection dialog |
| `Static/LLBLGenDriverHelper.cs` | The Schema Explorer's contents, and creating the adapter |
| `CustomVisualizers.cs` | `Explore`, and versions of `DisplayInGrid` and `DisplayHierarchyInTree` that save entities |
| `LLBLMemberProvider.cs` | Which members of an entity LINQPad shows |
| `DomainIsolator.cs` | Loads a model in a separate AppDomain for the dialog |

Before you change the driver, or a helper it calls, read [linqpad-driver.md](../.claude/skills/llblgen/linqpad-driver.md). It lists the members that differ between LLBLGen versions, and the AppDomains LINQPad uses. A change that works in a query can still break the Schema Explorer.

The tests are in `AW.LLBLGen.DataContextDriver.Tests`. Some run queries in the real LINQPad 5: see [testing.md](../.claude/skills/llblgen/testing.md#linqpad-driver).
