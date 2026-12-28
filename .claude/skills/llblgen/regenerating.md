# Regenerating code

1. Build the solution. The projects load enums and type converters from `AW.Data\bin\Debug` and `Northwind\Dynamic Data\bin`.
2. Commit or stash your changes, so the diff shows only generated code.
3. Run the script with the LLBLGen version of the branch:

   ```
   pwsh .claude/skills/llblgen/scripts/Invoke-LLBLGen.ps1 -Version 5.3
   ```

4. Review the diff. With an unchanged project and the same designer build there should be none.
5. Add new files to the project file (`.csproj`) if the generator didn't.
6. Build, test, and commit the generated code separately from other changes.

The script generates both projects one at a time and restores the `App.config` files, which the generator overwrites. The designer has to be installed, and opened once to license it.

## Errors

| Error | Cause |
|---|---|
| `A reference to the type converter 'AW.Data.GenderDBConverter' was found, however this typeconverter wasn't loaded` | The converter folder is missing or its DLLs don't belong together. Rebuild |
| Many `TypeConverterToUse` validation errors on enum fields such as `Gender` and `Status` | The project file names the enums with another assembly version, such as `AW.Data, Version=5.2.0.0` on the 5.3 branch. Correct the version in the `.llblgenproj` |

Don't get around these with DLLs from another branch. Generating then works, but hides that the designer can't open the project properly.

## Enums

An enum used in a mapping is listed in `Enums.typeimports`, in `AW.Data` or `Northwind/DAL`. For a new one: add the enum, add it to that file, build, then set the field type in the designer.
