<Query Kind="Statements">
  <Connection>
    <ID>2ea79e02-c17d-4749-8848-9360878b90ac</ID>
    <Persist>true</Persist>
    <DisplayName>AdventureWorks (LLBLGen 5.0) - single driver</DisplayName>
    <Driver Assembly="AW.LLBLGen.LINQPadDriver" PublicKeyToken="4ed8595102af593c">AW.LLBLGen.DataContextDriver.Static.LLBLGenStaticDriver</Driver>
    <CustomAssemblyPath>C:\SourceCode\GitHub\RapidDevBookCodeWorkTrees\LLBL_Pro_v5.0\AW.Test\bin\Debug\AW.Data.dll</CustomAssemblyPath>
    <CustomTypeName>AW.Data.Linq.LinqMetaData</CustomTypeName>
    <CustomCxString>data source=(localdb)\MSSQLLocalDB;initial catalog=AdventureWorks;integrated security=SSPI</CustomCxString>
    <DriverData>
      <AdapterType></AdapterType>
      <AdapterAssembly></AdapterAssembly>
      <FactoryMethod></FactoryMethod>
      <FactoryType></FactoryType>
      <FactoryAssembly></FactoryAssembly>
      <ConnectionType>1</ConnectionType>
      <UseFields>True</UseFields>
      <DisplayInGrid>UseEditableGrid</DisplayInGrid>
      <AdditionalAssemblies />
      <AdditionalNamespaces />
      <MembersToExclude />
      <UseSchema>True</UseSchema>
      <TablePrefixesToGroupBy />
      <TablePrefixDelimiterToGroupBy />
    </DriverData>
  </Connection>
  <Output>DataGrids</Output>
</Query>

var customerlist = from individual in Individual
												 from customerAddress in individual.CustomerAddresses
												 select new
																	{
																		customerAddress.Address.AddressLine1,
																		customerAddress.Address.AddressLine2,
																		customerAddress.Address.City,
																		AddressType = customerAddress.AddressType.Name,
																		individual.Contact.Title,
																		individual.Contact.FirstName,
																		individual.Contact.MiddleName,
																		individual.Contact.LastName,
																		individual.Contact.Suffix,
																		individual.Contact.EmailAddress,
																		individual.Contact.EmailPromotion,
																		CountryRegionName = customerAddress.Address.StateProvince.CountryRegion.Name,
																		StateProvinceName = customerAddress.Address.StateProvince.Name,
																		individual.CustomerID
																	};
customerlist.Take(5).Dump ();