// What the SQL tab shows. LPRun has no SQL tab, so this initialises the driver again with a manager that writes to a string.
var writer = new StringWriter();
var manager = (QueryExecutionManager) System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(QueryExecutionManager));
typeof(QueryExecutionManager).GetFields(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
	.Single(f => f.FieldType == typeof(TextWriter)).SetValue(manager, writer);
new AW.LLBLGen.DataContextDriver.Static.LLBLGenStaticDriver().InitializeContext(Util.CurrentQuery.GetConnectionInfo(), this, manager);

{Query}.ToList();
new[] { new { HasSelect = writer.ToString().Contains("SELECT"), HasParameterValue = writer.ToString().Contains("London") } }.Dump();
