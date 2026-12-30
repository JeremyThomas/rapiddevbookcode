// Counts what the driver gives the Schema Explorer. LINQPad's own code for that needs the main window, so this calls the driver.
var driver = new AW.LLBLGen.DataContextDriver.Static.LLBLGenStaticDriver();
var tables = driver.GetSchema(Util.CurrentQuery.GetConnectionInfo(), this.GetType().BaseType);

IEnumerable<ExplorerItem> flatten(IEnumerable<ExplorerItem> items) =>
	items == null ? Enumerable.Empty<ExplorerItem>() : items.SelectMany(i => new[] { i }.Concat(flatten(i.Children)));
var all = flatten(tables).ToList();
new[]
{
	new
	{
		Tables = all.Count(i => i.Icon == ExplorerIcon.Table),
		Links = all.Count(i => i.HyperlinkTarget != null),
		FieldsWithSqlType = all.Count(i => !string.IsNullOrEmpty(i.SqlTypeDeclaration))
	}
}.Dump();
