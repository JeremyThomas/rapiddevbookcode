# Moving to a new LLBLGen version

Create the new branch from the version just before it. Keep each step in its own commit, so later merges stay readable.

1. **Packages and references.** Replace the old version in:
   - `packages.config` and project files: package version, `HintPath`, and assembly version such as `5.3.0.0`
   - binding redirects in every `app.config` and `web.config`
   - `AW.WebDbEditor/Bin/*.refresh`
   - `LLBLGenDesignerVersion`, for the plug-in
2. **Our own version.** `Ancillary/GlobalAssemblyInfo.cs` follows the LLBLGen version. Also change:
   - the `AW.Data` and `Northwind.DAL` versions inside both `.llblgenproj` files. If you miss these, the enum mappings fail validation
   - the driver: its assembly name ends in the version, such as `.53`. See `Constants.cs`, `header.xml` and `DevDeploy4.bat` in `AW.LLBLGen.DataContextDriver`
3. **Generated code.** Follow [regenerating.md](regenerating.md).
4. **Tests.** Follow [testing.md](testing.md), and compare with the previous branch.
5. **What changed.** Read the changelog and the "breaking changes" page of the new version. Add what affects this code to [queries.md](queries.md) on the oldest branch, and merge it up.

Use the last build of a version, as query bugs get fixed late (see [queries.md](queries.md)). After replacing, search for the old version to find what you missed:

```
git grep -nE '5\.2\.[0-9]' -- '*.config' '*.csproj' '*.cs' '*.llblgenproj' '*.refresh' '*.bat' '*.xml'
```

## Version notes

| Version | Note |
|---|---|
| 5.2 | Adds derived models. `Northwind/Dm` is generated from one |
| 5.3.3 | Getting a connection without a connection string throws. The `ConnectionString` setter in the Northwind `DataAccessAdapter` guards against that |
| 5.9.0 | The designer fails on type converter assemblies and derived models. Use 5.9.1 or later (forum thread 27489) |
