// Adds the connection again in the dialog, by filling in what a user would.
var connection = Util.CurrentQuery.GetConnectionInfo().CreateCopy();
var modelPath = connection.CustomTypeInfo.CustomAssemblyPath;
var adapterPath = (string) connection.DriverData.Element("AdapterAssembly");
connection.CustomTypeInfo.CustomAssemblyPath = "";
connection.CustomTypeInfo.CustomTypeName = "";
connection.DriverData = new XElement("DriverData");
var dialog = NewDialog(true);
AW.LLBLGen.DataContextDriver.Static.ConnectionDialog NewDialog(bool isNew) =>
	new AW.LLBLGen.DataContextDriver.Static.ConnectionDialog(connection, isNew) { WindowStartupLocation = System.Windows.WindowStartupLocation.Manual, Left = -10000, ShowActivated = false };
void Enter(string box, string text)
{
	var textBox = (System.Windows.Controls.TextBox) dialog.FindName(box);
	textBox.Text = text;
	textBox.GetBindingExpression(System.Windows.Controls.TextBox.TextProperty).UpdateSource();
	Idle();
}
void Idle() => dialog.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
// By index, as a ComboBox can have a selected item that it doesn't show
string Shown(string box)
{
	var comboBox = (System.Windows.Controls.ComboBox) dialog.FindName(box);
	return comboBox.SelectedIndex < 0 ? "" : (string) comboBox.Items[comboBox.SelectedIndex];
}
var newStep = (string name) => new { Step = name, Type = connection.CustomTypeInfo.CustomTypeName, ShownType = Shown("QueryableTypeBox"), ConnectionType = (string) connection.DriverData.Element("ConnectionType"),
	Adapter = (string) connection.DriverData.Element("AdapterType"), ShownAdapter = Shown("AdapterTypeBox"), ShownMethod = Shown("FactoryMethodBox"),
	Grid = ((System.Windows.Controls.ComboBox) dialog.FindName("GridChoiceBox")).SelectedValue, Message = ((System.Windows.Controls.TextBlock) dialog.FindName("MessageText")).Text };
// Of the anonymous type, as LINQPad 8 doesn't write a List<object> in columns
var steps = new int[0].Select(i => newStep("")).ToList();
void Step(string name) => steps.Add(newStep(name));

dialog.Show();
try
{
	Enter("ModelPathBox", modelPath);
	Step("Model");
	Enter("ModelPathBox", @"C:\Missing.dll");
	Step("Missing");
	Enter("ModelPathBox", modelPath);
	if (!string.IsNullOrEmpty(adapterPath))
		Enter("AdapterPathBox", adapterPath);
	Step("Complete");

	dialog.Close();
	// A connection from before there was a choice must get the driver's grid too
	connection.DriverData.Element("DisplayInGrid").Remove();
	dialog = NewDialog(false);
	dialog.Show();
	Idle();
	Step("Existing");
	if (!string.IsNullOrEmpty(adapterPath))
	{
		((System.Windows.Controls.CheckBox) dialog.FindName("UsesFactoryBox")).IsChecked = true;
		Enter("AdapterPathBox", Path.Combine(Path.GetDirectoryName(modelPath), "AW.LLBLGen.LINQPadDriver.NetCore.Tests.dll"));
		Step("Factory");
	}
}
finally
{
	dialog.Close();
}
steps.Dump();
