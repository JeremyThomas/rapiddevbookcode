<Query Kind="Statements">
  <Namespace>LINQPad.Extensibility.DataContext</Namespace>
  <Namespace>System.Reflection</Namespace>
</Query>

// Counts what the Schema Explorer shows for the connection of another query. LINQPad has no public way to get that,
// so this calls the internal members that load a driver and read its schema in the AppDomain LINQPad uses for it.
const BindingFlags anyMember = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
var connection = XElement.Load(@"{ConnectionPath}");
var repository = Activator.CreateInstance(typeof(IConnectionInfo).Assembly.GetType("LINQPad.Repository", true), connection);
var driverLoader = repository.GetType().GetProperty("DriverLoader", anyMember).GetValue(repository, null);
var driver = driverLoader.GetType().GetProperty("Driver", anyMember).GetValue(driverLoader, null);
var getSchema = typeof(StaticDataContextDriver).GetMethod("GetSchema", anyMember, null, new[] { typeof(IConnectionInfo) }, null);
var tables = (List<ExplorerItem>) getSchema.Invoke(driver, new[] { repository });

Func<IEnumerable<ExplorerItem>, IEnumerable<ExplorerItem>> flatten = null;
flatten = items => items == null ? Enumerable.Empty<ExplorerItem>() : items.SelectMany(i => new[] { i }.Concat(flatten(i.Children)));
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
