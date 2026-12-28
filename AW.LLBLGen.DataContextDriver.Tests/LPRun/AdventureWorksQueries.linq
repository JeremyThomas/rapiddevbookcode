<Query Kind="Statements">
  <Connection>
    <ID>5b0f7f0e-3f0b-4b53-9b0c-0d8c2f1f5b01</ID>
    <Persist>false</Persist>
    <Driver Assembly="{DriverAssembly}" PublicKeyToken="{DriverPublicKeyToken}">AW.LLBLGen.DataContextDriver.Static.LLBLGenStaticDriver</Driver>
    <CustomAssemblyPath>{ModelFolder}\AW.Data.dll</CustomAssemblyPath>
    <CustomTypeName>AW.Data.Linq.LinqMetaData</CustomTypeName>
    <CustomCxString>data source=(localdb)\MSSQLLocalDB;initial catalog=AdventureWorks;integrated security=SSPI</CustomCxString>
    <DriverData>
      <AdapterType></AdapterType>
      <AdapterAssembly></AdapterAssembly>
      <ConnectionType>1</ConnectionType>
      <UseFields>True</UseFields>
    </DriverData>
  </Connection>
  <Namespace>AW.Data</Namespace>
  <Namespace>AW.Data.CollectionClasses</Namespace>
  <Namespace>AW.Data.EntityClasses</Namespace>
  <Namespace>AW.Data.FactoryClasses</Namespace>
  <Namespace>AW.Data.HelperClasses</Namespace>
  <Namespace>SD.LLBLGen.Pro.LinqSupportClasses</Namespace>
  <Namespace>SD.LLBLGen.Pro.ORMSupportClasses</Namespace>
  <Namespace>SD.LLBLGen.Pro.QuerySpec</Namespace>
  <Namespace>SD.LLBLGen.Pro.QuerySpec.SelfServicing</Namespace>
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

check("Filter on related entity", () =>
	Address.Where(a => a.StateProvince.Name == "England").ToList().Select(a => a.StateProvince.Name).Distinct().Single());

check("Prefetch related entity", () =>
	Address.Where(a => a.AddressLine2 != null).OrderBy(a => a.PostalCode).Take(5).With(a => a.StateProvince).ToList().Count(a => a.AlreadyFetchedStateProvince));

check("Any on subtype with Contains", () =>
	(from c in Customer
	from soh in c.SalesOrderHeaders
	where (new[] { 43659, 43660, 43661 }).Contains(soh.SalesOrderID)
	select c).Any(x => x.SalesTerritory.CountryRegionCode == "US"));

check("Join gives the same as navigator", () =>
	(from b in BillOfMaterial
	where b.BillOfMaterialsID == 1404
	join pa in Product on b.ProductAssemblyID equals pa.ProductID
	join pasc in ProductSubcategory on pa.ProductSubcategoryID equals pasc.ProductSubcategoryID
	select new { ViaNavigator = b.ProductAssembly.ProductSubcategoryID, ViaJoin = pasc.ProductSubcategoryID })
	.ToList().All(b => b.ViaNavigator == b.ViaJoin));

// Customer is a target-per-entity supertype
check("Wrapped join with target-per-entity", () =>
{
	var joined = from c in Customer
		join soh in SalesOrderHeader on c.CustomerID equals soh.CustomerID
		where c.CustomerID == 676
		select new { c, soh };
	var first = joined.Select(x => new { x.c.Rowguid, SohRowguid = x.soh.Rowguid, x.c.CustomerID }).ToList().First();
	return first.Rowguid == new CustomerEntity(676).Rowguid ? "Rowguid of Customer" : first.Rowguid == first.SohRowguid ? "Rowguid of SalesOrderHeader" : "Unknown Rowguid";
});

// Store is a target-per-entity subtype of Customer, which LLBLGen fixed separately
check("Wrapped join with subtype", () =>
{
	var joined = from s in Store
		join soh in SalesOrderHeader on s.CustomerID equals soh.CustomerID
		where s.CustomerID == 676
		select new { s, soh };
	var first = joined.Select(x => new { x.s.Rowguid, SohRowguid = x.soh.Rowguid }).ToList().First();
	return first.Rowguid == new StoreEntity(676).Rowguid ? "Rowguid of Store" : first.Rowguid == first.SohRowguid ? "Rowguid of SalesOrderHeader" : "Unknown Rowguid";
});

check("Typed list with two joins to an entity", () =>
{
	var orders = GetSalesOrderTypedList().Where(s => s.BillToAddressID != s.ShipToAddressID).ToList();
	var addressLines = Address.ToDictionary(a => a.AddressID, a => a.AddressLine1);
	if (orders.Any(s => s.BillingAddressLine1 != addressLines[s.BillToAddressID]))
		return "Wrong billing address";
	return orders.Any(s => s.ShippingAddressLine1 != addressLines[s.ShipToAddressID]) ? "Wrong shipping address" : "Right addresses";
});

check("Left join with DefaultIfEmpty", () =>
{
	var differentAddresses = SalesOrderHeader.Where(s => s.BillToAddressID != s.ShipToAddressID);
	var joined = from soh in differentAddresses
		join billingAddress in Address on soh.BillToAddressID equals billingAddress.AddressID into billingAddresses
		from billingAddress in billingAddresses.DefaultIfEmpty()
		select new { soh.SalesOrderID, billingAddress.AddressLine1 };
	return joined.ToList().Count == differentAddresses.Count();
});

check("Nested query on the same entity", () =>
	(from soh in SalesOrderHeader
	where soh.SalesOrderID < 43683
	from sod in soh.SalesOrderDetails
	select new
	{
		soh.SalesOrderID,
		// Not an enum such as ProductLine, as LLBLGen doesn't use the type converter in a nested query
		ProductName = (from p in Product where p.ProductID == sod.ProductID select p).First().Name
	}).Distinct().Take(5).ToList().Count);

check("Projection over many navigators", () =>
	(from individual in Individual
	from customerAddress in individual.CustomerAddresses
	select new
	{
		individual.CustomerID,
		individual.Contact.LastName,
		customerAddress.Address.City,
		AddressType = customerAddress.AddressType.Name
	}).Take(5).ToList().Count(c => c.LastName != null && c.City != null && c.AddressType != null));

check("Include fields", () =>
	ProductPhoto.IncludeFields(p => p.ProductPhotoID).ToList().All(p => p.ProductPhotoID > 0 && p.ThumbNailPhoto.Length == 0));

check("QuerySpec", () =>
{
	var addresses = new AddressCollection();
	addresses.GetMulti(new QueryFactory().Address.Where(AddressFields.AddressID == 3));
	return addresses.Single().AddressID;
});

check("Nested Any", () =>
	SalesOrderHeader.Any(s => s.RevisionNumber != 0 && !s.SalesOrderDetails.Any(sod => sod.UnitPrice == 0)));

check("Classic SelfServicing fetch", () =>
	new SalesOrderHeaderEntity(43659).GetMultiSalesOrderDetails(false).Count == SalesOrderDetail.Count(sod => sod.SalesOrderID == 43659));

results.Select(r => new { Check = r.Key, Result = r.Value }).Dump();
