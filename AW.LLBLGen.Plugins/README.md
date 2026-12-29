# AW.LLBLGen.Plugins

A plug-in for the LLBLGen Pro designer, called **Reset navigator names**. After you rename an entity, it renames the navigators that point to it, using the project's naming settings. It works on the foreign key navigators of the selected entities.

> **Check the result before you save.** A comment in the code says the plug-in last worked in LLBLGen Pro 3 and needs updating for 4 and later. It builds for the version of each branch, but hasn't been tested in those designers.

## Building

The project references DLLs in the designer's folder, so the designer has to be installed. It looks in `Program Files (x86)\Solutions Design\LLBLGen Pro v<version>`, with the version from `LLBLGenDesignerVersion` in the project file. That property changes on each branch. If your designer is somewhere else, pass `-p:LLBLGenDesignerFolder=<folder>`.

## Installing

A build copies the DLL to the designer's `Plugins` folder. That is under Program Files, so run Visual Studio as administrator and close the designer first. Without those rights the build still succeeds, with a warning that the copy failed.

To build without installing, pass `-p:DeployPlugin=false`.

## Code

- `RenameRelatedFieldsPlugin.cs`: the plug-in. The work is in `Execute`.
- `RenameRelatedFieldsControl.cs`: its page in the designer, which only shows a description.
- `Inflector.cs`: from the Castle Project, under the Apache 2.0 license. It isn't part of the build.
