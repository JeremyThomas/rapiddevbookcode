<Query Kind="Statements">
  <Connection>
    <ID>5b0f7f0e-3f0b-4b53-9b0c-0d8c2f1f5b02</ID>
    <Persist>false</Persist>
    <Driver Assembly="{DriverAssembly}" PublicKeyToken="{DriverPublicKeyToken}">AW.LLBLGen.DataContextDriver.Static.LLBLGenStaticDriver</Driver>
    <CustomAssemblyPath>{ModelFolder}\Northwind.DAL.dll</CustomAssemblyPath>
    <CustomTypeName>Northwind.DAL.Linq.LinqMetaData</CustomTypeName>
    <CustomCxString>{NorthwindConnectionString}</CustomCxString>
    <AppConfigPath>{QueryFolder}\Northwind.config</AppConfigPath>
    <DriverData>
      <AdapterType>Northwind.DAL.SqlServer.DataAccessAdapter</AdapterType>
      <AdapterAssembly>{ModelFolder}\Northwind.DAL.SqlServer.dll</AdapterAssembly>
      <ConnectionType>2</ConnectionType>
      <UseFields>True</UseFields>
    </DriverData>
  </Connection>
  <Namespace>Northwind.DAL.DTO</Namespace>
  <Namespace>Northwind.DAL.EntityClasses</Namespace>
  <Namespace>Northwind.DAL.HelperClasses</Namespace>
  <Namespace>Northwind.DAL.Linq.Filters</Namespace>
  <Namespace>AW.Helper.LLBL</Namespace>
  <Namespace>SD.LLBLGen.Pro.LinqSupportClasses</Namespace>
  <Namespace>SD.LLBLGen.Pro.ORMSupportClasses</Namespace>
</Query>

// Each check gives a row. LPRunTest compares the rows, so a check that throws doesn't hide the others.
// The other tests change the databases, so compare two ways to get an answer rather than expect a fixed total.
var results = new List<KeyValuePair<string, string>>();
Action<string, Func<object>> check = (name, query) =>
{
	string result;
	try { result = Convert.ToString(query()); }
	catch (Exception e) { result = e.GetType().Name + ": " + e.Message; }
	results.Add(new KeyValuePair<string, string>(name, result));
};

check("Count per entity", () =>
	Customer.Select(c => new { c.CustomerId, OrdersCount = c.Orders.Count }).ToList().Sum(c => c.OrdersCount) == Order.Count(o => o.CustomerId != null));

check("Nested aggregates", () =>
	(from c in Customer
	select new
	{
		ViaSum = c.Orders.Sum(o => o.OrderDetails.Count()),
		ViaCount = OrderDetail.Count(od => od.Order.CustomerId == c.CustomerId)
	}).ToList().All(c => c.ViaSum == c.ViaCount));

check("Group by part of a date", () =>
	(from o in Order
	where o.OrderDate != null
	group o by o.OrderDate.Value.Year into orderYear
	select new { orderYear.Key, Count = orderYear.Count() }).ToList().Sum(y => y.Count) == Order.Count(o => o.OrderDate != null));

check("Intersect of the same entity", () =>
	Customer.Where(c => c.CompanyName.StartsWith("B")).Select(c => new { c.CustomerId, c.City })
	.Intersect(Customer.Where(c => !c.CompanyName.StartsWith("B")).Select(c => new { c.CustomerId, c.City })).ToList().Count);

check("Intersect and Except", () =>
{
	// Two columns, as LLBLGen generates invalid SQL for Intersect and Except of a single value
	var shipNames = Order.Select(o => new { Name = o.ShipName, Same = o.ShipName });
	var companyNames = Customer.Select(c => new { Name = c.CompanyName, Same = c.CompanyName });
	// Distinct in memory, as LLBLGen keeps the duplicates that Intersect and Except should remove
	return shipNames.Intersect(companyNames).ToList().Distinct().Count() + shipNames.Except(companyNames).ToList().Distinct().Count()
		== shipNames.Distinct().ToList().Count;
});

check("Distinct on primary keys", () =>
	(from employee in Employee
	join managed in (from e in Employee where e.Manager.EmployeeId == 2 select e).DistinctOnPrimaryKeys() on employee.EmployeeId equals managed.EmployeeId
	select employee).ToList().All(e => e.ReportsTo == 2));

check("Prefetch many to many", () =>
	Customer.Where(c => c.CustomerId == "CHOPS").WithPath(c => c.Prefetch(cp => cp.EmployeesViaOrders)).ToList().Single().EmployeesViaOrders.Count > 0);

check("Prefetch self join", () =>
	Employee.With(e => e.Manager).ToList().All(e => (e.ReportsTo == null) == (e.Manager == null)));

check("Page of view models", () =>
	Customer.Select(c => new CustomerVM(c)).OrderBy(c => c.CustomerId).TakePage(3, 10).ToList().Count);

check("Fetch excluded fields", () =>
{
	var customer = Customer.Where(c => c.CustomerId == "CHOPS").ExcludeFields(c => c.ContactName).ToList().Single();
	var before = customer.ContactName;
	AdapterToUse.FetchExcludedFields(customer, new ExcludeIncludeFieldsList { CustomerFields.ContactName });
	return string.IsNullOrEmpty(before) && !string.IsNullOrEmpty(customer.ContactName);
});

check("Same entity in two predicates", () =>
	(from e in Employee
	from order in e.Orders
	from et in e.EmployeeTerritories
	where e.Orders.Any(o => o.ShipCity == "Reims") || e.Orders.Any(o => o.ShipCity == "Lyon")
	select e).Count() > 0);

check("Left join finds missing rows", () =>
	(from o in Order
	from od in o.OrderDetails.DefaultIfEmpty()
	where od == null
	select o.OrderId).ToList().Count == Order.Count(o => !o.OrderDetails.Any()));

check("Projection to ValueTuple", () =>
	// Ordered first, as LLBLGen can't translate Item1 back to a column
	Product.OrderBy(p => p.ProductId).Select(p => ValueTuple.Create(p.ProductId, p.ProductName)).First().Item1 == Product.Min(p => p.ProductId));

check("Conditional date arithmetic", () =>
	(from o in Order
	where o.ShippedDate != null && o.ShipVia == 2
	select new { Derived = o.ShipVia == 2 ? o.ShippedDate.Value.AddDays(5) : o.ShippedDate.Value.AddDays(10), o.ShippedDate })
	.ToList().All(o => o.Derived == o.ShippedDate.Value.AddDays(5)));

results.Select(r => new { Check = r.Key, Result = r.Value }).Dump();
