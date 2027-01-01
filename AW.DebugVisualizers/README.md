# AW.DebugVisualizers

A Visual Studio debugger visualizer that shows a collection in a grid. For how to use it, see the [wiki](https://github.com/JeremyThomas/rapiddevbookcode/wiki/EnumerableDebugVisualizer).

## How it works

A visualizer has two halves that run in different processes:

| Half | Runs in | Class |
|---|---|---|
| Object source | The program being debugged | `EnumerableVisualizerObjectSource` |
| Window | Visual Studio's side | `EnumerableVisualizer` |

The object source copies the collection to a `DataTable`, and `DataTableTransport` (in `ObjectListView`) sends it as XML. So the grid shows a snapshot:

- It is read-only. Changes don't reach the program.
- Properties that aren't simple types are shown as text.
- Only the first 100 rows of an `IQueryable` are read.

Earlier versions used `BinaryFormatter`. Visual Studio no longer supports that by default, which is why the constructor passes `FormatterPolicy.Json`, even though the data is sent by `DataTableTransport`.

## Adding a type

Visual Studio doesn't allow visualizers for interfaces, so each collection type is registered in `VisualizerRegistrations.cs`. Add a line like the others. For a type that isn't public, use `TargetTypeName` instead of `Target`.

To view a type that isn't registered, put this in the Watch window:

```csharp
new System.WeakReference(variable)
```

## Installing

| Script | Installs |
|---|---|
| `MergeAndDeploy.Bat` | Release build, merged into `AW.EnumerableVisualizer.exe`. For normal use |
| `MergeAndDeployDebug.Bat` | The same from a Debug build |
| `DebugDeploy.bat` | Debug build as separate files with symbols. For debugging the visualizer |

They all run `Ancillary/DeployVisualizer.ps1`, which copies to `Visual Studio 18\Visualizers` in your Documents folder for the window, and to its `net2.0` subfolder for the object source.

- Close Visual Studio first if it has used the visualizer, as it locks the files.
- Use either the merged or the separate files. With both, the visualizer is listed twice.
- `net2.0` is for .NET Framework programs. The object source isn't installed for programs that run on .NET 5 or later.

To uninstall it, close Visual Studio and delete `AW.EnumerableVisualizer.exe` from `Visualizers` and from `net2.0`. After `DebugDeploy.bat`, delete `AW.DebugVisualizers.exe` instead. Leave the DLLs if you have other visualizers, as they may share them.

## Debugging

The quickest way is to debug a test in `AW.DebugVisualizers.Tests`. `VisualizerHost` there runs a visualizer in Visual Studio's own development host, with no second Visual Studio.

Running `AW.DebugVisualizers.exe` shows an installer window with a demo of the grid.

## Not in the build

`EnumerableJSVisualizer.cs` and `JSVisualizerRegistrations.cs` are an unfinished JSON version. The `.ilproj` files are for ILMerge-GUI, which `DeployVisualizer.ps1` replaces.

## Related

- `ObjectListView` has its own visualizer, for `ObjectListView` objects.
- `Tools/ObjectSourceVisualizer` shows an object as C# code. It is installed by the same script, through its own `MergeAndDeploy.Bat`.
