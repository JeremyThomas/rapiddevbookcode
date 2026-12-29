<Query Kind="Statements">
  <Connection>
    <ID>6b497ba7-8834-4ffb-bbad-0bf0fdb7c471</ID>
    <Persist>true</Persist>
    <DisplayName>Northwind (LLBLGen 5.0) - single driver</DisplayName>
    <Driver Assembly="AW.LLBLGen.LINQPadDriver" PublicKeyToken="4ed8595102af593c">AW.LLBLGen.DataContextDriver.Static.LLBLGenStaticDriver</Driver>
    <CustomAssemblyPath>C:\SourceCode\GitHub\RapidDevBookCodeWorkTrees\LLBL_Pro_v5.0\AW.Test\bin\Debug\Northwind.DAL.dll</CustomAssemblyPath>
    <CustomTypeName>Northwind.DAL.Linq.LinqMetaData</CustomTypeName>
    <CustomCxString>data source=(localdb)\MSSQLLocalDB;initial catalog=Northwind;integrated security=SSPI</CustomCxString>
    <DriverData>
      <AdapterType>Northwind.DAL.SqlServer.DataAccessAdapter</AdapterType>
      <AdapterAssembly>C:\SourceCode\GitHub\RapidDevBookCodeWorkTrees\LLBL_Pro_v5.0\AW.Test\bin\Debug\Northwind.DAL.SqlServer.dll</AdapterAssembly>
      <FactoryMethod></FactoryMethod>
      <FactoryType></FactoryType>
      <FactoryAssembly></FactoryAssembly>
      <ConnectionType>2</ConnectionType>
      <UseFields>True</UseFields>
      <DisplayInGrid>UseEditableGrid</DisplayInGrid>
      <AdditionalAssemblies />
      <AdditionalNamespaces />
      <MembersToExclude />
      <UseSchema />
      <TablePrefixesToGroupBy />
      <TablePrefixDelimiterToGroupBy />
    </DriverData>
  </Connection>
</Query>

var contacts = from c in Customer
	where c.ContactName.StartsWith("A")
	select c;
contacts.DisplayInGrid();
