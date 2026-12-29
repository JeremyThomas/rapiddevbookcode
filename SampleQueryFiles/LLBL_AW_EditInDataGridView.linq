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
</Query>

var contacts = from contact in Contact
	where contact.FirstName.Contains("Albert")
	select contact;
contacts.DisplayInGrid();
