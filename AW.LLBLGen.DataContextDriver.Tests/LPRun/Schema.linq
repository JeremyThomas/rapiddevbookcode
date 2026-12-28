<Query Kind="Statements">
  <Namespace>LINQPad.Extensibility.DataContext</Namespace>
  <Namespace>System.Reflection</Namespace>
</Query>

// Counts what the Schema Explorer shows for the connection of another query. LINQPad has no public way to get that,
// so this calls the internal members of the Schema Explorer. They read the schema in an AppDomain of its own, with the
// folder of the model as its base folder. Calling the driver directly would do it in the AppDomain of this query.
const BindingFlags anyMember = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
var linqPad = typeof(IConnectionInfo).Assembly;
var connection = XElement.Load(@"{ConnectionPath}");
var repository = Activator.CreateInstance(linqPad.GetType("LINQPad.Repository", true), connection);
var schemaNode = Activator.CreateInstance(linqPad.GetType("LINQPad.UI.SchemaTreeInternal.StaticSchemaNode", true), repository);
var tables = (List<ExplorerItem>) schemaNode.GetType().GetMethod("GetExplorerItems", anyMember).Invoke(schemaNode, null);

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
