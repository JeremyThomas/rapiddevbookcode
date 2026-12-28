# Moving to a new LLBLGen version

Create the new branch from the version just before it. Keep each step in its own commit, so later merges stay readable.

1. **Packages and references.** Replace the old version in:
   - `Directory.Packages.props`: `LLBLGenVersion`. The projects and the plug-in's designer version follow it
   - `AW.WebDbEditor/packages.config`
   - binding redirects in every `app.config` and `web.config`
   - `AW.WebDbEditor/Bin/*.refresh`
2. **Our own version.** `Ancillary/GlobalAssemblyInfo.cs` follows the LLBLGen version. Also change:
   - the `AW.Data` and `Northwind.DAL` versions inside both `.llblgenproj` files. If you miss these, the enum mappings fail validation
   - not the LINQPad driver, as one build serves every version. See [linqpad-driver.md](linqpad-driver.md)
3. **Generated code.** Follow [regenerating.md](regenerating.md).
4. **Tests.** Follow [testing.md](testing.md), and compare with the previous branch.
5. **What changed.** Read the changelog and the "breaking changes" page of the new version. Add what affects this code to [queries.md](queries.md) on the oldest branch, and merge it up.

Use the last build of a version, as query bugs get fixed late (see [queries.md](queries.md)). After replacing, search for the old version to find what you missed:

```
git grep -nE '5\.2\.[0-9]' -- '*.config' '*.props' '*.csproj' '*.cs' '*.llblgenproj' '*.refresh' '*.bat' '*.xml'
```

## Version notes

| Version | Note |
|---|---|
| 5.2 | Adds derived models. `Northwind/Dm` is generated from one |
| 5.3.3 | Getting a connection without a connection string throws. The `ConnectionString` setter in the Northwind `DataAccessAdapter` guards against that |
| 5.9.0 | The designer fails on type converter assemblies and derived models. Use 5.9.1 or later (forum thread 27489) |
