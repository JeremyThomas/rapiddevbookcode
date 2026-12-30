// What LINQPad's grid does when the user saves. LPRun has no grid, so this calls the driver.
Check({Query});

void Check<T>(IQueryable<T> rows, System.Linq.Expressions.Expression<Func<T, string>> nameOf) where T : class, IEntityCore, new()
{
	var name = typeof(T).GetProperty(((System.Linq.Expressions.MemberExpression) nameOf.Body).Member.Name);
	int count(string value) => rows.Count(System.Linq.Expressions.Expression.Lambda<Func<T, bool>>(
		System.Linq.Expressions.Expression.Equal(nameOf.Body, System.Linq.Expressions.Expression.Constant(value)), nameOf.Parameters));
	string error(Action action) { try { action(); return "None"; } catch (Exception e) { return e.GetBaseException().GetType().Name; } }

	var driver = new AW.LLBLGen.DataContextDriver.Static.LLBLGenStaticDriver();
	var manager = (QueryExecutionManager) System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(QueryExecutionManager));
	typeof(QueryExecutionManager).GetFields(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
		.Single(f => f.FieldType == typeof(TextWriter)).SetValue(manager, TextWriter.Null);
	driver.InitializeContext(Util.CurrentQuery.GetConnectionInfo(), this, manager);
	var changes = driver.CreateSaveChangesAdapter(typeof(T), rows, null, null);
	var added = "LINQPad " + Guid.NewGuid().ToString("N").Substring(0, 12);
	var edited = added + " edited";
	T row = new T(), other = new T();
	name.SetValue(row, added);
	name.SetValue(other, added);
	var results = new List<KeyValuePair<string, object>>();
	void result(string step, object value) => results.Add(new KeyValuePair<string, object>(step, value));
	try
	{
		var members = changes.GetEditableMembers();
		result("Members", string.Join(" ", members.Zip(changes.GetEditableMemberMaxInputLengths(), (m, l) => m + l)));
		result("Not an entity", driver.CreateSaveChangesAdapter(typeof(string), new[] {""}, null, null) == null);
		changes.SaveNewRow(rows, row);
		result("Added", count(added));
		name.SetValue(row, edited);
		changes.SaveEditedRow(row);
		result("Edited", count(edited));
		result("Readable", (string) name.GetValue(row) == edited);
		result("Delete with a row that isn't there", error(() => changes.DeleteRows(new object[] {row, other})));
		result("Not deleted", count(edited));
		name.SetValue(row, added);
		changes.SaveEditedRow(row);
		result("Edited after that", count(added));
		var stale = rows.ToList().Single(r => (string) name.GetValue(r) == added);
		changes.DeleteRows(new object[] {row});
		result("Deleted", count(added));
		name.SetValue(stale, edited);
		result("Save a deleted row", error(() => changes.SaveEditedRow(stale)));
	}
	finally
	{
		foreach (var left in rows.ToList().Where(r => ((string) name.GetValue(r)).StartsWith(added)))
			changes.DeleteRows(new object[] {left});
	}
	results.Select(r => new {Step = r.Key, Result = r.Value}).Dump();
}
