<Query Kind="Statements">
  <Namespace>LINQPad.Extensibility.DataContext</Namespace>
  <Namespace>System.Reflection</Namespace>
</Query>

// Makes the driver calls that LINQPad's main window makes, in the kind of AppDomain it uses for them. That has the
// driver's folder as its base folder and no model, so no LLBLGen runtime either.
const BindingFlags anyMember = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
var linqPad = typeof(IConnectionInfo).Assembly;
var connection = XElement.Load(@"{ConnectionPath}");
var repository = Activator.CreateInstance(linqPad.GetType("LINQPad.Repository", true), connection);
var driverLoader = repository.GetType().GetProperty("DriverLoader", anyMember).GetValue(repository, null);
Func<string, object[], object> call = (method, args) => driverLoader.GetType().GetMethod(method, anyMember).Invoke(driverLoader, args);
var domain = (AppDomain) call("CreateNewDriverDomain", new object[] { "Driver domain", null, null });
var instantiatorType = linqPad.GetTypes().Single(t => t.Name == "Instantiator");
var instantiator = domain.CreateInstanceFromAndUnwrap(linqPad.Location, instantiatorType.FullName);
var driver = (DataContextDriver) instantiatorType.GetMethod("Instantiate", anyMember)
	.Invoke(instantiator, new object[] { call("GetAssemblyPath", null), connection.Element("Driver").Value });

driver.ClearConnectionPools((IConnectionInfo) repository);
new[] { new { Connection = driver.GetIDbConnection((IConnectionInfo) repository).GetType().Name } }.Dump();
AppDomain.Unload(domain);
